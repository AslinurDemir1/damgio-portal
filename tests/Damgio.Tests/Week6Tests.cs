using System.ComponentModel.DataAnnotations;
using Damgio.Core.Entities;
using Damgio.Core.Enums;
using Damgio.Core.Rules;
using Damgio.Web.Auth;
using Damgio.Web.Models.Api.Auth;
using Damgio.Web.Models.Api.Common;
using Damgio.Web.Models.Api.Customer;
using Damgio.Web.Models.Desk;
using Damgio.Web.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Xunit;

namespace Damgio.Tests;

/// <summary>Hafta 6 (Zehra): damga kuralları, JWT, geçmiş, kasiyer kısıtları ve validasyon sertleştirme.</summary>
public class Week6Tests
{
    private static readonly DateTime Now = new(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static IList<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static LoyaltyProgram MakeProgram(int required = 3, int cooldown = 180) => new()
    {
        Name = "Test",
        RewardName = "Kahve",
        RequiredStamps = required,
        StampCooldownSeconds = cooldown,
    };

    private static StampCard MakeCard(int current = 0, DateTime? lastStampAt = null) => new()
    {
        UserId = "customer-1",
        CurrentStamps = current,
        LifetimeStamps = current,
        LastStampAt = lastStampAt,
    };

    // ---------- StampRules (D07 / D08) ----------

    [Theory]
    [InlineData(null, 180, 0)]
    [InlineData(-200.0, 180, 0)]
    [InlineData(-60.0, 180, 120)]
    [InlineData(-179.5, 180, 1)]
    [InlineData(-10.0, 0, 0)]
    public void GetRemainingCooldownSeconds_ReturnsExpected(double? secondsAgo, int cooldown, int expected)
    {
        DateTime? last = secondsAgo.HasValue ? Now.AddSeconds(secondsAgo.Value) : null;
        Assert.Equal(expected, StampRules.GetRemainingCooldownSeconds(last, cooldown, Now));
    }

    [Fact]
    public void ApplyStamp_BelowTarget_AddsStampAndUpdatesTimestamps()
    {
        var card = MakeCard(current: 1);

        var result = StampRules.ApplyStamp(card, MakeProgram(required: 3), Now);

        Assert.Equal(StampOutcome.Stamped, result.Outcome);
        Assert.Equal(StampEventType.Stamp, result.EventType);
        Assert.Equal(2, card.CurrentStamps);
        Assert.Equal(2, card.LifetimeStamps);
        Assert.Equal(Now, card.LastStampAt);
        Assert.Equal(Now, card.UpdatedAt);
    }

    [Fact]
    public void ApplyStamp_ReachingTarget_EarnsRewardAndResetsCycle()
    {
        var card = MakeCard(current: 2);

        var result = StampRules.ApplyStamp(card, MakeProgram(required: 3), Now);

        Assert.Equal(StampOutcome.RewardEarned, result.Outcome);
        Assert.Equal(StampEventType.RewardEarned, result.EventType);
        Assert.Equal(0, card.CurrentStamps);
        Assert.Equal(3, card.LifetimeStamps);
    }

    [Fact]
    public void ApplyStamp_DuringCooldown_ChangesNothing()
    {
        var last = Now.AddSeconds(-30);
        var card = MakeCard(current: 1, lastStampAt: last);

        var result = StampRules.ApplyStamp(card, MakeProgram(required: 3, cooldown: 180), Now);

        Assert.Equal(StampOutcome.Cooldown, result.Outcome);
        Assert.False(result.Changed);
        Assert.Null(result.EventType);
        Assert.Equal(150, result.RemainingCooldownSeconds);
        Assert.Equal(1, card.CurrentStamps);
        Assert.Equal(1, card.LifetimeStamps);
        Assert.Equal(last, card.LastStampAt);
    }

    [Fact]
    public void ApplyStamp_InvalidRequiredStamps_TreatedAsOne()
    {
        var card = MakeCard();

        var result = StampRules.ApplyStamp(card, MakeProgram(required: 0, cooldown: 0), Now);

        Assert.Equal(StampOutcome.RewardEarned, result.Outcome);
        Assert.Equal(0, card.CurrentStamps);
    }

    [Fact]
    public void GetAvailableRewards_CountsEarnedMinusUsed_NeverNegative()
    {
        var events = new[]
        {
            StampEventType.Stamp, StampEventType.RewardEarned, StampEventType.RewardEarned, StampEventType.RewardUsed,
        };

        Assert.Equal(1, StampRules.GetAvailableRewards(events));
        Assert.Equal(0, StampRules.GetAvailableRewards([StampEventType.RewardUsed]));
        Assert.Equal(0, StampRules.GetAvailableRewards(1, 3));
        Assert.Equal(2, StampRules.GetAvailableRewards(5, 3));
    }

    // ---------- JWT (D05) ----------

    private static JwtOptions JwtSettings(string? key = null) => new()
    {
        Issuer = "damgio-portal",
        Audience = "damgio-clients",
        SigningKey = key ?? "test-signing-key-that-is-long-enough-1234567890",
        ExpiresMinutes = 60,
    };

    private static JwtTokenService TokenService(JwtOptions options, DateTimeOffset? now = null) =>
        new(Options.Create(options), now.HasValue ? new FixedTimeProvider(now.Value) : TimeProvider.System);

    [Fact]
    public async Task JwtTokenService_CreatesValidTokenWithUserAndRoleClaims()
    {
        var options = JwtSettings();
        var issued = TokenService(options).CreateToken("user-42", "kasiyer@damgio.com", "Demo Kasiyer", ["Cashier", "Customer"]);

        Assert.Equal(3600, issued.ExpiresInSeconds);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            issued.AccessToken, JwtTokenService.CreateValidationParameters(options));

        Assert.True(result.IsValid, result.Exception?.Message);
        var identity = result.ClaimsIdentity;
        Assert.Equal("user-42", identity.FindFirst(JwtClaimNames.Subject)?.Value);
        Assert.Equal("kasiyer@damgio.com", identity.FindFirst(JwtClaimNames.Email)?.Value);
        Assert.Equal("Demo Kasiyer", identity.Name);
        Assert.Contains(identity.FindAll(JwtClaimNames.Role), c => c.Value == "Cashier");
        Assert.Contains(identity.FindAll(JwtClaimNames.Role), c => c.Value == "Customer");
    }

