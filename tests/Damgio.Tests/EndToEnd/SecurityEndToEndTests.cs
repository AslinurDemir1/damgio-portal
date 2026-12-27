using System.Net;
using System.Net.Http.Json;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Models.Api.Common;
using Damgio.Web.Models.Api.Customer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Damgio.Tests.EndToEnd;

/// <summary>
/// Hafta 9 — güvenlik incelemesinin uçtan uca kanıtları: iptal edilen token'lar ve eşzamanlı NFC dokunuşları.
/// </summary>
[Collection(E2ECollection.Name)]
public class SecurityEndToEndTests(E2EFixture fixture)
{
    [E2EFact]
    public async Task LockedAccount_ExistingTokenIsRejectedImmediately()
    {
        var customer = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "kilitlenen");
        using var api = await fixture.CreateApiClientAsync(customer);
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/v1/me/cards")).StatusCode);

        // UsersController.Lock ile aynı adımlar.
        await WithUserAsync(customer.Id, async (users, user) =>
        {
            Assert.True((await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100))).Succeeded);
            Assert.True((await users.UpdateSecurityStampAsync(user)).Succeeded);
        });

        await AssertRevokedAsync(await api.GetAsync("/api/v1/me/cards"));
    }

    [E2EFact]
    public async Task RemovedCashierRole_OldTokenCannotUseDesk()
    {
        var cashier = await fixture.CreateUserAsync(E2EFixture.CashierRole, "eski-kasiyer");
        await fixture.CreateShopAsync(requiredStamps: 5, cooldownSeconds: 0, cashier);
        using var api = await fixture.CreateApiClientAsync(cashier);
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/v1/desk/shops")).StatusCode);

        // UsersController.UpdateRoles ile aynı adımlar.
        await WithUserAsync(cashier.Id, async (users, user) =>
        {
            Assert.True((await users.RemoveFromRoleAsync(user, E2EFixture.CashierRole)).Succeeded);
            Assert.True((await users.UpdateSecurityStampAsync(user)).Succeeded);
        });

        await AssertRevokedAsync(await api.GetAsync("/api/v1/desk/shops"));
    }

    [E2EFact]
    public async Task ConcurrentWebTaps_WriteExactlyOneStamp()
    {
        var customer = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "hizli-dokunan");
        var shop = await fixture.CreateShopAsync(requiredStamps: 5, cooldownSeconds: 600);
        using var web = await fixture.CreateWebClientAsync(customer.Email, customer.Password);

        // Kart henüz yok: istekler hem kart açmada hem damgada yarışır.
        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => web.GetAsync($"/s/{shop.Slug}/tap?k={shop.DeviceKey}")));

        Assert.All(responses, r =>
        {
            Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
            Assert.EndsWith($"/s/{shop.Slug}", r.Headers.Location!.ToString());
        });

        using var api = await fixture.CreateApiClientAsync(customer);
        var card = Assert.Single((await api.GetFromJsonAsync<List<CustomerCardSummaryDto>>("/api/v1/me/cards"))!);
        Assert.Equal(1, card.CurrentStamps);
        Assert.Equal(1, card.LifetimeStamps);
    }

    [E2EFact]
    public async Task ConcurrentApiTaps_WriteExactlyOneStamp()
    {
        var customer = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "hizli-api");
        var shop = await fixture.CreateShopAsync(requiredStamps: 5, cooldownSeconds: 600);
        using var api = await fixture.CreateApiClientAsync(customer);

        // Kart henüz yok: istekler hem kart açmada hem damgada yarışır. Biri 200, diğerleri 429; hiçbiri 500 değil.
        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => api.PostAsJsonAsync("/api/v1/tap", new { slug = shop.Slug, key = shop.DeviceKey })));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests));

        var card = Assert.Single((await api.GetFromJsonAsync<List<CustomerCardSummaryDto>>("/api/v1/me/cards"))!);
        Assert.Equal(1, card.LifetimeStamps);
    }

    [E2EFact]
    public async Task ConcurrentCardPageVisits_CreateOneCardWithoutErrors()
    {
        var customer = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "ilk-ziyaret");
        var shop = await fixture.CreateShopAsync(requiredStamps: 5, cooldownSeconds: 0);
        using var web = await fixture.CreateWebClientAsync(customer.Email, customer.Password);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => web.GetAsync($"/s/{shop.Slug}")));
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        using var api = await fixture.CreateApiClientAsync(customer);
        Assert.Single((await api.GetFromJsonAsync<List<CustomerCardSummaryDto>>("/api/v1/me/cards"))!);
    }

    [E2EFact]
    public async Task WebLogin_LocksAccountAfterRepeatedWrongPasswords()
    {
        var customer = await fixture.CreateUserAsync(E2EFixture.CustomerRole, "sifre-deneyen");
        using var web = fixture.CreateClient();

        HttpResponseMessage? last = null;
        for (var i = 0; i < 5; i++)
        {
            last = await E2EFixture.PostFormAsync(web, "/Account/Login", new Dictionary<string, string>
            {
                ["Email"] = customer.Email,
                ["Password"] = "yanlis-sifre-1",
            });
        }

        Assert.Contains("kilitli", System.Net.WebUtility.HtmlDecode(await last!.Content.ReadAsStringAsync()));

        // Doğru şifre de kilit süresince kabul edilmez.
        var correct = await E2EFixture.PostFormAsync(web, "/Account/Login", new Dictionary<string, string>
        {
            ["Email"] = customer.Email,
            ["Password"] = customer.Password,
        });
        Assert.Equal(HttpStatusCode.OK, correct.StatusCode);
    }

    private async Task WithUserAsync(string userId, Func<UserManager<AppUser>, AppUser, Task> action)
    {
        using var scope = fixture.Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        await action(users, (await users.FindByIdAsync(userId))!);
    }

    private static async Task AssertRevokedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal("UNAUTHENTICATED", error!.Code);
        Assert.Contains("artık geçerli değil", error.Message);
    }
}
