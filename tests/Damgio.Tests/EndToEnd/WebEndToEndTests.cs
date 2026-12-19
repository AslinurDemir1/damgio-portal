using System.Net;
using Xunit;

namespace Damgio.Tests.EndToEnd;

/// <summary>
/// Hafta 8 (Zehra) — uçtan uca web (MVC) senaryoları: gerçek giriş formu, rol bazlı sayfa erişimi,
/// müşteri kart sayfası, kasiyer paneli ve W8'in Türkçe hata sayfaları.
/// </summary>
[Collection(E2ECollection.Name)]
public class WebEndToEndTests(E2EFixture fixture)
{
    [E2EFact]
    public async Task PublicPages_Open_AndProtectedPagesRedirectToLogin()
    {
        using var client = fixture.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Account/Login")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/s/kadikoy-damgio-cafe")).StatusCode);

        foreach (var path in new[] { "/Admin", "/Users", "/Desk", "/Shops" })
        {
            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
        }
    }

    [E2EFact]
    public async Task UnknownPage_ShowsTurkish404Page()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/olmayan-sayfa/123");
        var html = await ReadHtmlAsync(response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Sayfa bulunamadı", html);
        Assert.Contains("/olmayan-sayfa/123", html);
        Assert.Contains("Ana Sayfaya Dön", html);
    }

    [E2EFact]
    public async Task UnknownShop_Returns404WithShopNotFoundPage()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/s/olmayan-kafe-e2e");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("İşletme Bulunamadı", await ReadHtmlAsync(response));
    }

    [E2EFact]
    public async Task ErrorPage_IsTurkish_AndHidesDetails()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/Home/Error");
        var html = await ReadHtmlAsync(response);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Beklenmeyen bir hata oluştu", html);
        Assert.Contains("Hata kodu", html);
        Assert.DoesNotContain("Development Mode", html);
    }

    [E2EFact]
    public async Task Login_WithWrongPassword_ShowsTurkishError()
    {
        using var client = fixture.CreateClient();

        var response = await E2EFixture.PostFormAsync(client, "/Account/Login", new Dictionary<string, string>
        {
            ["Email"] = "admin@damgio.com",
            ["Password"] = "YanlisSifre1",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Geçersiz e-posta veya şifre.", await ReadHtmlAsync(response));
    }

    [E2EFact]
    public async Task Register_WithExistingEmail_ShowsTurkishIdentityError()
    {
        using var client = fixture.CreateClient();

        var response = await E2EFixture.PostFormAsync(client, "/Account/Register", new Dictionary<string, string>
        {
            ["FullName"] = "Tekrar Kayıt",
            ["Email"] = "musteri@damgio.com",
            ["PhoneNumber"] = "05551234567",
            ["Password"] = "Musteri123*",
            ["ConfirmPassword"] = "Musteri123*",
        });

        var html = await ReadHtmlAsync(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("zaten", html);
        Assert.DoesNotContain("is already taken", html);
    }

    [E2EFact]
    public async Task Customer_SeesOwnCard_ButNotAdminPages()
    {
        var customer = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "web-musteri");
        var shop = await fixture.CreateShopAsync(requiredStamps: 5, cooldownSeconds: 0);
        using var client = await fixture.CreateWebClientAsync(customer.Email, customer.Password);

        // Kart sayfası açılınca kart otomatik oluşur; geçmiş sayfası da açılır.
        var cardPage = await client.GetAsync($"/s/{shop.Slug}");
        Assert.Equal(HttpStatusCode.OK, cardPage.StatusCode);
        Assert.Contains(shop.Name, await ReadHtmlAsync(cardPage));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/s/{shop.Slug}/history")).StatusCode);

        // NFC tokmak bağlantısı (D09) damga ekler.
        var tap = await client.GetAsync($"/s/{shop.Slug}/tap?k={Uri.EscapeDataString(shop.DeviceKey)}");
        Assert.True(tap.StatusCode is HttpStatusCode.OK or HttpStatusCode.Redirect, $"tap: {(int)tap.StatusCode}");

        foreach (var path in new[] { "/Admin", "/Users", "/Desk" })
        {
            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/AccessDenied", response.Headers.Location!.ToString());
        }
    }

    [E2EFact]
    public async Task Admin_CanOpenEveryPanelPage()
    {
        using var client = await fixture.CreateWebClientAsync("admin@damgio.com", "Admin123*");

        foreach (var path in new[]
                 {
                     "/Admin", "/Admin/Reports", "/Admin/Summary", "/Admin/Summary?days=7",
                     "/Users", "/Users?query=musteri", "/Shops", "/Programs", "/Devices", "/Desk",
                     "/Admin/ExportSummaryCsv", "/Admin/ExportReportsCsv",
                 })
        {
            var response = await client.GetAsync(path);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path} → {(int)response.StatusCode}");
        }
    }

    [E2EFact]
    public async Task Cashier_CanOpenDeskAndSearch_ButNotAdmin()
    {
        using var client = await fixture.CreateWebClientAsync("kasiyer@damgio.com", "Kasiyer123*");

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Desk")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Desk?query=musteri")).StatusCode);

        var admin = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, admin.StatusCode);
        Assert.Contains("/Account/AccessDenied", admin.Headers.Location!.ToString());
    }

    /// <summary>Razor encodes Turkish letters (ı → &amp;#x131;); decode before asserting on text.</summary>
    private static async Task<string> ReadHtmlAsync(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
}