    [Fact]
    public async Task JwtTokenService_TokenSignedWithOtherKey_IsRejected()
    {
        var issued = TokenService(JwtSettings()).CreateToken("user-1", null, null, ["Customer"]);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            issued.AccessToken,
            JwtTokenService.CreateValidationParameters(JwtSettings("another-signing-key-that-is-long-enough-000")));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task JwtTokenService_ExpiredToken_IsRejected()
    {
        var options = JwtSettings();
        var issued = TokenService(options, DateTimeOffset.UtcNow.AddDays(-1)).CreateToken("user-1", null, null, ["Customer"]);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            issued.AccessToken, JwtTokenService.CreateValidationParameters(options));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short-key")]
    public void JwtTokenService_ShortSigningKey_Throws(string key)
    {
        Assert.Throws<InvalidOperationException>(() => JwtTokenService.CreateSigningKey(key));
    }

    [Fact]
    public void ApiAuthorizeAttribute_UsesApiPolicyScheme()
    {
        Assert.Equal(ApiAuthDefaults.Scheme, new ApiAuthorizeAttribute().AuthenticationSchemes);
    }

    [Theory]
    [InlineData("admin@damgio.com", "Admin123*", true)]
    [InlineData("", "Admin123*", false)]
    [InlineData("not-an-email", "Admin123*", false)]
    [InlineData("admin@damgio.com", "", false)]
    public void TokenRequest_Validation(string email, string password, bool valid)
    {
        var results = Validate(new TokenRequest { Email = email, Password = password });
        Assert.Equal(valid, results.Count == 0);
    }

    // ---------- Validation hardening ----------

