using System.Text;
using Damgio.Core.Constants;
using Damgio.Web.Models.Admin;
using Damgio.Web.Services;
using Xunit;

namespace Damgio.Tests;

/// <summary>Hafta 7 (Zehra): kullanıcı yönetimi kuralları ve dönem özeti hesaplamaları.</summary>
public class Week7Tests
{
    // ---------- Kullanıcı yönetimi: roller ----------

    [Fact]
    public void SanitizeRoles_KeepsOnlyKnownRoles_InFixedOrder_WithoutDuplicates()
    {
        var result = UserAdminRules.SanitizeRoles(["Customer", "  admin ", "Hacker", null, "", "Customer"]);

        Assert.Equal(new[] { Roles.Admin, Roles.Customer }, result);
    }

    [Fact]
    public void SanitizeRoles_Null_ReturnsEmpty()
    {
        Assert.Empty(UserAdminRules.SanitizeRoles(null));
    }

    [Fact]
    public void DiffRoles_ReturnsRolesToAddAndRemove()
    {
        var (toAdd, toRemove) = UserAdminRules.DiffRoles(
            [Roles.Customer, Roles.Cashier],
            [Roles.Customer, Roles.Admin]);

        Assert.Equal(new[] { Roles.Admin }, toAdd);
        Assert.Equal(new[] { Roles.Cashier }, toRemove);
    }

    [Fact]
    public void DiffRoles_SameRoles_NoChanges()
    {
        var (toAdd, toRemove) = UserAdminRules.DiffRoles([Roles.Admin], [Roles.Admin]);

        Assert.Empty(toAdd);
        Assert.Empty(toRemove);
    }

    [Fact]
    public void ValidateRoleChange_EmptyRoles_IsRejected()
    {
        var error = UserAdminRules.ValidateRoleChange("admin1", "user1", targetIsAdmin: false, [], adminCount: 2);

        Assert.NotNull(error);
    }

    [Fact]
    public void ValidateRoleChange_AdminCannotRemoveOwnAdminRole()
    {
        var error = UserAdminRules.ValidateRoleChange("admin1", "admin1", targetIsAdmin: true, [Roles.Customer], adminCount: 3);

        Assert.Equal("Kendi Admin rolünüzü kaldıramazsınız.", error);
    }

    [Fact]
    public void ValidateRoleChange_LastAdminCannotLoseAdminRole()
    {
        var error = UserAdminRules.ValidateRoleChange("admin1", "admin2", targetIsAdmin: true, [Roles.Cashier], adminCount: 1);

        Assert.Equal("Sistemdeki son Admin'in rolü kaldırılamaz.", error);
    }

    [Fact]
    public void ValidateRoleChange_RemovingAdminFromOtherAdmin_AllowedWhenAnotherAdminRemains()
    {
        var error = UserAdminRules.ValidateRoleChange("admin1", "admin2", targetIsAdmin: true, [Roles.Cashier], adminCount: 2);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateRoleChange_PromotingCustomerToCashier_IsAllowed()
    {
        var error = UserAdminRules.ValidateRoleChange("admin1", "user1", targetIsAdmin: false, [Roles.Customer, Roles.Cashier], adminCount: 1);

        Assert.Null(error);
    }

    // ---------- Kullanıcı yönetimi: kilitleme ----------

    [Fact]
    public void ValidateLock_SelfLock_IsRejected()
    {
        Assert.Equal("Kendi hesabınızı kilitleyemezsiniz.",
            UserAdminRules.ValidateLock("admin1", "admin1", targetIsAdmin: true, activeAdminCount: 5));
    }

    [Fact]
    public void ValidateLock_LastActiveAdmin_IsRejected()
    {
        Assert.NotNull(UserAdminRules.ValidateLock("admin1", "admin2", targetIsAdmin: true, activeAdminCount: 1));
    }

    [Fact]
    public void ValidateLock_Customer_IsAllowed()
    {
        Assert.Null(UserAdminRules.ValidateLock("admin1", "user1", targetIsAdmin: false, activeAdminCount: 1));
    }

    [Fact]
    public void IsLocked_OnlyWhenLockoutEndInFuture()
    {
        var now = new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);

        Assert.False(UserAdminRules.IsLocked(null, now));
        Assert.False(UserAdminRules.IsLocked(now.AddMinutes(-1), now));
        Assert.True(UserAdminRules.IsLocked(now.AddYears(100), now));
    }

