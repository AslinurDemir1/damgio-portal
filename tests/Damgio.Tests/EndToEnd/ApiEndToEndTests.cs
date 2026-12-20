using System.Net;
using System.Net.Http.Json;
using System.Text;
using Damgio.Web.Models.Api.Common;
using Damgio.Web.Models.Api.Customer;
using Damgio.Web.Models.Api.Desk;
using Damgio.Web.Models.Api.StampCards;
using Xunit;

namespace Damgio.Tests.EndToEnd;

/// <summary>
/// Hafta 8 (Zehra) — uçtan uca API senaryoları: iOS uygulamasının izleyeceği gerçek akışlar
/// (giriş → NFC dokunuşu → kasiyer damgası → ödül → ödül kullanımı → geçmiş) ve hata yanıtları.
/// </summary>
[Collection(E2ECollection.Name)]
public class ApiEndToEndTests(E2EFixture fixture)
{
    [E2EFact]
    public async Task FullLoyaltyCycle_TapStampRewardRedeem()
    {
        var cashier = await fixture.CreateUserAsync(E2EFixture.CashierRole, "kasiyer");
        var customer = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "musteri");
        var shop = await fixture.CreateShopAsync(requiredStamps: 3, cooldownSeconds: 0, cashier);

        using var customerApi = await fixture.CreateApiClientAsync(customer);
        using var cashierApi = await fixture.CreateApiClientAsync(cashier);

        // 1) Müşteri masadaki NFC'ye dokunur → kart otomatik açılır, ilk damga.
        var tap = await customerApi.PostAsJsonAsync("/api/v1/tap", new { slug = shop.Slug, key = shop.DeviceKey });
        Assert.Equal(HttpStatusCode.OK, tap.StatusCode);
        var tapBody = (await tap.Content.ReadFromJsonAsync<TapResponseDto>())!;
        Assert.Equal(1, tapBody.CurrentStamps);
        Assert.Equal(shop.RequiredStamps, tapBody.RequiredStamps);
        var cardId = tapBody.CardId;

        // 2) Kasiyer kendi şubesini görür ve müşteriyi adıyla bulur.
        var shops = await cashierApi.GetFromJsonAsync<List<DeskShopDto>>("/api/v1/desk/shops");
        Assert.Contains(shops!, s => s.Id == shop.ShopId);

        var found = await cashierApi.GetFromJsonAsync<List<DeskCardDto>>(
            $"/api/v1/desk/shops/{shop.ShopId}/cards?query={Uri.EscapeDataString(customer.FullName)}");
        var card = Assert.Single(found!);
        Assert.Equal(cardId, card.CardId);

        // 3) İkinci damga, üçüncü damga ödülü tamamlar ve kart sıfırlanır (D08).
        var second = await StampAsync(cashierApi, shop, cardId);
        Assert.False(second.RewardEarned);
        Assert.Equal(2, second.Card!.CurrentStamps);

        var third = await StampAsync(cashierApi, shop, cardId);
        Assert.True(third.RewardEarned);
        Assert.Equal(0, third.Card!.CurrentStamps);
        Assert.Equal(1, third.Card.AvailableRewards);

        // 4) Ödül kullandırılır; ikinci kez denenemez.
        var redeem = await cashierApi.PostAsync($"/api/v1/desk/shops/{shop.ShopId}/cards/{cardId}/redeem", null);
        Assert.Equal(HttpStatusCode.OK, redeem.StatusCode);
        Assert.Equal(0, (await redeem.Content.ReadFromJsonAsync<DeskActionResponse>())!.Card!.AvailableRewards);

        var redeemAgain = await cashierApi.PostAsync($"/api/v1/desk/shops/{shop.ShopId}/cards/{cardId}/redeem", null);
        await AssertApiErrorAsync(redeemAgain, HttpStatusCode.BadRequest, "VALIDATION");

        // 5) Müşteri kartını ve geçmişini görür.
        var myCards = await customerApi.GetFromJsonAsync<List<CustomerCardSummaryDto>>("/api/v1/me/cards");
        var myCard = Assert.Single(myCards!, c => c.CardId == cardId);
        Assert.Equal(0, myCard.CurrentStamps);
        Assert.Equal(3, myCard.LifetimeStamps);
        Assert.Equal(shop.Slug, myCard.ShopSlug);