    [Fact]
    public void ApiErrorResponse_FromModelState_ListsFieldErrors()
    {
        var modelState = new ModelStateDictionary();
        modelState.AddModelError("Email", "E-posta alanı zorunludur.");
        modelState.AddModelError("Password", "Şifre alanı zorunludur.");

        var error = ApiErrorResponse.FromModelState(modelState);

        Assert.Equal("VALIDATION", error.Code);
        Assert.NotNull(error.Details);
        Assert.Equal(new[] { "E-posta alanı zorunludur." }, error.Details!["Email"]);
        Assert.True(error.Details.ContainsKey("Password"));
    }

    [Theory]
    [InlineData("kadikoy-damgio-cafe", "damgio-tokmak-secret-2026", true)]
    [InlineData("kadikoy damgio", "damgio-tokmak-secret-2026", false)]
    [InlineData("kadikoy-damgio-cafe", "short", false)]
    public void TapRequest_Validation(string slug, string key, bool valid)
    {
        var results = Validate(new TapRequest { Slug = slug, Key = key });
        Assert.Equal(valid, results.Count == 0);
    }

    // ---------- Cashier desk ----------

    [Theory]
    [InlineData(null, null)]
    [InlineData("   ", null)]
    [InlineData("a", null)]
    [InlineData("7", "7")]
    [InlineData("  Ay  ", "Ay")]
    [InlineData("0555 123 45 67", "0555 123 45 67")]
    public void DeskService_NormalizeSearch(string? input, string? expected)
    {
        Assert.Equal(expected, DeskService.NormalizeSearch(input));
    }

    [Fact]
    public void DeskService_NormalizeSearch_RejectsTooLong()
    {
        Assert.Null(DeskService.NormalizeSearch(new string('x', DeskService.MaxSearchLength + 1)));
    }

    [Theory]
    [InlineData("ayşe", "%ayşe%")]
    [InlineData("50%", "%50\\%%")]
    [InlineData("a_b", "%a\\_b%")]
    public void DeskService_ToLikePattern_EscapesWildcards(string input, string expected)
    {
        Assert.Equal(expected, DeskService.ToLikePattern(input));
    }

    [Fact]
    public void DeskCardViewModel_CanStampNow_FollowsRemainingCooldown()
    {
        Assert.True(new DeskCardViewModel { RemainingCooldownSeconds = 0 }.CanStampNow);
        Assert.False(new DeskCardViewModel { RemainingCooldownSeconds = 42 }.CanStampNow);
    }

    // ---------- StampEvents history ----------

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(3, 20, 3, 20)]
    [InlineData(-5, 500, 1, StampHistoryQuery.MaxPageSize)]
    public void StampHistoryQuery_Normalize_ClampsPaging(int page, int size, int expectedPage, int expectedSize)
    {
        var q = new StampHistoryQuery(page, size).Normalize();
        Assert.Equal(expectedPage, q.Page);
        Assert.Equal(expectedSize, q.PageSize);
    }

    [Theory]
    [InlineData("RewardEarned", StampEventType.RewardEarned)]
    [InlineData("rewardused", StampEventType.RewardUsed)]
    [InlineData("Stamp", StampEventType.Stamp)]
    [InlineData("", null)]
    [InlineData("unknown", null)]
    [InlineData("99", null)]
    public void StampEventLabels_ParseType(string input, StampEventType? expected)
    {
        Assert.Equal(expected, StampEventLabels.ParseType(input));
    }

    [Fact]
    public void StampEventLabels_HaveTurkishTexts()
    {
        Assert.Equal("Ödül Kazanıldı", StampEventLabels.TypeLabel(StampEventType.RewardEarned));
        Assert.Equal("Kasa Manuel", StampEventLabels.SourceLabel(StampSource.Manual));
        Assert.Equal("NFC / QR Dokunma", StampEventLabels.SourceLabel(StampSource.Tap));
    }

    [Fact]
    public void StampEventPageDto_TotalPages()
    {
        Assert.Equal(3, new Damgio.Web.Models.Api.StampCards.StampEventPageDto { PageSize = 20, TotalCount = 41 }.TotalPages);
        Assert.Equal(0, new Damgio.Web.Models.Api.StampCards.StampEventPageDto { PageSize = 20, TotalCount = 0 }.TotalPages);
    }
}