    // ---------- Kullanıcı yönetimi: sayfalama ve arama ----------

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(20, 1)]
    [InlineData(21, 2)]
    [InlineData(100, 5)]
    public void TotalPages_UsesPageSizeOf20(int total, int expected)
    {
        Assert.Equal(expected, UserAdminRules.TotalPages(total));
    }

    [Theory]
    [InlineData(-3, 4, 1)]
    [InlineData(2, 4, 2)]
    [InlineData(9, 4, 4)]
    [InlineData(5, 0, 1)]
    public void ClampPage_StaysInRange(int page, int totalPages, int expected)
    {
        Assert.Equal(expected, UserAdminRules.ClampPage(page, totalPages));
    }

    [Fact]
    public void NormalizeSearch_TrimsAndIgnoresTooShortOrTooLong()
    {
        Assert.Equal("zehra", UserAdminRules.NormalizeSearch("  zehra "));
        Assert.Null(UserAdminRules.NormalizeSearch("a"));
        Assert.Null(UserAdminRules.NormalizeSearch("   "));
        Assert.Null(UserAdminRules.NormalizeSearch(new string('x', 101)));
    }

    [Fact]
    public void RoleLabel_IsTurkish()
    {
        Assert.Equal("Kasiyer", UserAdminRules.RoleLabel(Roles.Cashier));
        Assert.Equal("Müşteri", UserAdminRules.RoleLabel(Roles.Customer));
    }

    // ---------- Dönem özeti ----------

    [Theory]
    [InlineData(7, 7)]
    [InlineData(30, 30)]
    [InlineData(90, 90)]
    [InlineData(0, 30)]
    [InlineData(365, 30)]
    public void NormalizeDays_AllowsOnly7_30_90(int input, int expected)
    {
        Assert.Equal(expected, AdminSummaryCalculator.NormalizeDays(input));
    }

    [Fact]
    public void GetPeriodWindows_CurrentAndPreviousHaveEqualLength()
    {
        var now = new DateTime(2026, 12, 18, 15, 30, 0, DateTimeKind.Utc);

        var (currentStart, previousStart) = AdminSummaryCalculator.GetPeriodWindows(now, 7);

        Assert.Equal(new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc), currentStart);
        Assert.Equal(new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc), previousStart);
        Assert.Equal(DateTimeKind.Utc, currentStart.Kind);
    }

    [Theory]
    [InlineData(120, 100, 20.0)]
    [InlineData(50, 100, -50.0)]
    [InlineData(100, 100, 0.0)]
    [InlineData(1, 3, -66.7)]
    [InlineData(0, 0, 0.0)]
    public void ChangePercent_ComparesWithPreviousPeriod(int current, int previous, double expected)
    {
        Assert.Equal((double?)expected, AdminSummaryCalculator.ChangePercent(current, previous));
    }

    [Fact]
    public void ChangePercent_PreviousZero_CurrentPositive_IsNew()
    {
        Assert.Null(AdminSummaryCalculator.ChangePercent(5, 0));
    }

    [Theory]
    [InlineData(0, 7, 0)]
    [InlineData(1, 7, 0)]
    [InlineData(2, 7, 1)]
    [InlineData(4, 7, 2)]
    [InlineData(6, 7, 3)]
    [InlineData(10, 7, 3)]
    [InlineData(3, 0, 0)]
    public void ProgressBucketIndex_PlacesCardInQuarter(int current, int required, int expected)
    {
        Assert.Equal(expected, AdminSummaryCalculator.ProgressBucketIndex(current, required));
    }

    [Theory]
    [InlineData(6, 7, true)]
    [InlineData(5, 7, false)]
    [InlineData(0, 1, false)]
    [InlineData(0, 0, false)]
    public void IsNearReward_WhenOneStampLeft(int current, int required, bool expected)
    {
        Assert.Equal(expected, AdminSummaryCalculator.IsNearReward(current, required));
    }

    [Fact]
    public void WeekdayIndex_MondayIsZero_SundayIsSix()
    {
        Assert.Equal(0, AdminSummaryCalculator.WeekdayIndex(new DateTime(2026, 12, 14))); // Pazartesi
        Assert.Equal(4, AdminSummaryCalculator.WeekdayIndex(new DateTime(2026, 12, 18))); // Cuma
        Assert.Equal(6, AdminSummaryCalculator.WeekdayIndex(new DateTime(2026, 12, 20))); // Pazar
    }

    [Fact]
    public void Average_HandlesZeroCount()
    {
        Assert.Equal(0.0, AdminSummaryCalculator.Average(10, 0));
        Assert.Equal(3.3, AdminSummaryCalculator.Average(10, 3));
    }

    [Fact]
    public void BuildProgramSummaryCsv_HasBomHeaderAndEscapedFields()
    {
        var rows = new[]
        {
            new ProgramSummaryRowViewModel
            {
                ProgramName = "7 Kahveye 1 İkram",
                ShopName = "Kadıköy, Moda",
                IsActive = true,
                RequiredStamps = 7,
                RewardName = "=Bedava kahve",
                CardCount = 3,
                ActiveCardsInPeriod = 2,
                StampsInPeriod = 9,
                RewardsEarnedInPeriod = 1,
                RewardsUsedInPeriod = 1,
                AverageLifetimeStamps = 4.5,
                NearRewardCards = 1
            }
        };

        var bytes = AdminSummaryCalculator.BuildProgramSummaryCsv(rows);
        var preamble = Encoding.UTF8.GetPreamble();

        Assert.Equal(preamble, bytes.Take(preamble.Length).ToArray());

        var lines = Encoding.UTF8.GetString(bytes, preamble.Length, bytes.Length - preamble.Length)
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(2, lines.Length);
        Assert.StartsWith("Program,Isletme,Durum", lines[0]);
        Assert.Equal("7 Kahveye 1 İkram,\"Kadıköy, Moda\",Aktif,7,'=Bedava kahve,3,2,9,1,1,4.5,1", lines[1]);
    }
}