        var history = await customerApi.GetFromJsonAsync<StampEventPageDto>($"/api/v1/me/cards/{cardId}/events");
        Assert.Contains(history!.Items, e => e.Type == "RewardEarned");
        Assert.Contains(history.Items, e => e.Type == "RewardUsed");
        Assert.Contains(history.Items, e => e.Source == "Tap");
        Assert.Contains(history.Items, e => e.Source == "Manual");
    }

    [E2EFact]
    public async Task Cooldown_BlocksSecondTapAndManualStamp()
    {
        var cashier = await fixture.CreateUserAsync(E2EFixture.CashierRole, "kasiyer");
        var customer = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "musteri");
        var shop = await fixture.CreateShopAsync(requiredStamps: 5, cooldownSeconds: 600, cashier);

        using var customerApi = await fixture.CreateApiClientAsync(customer);
        using var cashierApi = await fixture.CreateApiClientAsync(cashier);

        var first = await customerApi.PostAsJsonAsync("/api/v1/tap", new { slug = shop.Slug, key = shop.DeviceKey });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var cardId = (await first.Content.ReadFromJsonAsync<TapResponseDto>())!.CardId;

        var second = await customerApi.PostAsJsonAsync("/api/v1/tap", new { slug = shop.Slug, key = shop.DeviceKey });
        await AssertApiErrorAsync(second, HttpStatusCode.TooManyRequests, "COOLDOWN");

        var manual = await cashierApi.PostAsync($"/api/v1/desk/shops/{shop.ShopId}/cards/{cardId}/stamp", null);
        await AssertApiErrorAsync(manual, HttpStatusCode.TooManyRequests, "COOLDOWN");

        // Damga sayısı değişmemiş olmalı.
        var myCards = await customerApi.GetFromJsonAsync<List<CustomerCardSummaryDto>>("/api/v1/me/cards");
        Assert.Equal(1, Assert.Single(myCards!, c => c.CardId == cardId).CurrentStamps);
    }

    [E2EFact]
    public async Task Authorization_IsEnforcedAcrossRolesAndShops()
    {
        var cashier = await fixture.CreateUserAsync(E2EFixture.CashierRole, "kasiyer");
        var otherCashier = await fixture.CreateUserAsync(E2EFixture.CashierRole, "baska-kasiyer");
        var customer = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "musteri");
        var stranger = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "yabanci");
        var shop = await fixture.CreateShopAsync(requiredStamps: 5, cooldownSeconds: 0, cashier);

        using var customerApi = await fixture.CreateApiClientAsync(customer);
        var tap = await customerApi.PostAsJsonAsync("/api/v1/tap", new { slug = shop.Slug, key = shop.DeviceKey });
        var cardId = (await tap.Content.ReadFromJsonAsync<TapResponseDto>())!.CardId;

        // Token yok → 401 JSON (login sayfasına yönlendirme değil).
        using var anonymous = fixture.CreateClient();
        await AssertApiErrorAsync(await anonymous.GetAsync("/api/v1/me/cards"), HttpStatusCode.Unauthorized, "UNAUTHENTICATED");

        // Müşteri kasiyer API'sini kullanamaz.
        await AssertApiErrorAsync(await customerApi.GetAsync("/api/v1/desk/shops"), HttpStatusCode.Forbidden, "PERMISSION_DENIED");

        // Başka şubenin kasiyeri bu karta damga basamaz.
        using var otherCashierApi = await fixture.CreateApiClientAsync(otherCashier);
        await AssertApiErrorAsync(
            await otherCashierApi.PostAsync($"/api/v1/desk/shops/{shop.ShopId}/cards/{cardId}/stamp", null),
            HttpStatusCode.Forbidden, "PERMISSION_DENIED");

        // Başka bir müşteri bu kartın geçmişini göremez.
        using var strangerApi = await fixture.CreateApiClientAsync(stranger);
        await AssertApiErrorAsync(await strangerApi.GetAsync($"/api/v1/me/cards/{cardId}/events"), HttpStatusCode.NotFound, "NOT_FOUND");

        // Yanlış NFC anahtarı reddedilir.
        var wrongKey = await customerApi.PostAsJsonAsync("/api/v1/tap", new { slug = shop.Slug, key = "yanlis-anahtar-123" });
        await AssertApiErrorAsync(wrongKey, HttpStatusCode.BadRequest, "INVALID_DEVICE");
    }

    [E2EFact]
    public async Task Errors_AlwaysReturnTurkishApiErrorJson()
    {
        using var client = fixture.CreateClient();

        // Hatalı giriş
        var login = await client.PostAsJsonAsync("/api/v1/auth/token", new { email = "admin@damgio.com", password = "yanlis-sifre" });
        await AssertApiErrorAsync(login, HttpStatusCode.Unauthorized, "UNAUTHENTICATED");

        // Eksik alanlar → alan bazında VALIDATION detayları
        var empty = await client.PostAsJsonAsync("/api/v1/auth/token", new { });
        var emptyError = await AssertApiErrorAsync(empty, HttpStatusCode.BadRequest, "VALIDATION");
        Assert.NotNull(emptyError.Details);
        Assert.NotEmpty(emptyError.Details!);

        // Bozuk JSON
        var broken = await client.PostAsync("/api/v1/auth/token",
            new StringContent("{ \"email\": ", Encoding.UTF8, "application/json"));
        await AssertApiErrorAsync(broken, HttpStatusCode.BadRequest, "VALIDATION");

        // W8: bilinmeyen API adresi artık boş 404 değil, NOT_FOUND JSON döner.
        var unknown = await client.GetAsync("/api/v1/olmayan-adres");
        var unknownError = await AssertApiErrorAsync(unknown, HttpStatusCode.NotFound, "NOT_FOUND");
        Assert.Contains("/api/v1", unknownError.Message);

        // Yanlış HTTP yöntemi: MVC attribute route'larında bu istek 404 ile sonuçlanıyor (405 değil);
        // gövde yine standart ApiErrorResponse JSON olmalı.
        var wrongMethod = await client.GetAsync("/api/v1/auth/token");
        Assert.True(wrongMethod.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
            $"GET /api/v1/auth/token → {(int)wrongMethod.StatusCode}");
        var wrongMethodError = await wrongMethod.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Contains(wrongMethodError!.Code, new[] { "NOT_FOUND", "METHOD_NOT_ALLOWED" });
    }

    private static async Task<DeskActionResponse> StampAsync(HttpClient cashierApi, TestShop shop, int cardId)
    {
        var response = await cashierApi.PostAsync($"/api/v1/desk/shops/{shop.ShopId}/cards/{cardId}/stamp", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DeskActionResponse>())!;
    }

    private static async Task<ApiErrorResponse> AssertApiErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal(code, error!.Code);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
        return error;
    }
}
