using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Damgio.Core.Common;
using Damgio.Core.Constants;
using Damgio.Core.Entities;
using Damgio.Core.Enums;
using Damgio.Infrastructure.Data;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Models.Api.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Xunit;

namespace Damgio.Tests.EndToEnd;

/// <summary>
/// W8 end-to-end tests run the real app (all middleware, MVC, API, Identity, EF Core) against a real PostgreSQL.
/// Each test run creates its own throw-away database <c>damgio_e2e_&lt;guid&gt;</c>, applies the migrations,
/// seeds the demo data and drops the database at the end.
/// <para>
/// Server: <c>DAMGIO_E2E_CONNECTION</c>, otherwise <c>ConnectionStrings__Default</c> (already set in CI).
/// Only the server / user / password are used; the database name is replaced.
/// When neither is set the tests are reported as skipped.
/// </para>
/// </summary>
public static class E2EDatabase
{
    public static string? BaseConnectionString =>
        NonEmpty(Environment.GetEnvironmentVariable("DAMGIO_E2E_CONNECTION"))
        ?? NonEmpty(Environment.GetEnvironmentVariable("ConnectionStrings__Default"));

    public const string SkipReason =
        "Uçtan uca testler için PostgreSQL gerekli: DAMGIO_E2E_CONNECTION (veya ConnectionStrings__Default) ortam değişkenini ayarlayın.";

    private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}

/// <summary><c>[Fact]</c> that is skipped when no PostgreSQL is configured for end-to-end tests.</summary>
public sealed class E2EFactAttribute : FactAttribute
{
    public E2EFactAttribute()
    {
        if (E2EDatabase.BaseConnectionString is null)
        {
            Skip = E2EDatabase.SkipReason;
        }
    }
}

[CollectionDefinition(Name)]
public sealed class E2ECollection : ICollectionFixture<E2EFixture>
{
    public const string Name = "E2E";
}

/// <summary>The real app on a test server, pointed at the throw-away database.</summary>
public sealed class DamgioWebFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Jwt:SigningKey", "e2e-only-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz");

        // Make sure the DbContext uses the test database even if user-secrets / env vars point elsewhere.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        });
    }
}

public sealed record TestUser(string Id, string Email, string Password, string FullName);

public sealed record TestShop(int ShopId, string Slug, string Name, int ProgramId, int RequiredStamps, string DeviceKey);

public sealed class E2EFixture : IAsyncLifetime
{
    public const string Password = "E2eTest123*";

    private DamgioWebFactory? _factory;

    public DamgioWebFactory Factory =>
        _factory ?? throw new InvalidOperationException(E2EDatabase.SkipReason);

    public async Task InitializeAsync()
    {
        var baseConnection = E2EDatabase.BaseConnectionString;
        if (baseConnection is null)
        {
            return; // every [E2EFact] is skipped
        }

        var connection = new NpgsqlConnectionStringBuilder(baseConnection)
        {
            Database = $"damgio_e2e_{Guid.NewGuid():N}",
        };

        _factory = new DamgioWebFactory(connection.ConnectionString);

        // Starting the host runs DbSeeder once (it fails quietly: the database does not exist yet).
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
        }

        await DbSeeder.SeedAsync(_factory.Services);
    }

    public async Task DisposeAsync()
    {
        if (_factory is null)
        {
            return;
        }

        try
        {
            using var scope = _factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeletedAsync();
        }
        catch
        {
            // Leaving a test database behind must not fail the run.
        }

        await _factory.DisposeAsync();
    }

    /// <summary>Client that keeps cookies and does not follow redirects (so tests can assert on them).</summary>
    public HttpClient CreateClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true,
    });

    /// <summary>Creates a user with a unique e-mail in the given role.</summary>
    public async Task<TestUser> CreateUserAsync(string role, string label)
    {
        using var scope = Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var unique = Guid.NewGuid().ToString("N")[..10];
        var email = $"{label}-{unique}@e2e.damgio.test";
        var fullName = $"E2E {label} {unique}";

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow,
        };

        var created = await users.CreateAsync(user, Password);
        Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));
        Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);

        return new TestUser(user.Id, email, Password, fullName);
    }

    /// <summary>Creates an active shop + program + NFC device; <paramref name="cashier"/> becomes a member.</summary>
    public async Task<TestShop> CreateShopAsync(int requiredStamps, int cooldownSeconds, TestUser? cashier = null)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;
        var unique = Guid.NewGuid().ToString("N")[..8];
        var deviceKey = $"e2e-device-key-{Guid.NewGuid():N}";

        var shop = new Shop
        {
            Name = $"E2E Kafe {unique}",
            Slug = $"e2e-kafe-{unique}",
            Address = "Test Sokak 1",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var program = new LoyaltyProgram
        {
            Name = $"{requiredStamps} Kahveye 1 İkram",
            RequiredStamps = requiredStamps,
            RewardName = "Bedava Kahve",
            StampCooldownSeconds = cooldownSeconds,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
        shop.Programs.Add(program);
        db.Shops.Add(shop);
        await db.SaveChangesAsync();

        db.Devices.Add(new Device
        {
            ShopId = shop.Id,
            ProgramId = program.Id,
            Name = "E2E Tokmak",
            KeyHash = DeviceKeyHelper.ComputeHash(deviceKey),
            IsActive = true,
            CreatedAt = now,
        });

        if (cashier is not null)
        {
            db.ShopMembers.Add(new ShopMember { ShopId = shop.Id, UserId = cashier.Id, Role = ShopRole.Cashier, CreatedAt = now });
        }

        await db.SaveChangesAsync();

        return new TestShop(shop.Id, shop.Slug, shop.Name, program.Id, requiredStamps, deviceKey);
    }

    /// <summary>API client authenticated with a JWT from <c>POST /api/v1/auth/token</c>.</summary>
    public async Task<HttpClient> CreateApiClientAsync(TestUser user)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/token", new { email = user.Email, password = user.Password });
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.False(string.IsNullOrEmpty(token?.AccessToken));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return client;
    }

    /// <summary>Signs in through the real login form (antiforgery token included) and returns the cookie client.</summary>
    public async Task<HttpClient> CreateWebClientAsync(string email, string password)
    {
        var client = CreateClient();
        var response = await PostFormAsync(client, "/Account/Login", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
        });

        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    /// <summary>GETs the form page, copies its antiforgery token and posts the fields.</summary>
    public static async Task<HttpResponseMessage> PostFormAsync(HttpClient client, string url, IDictionary<string, string> fields)
    {
        var page = await client.GetStringAsync(url);
        var match = Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(match.Success, $"{url} sayfasında antiforgery token bulunamadı.");

        var form = new Dictionary<string, string>(fields) { ["__RequestVerificationToken"] = match.Groups[1].Value };
        return await client.PostAsync(url, new FormUrlEncodedContent(form));
    }

    public static string CustomerRole => Roles.Customer;
    public static string CashierRole => Roles.Cashier;
}
