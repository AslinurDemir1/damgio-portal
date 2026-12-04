namespace Damgio.Web.Models.Admin;

public class AdminDashboardViewModel
{
    public int TotalShops { get; set; }
    public int ActiveShops { get; set; }
    public int TotalPrograms { get; set; }
    public int ActivePrograms { get; set; }
    public int TotalDevices { get; set; }
    public int ActiveDevices { get; set; }
    public int TotalCards { get; set; }
    public int TotalCustomers { get; set; }

    public int TotalStampsGiven { get; set; }
    public int TotalTapStamps { get; set; }
    public int TotalManualStamps { get; set; }
    public int TotalRewardsEarned { get; set; }
    public int TotalRewardsUsed { get; set; }
    public int PendingRewards => Math.Max(0, TotalRewardsEarned - TotalRewardsUsed);

    public List<AdminRecentEventViewModel> RecentEvents { get; set; } = new();
}

public class AdminReportsViewModel
{
    public int? SelectedShopId { get; set; }
    public int Days { get; set; } = 30;
    public List<AdminShopOptionViewModel> Shops { get; set; } = new();

    public int FilteredStamps { get; set; }
    public int FilteredTapStamps { get; set; }
    public int FilteredManualStamps { get; set; }
    public int FilteredRewardsEarned { get; set; }
    public int FilteredRewardsUsed { get; set; }
    public int PendingRewardsInScope => Math.Max(0, FilteredRewardsEarned - FilteredRewardsUsed);

    public double TapSharePercent { get; set; }
    public double ManualSharePercent { get; set; }
    public double RedemptionRatePercent { get; set; }

    public List<ShopMetricsRowViewModel> ShopMetrics { get; set; } = new();
    public List<DailyActivityViewModel> DailyActivity { get; set; } = new();
    public List<AdminRecentEventViewModel> RecentEvents { get; set; } = new();
}

public class AdminShopOptionViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class ShopMetricsRowViewModel
{
    public int ShopId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string ShopSlug { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int ProgramCount { get; set; }
    public int DeviceCount { get; set; }
    public int CardCount { get; set; }
    public int TotalStamps { get; set; }
    public int TapStamps { get; set; }
    public int ManualStamps { get; set; }
    public int RewardsEarned { get; set; }
    public int RewardsUsed { get; set; }
    public int PendingRewards => Math.Max(0, RewardsEarned - RewardsUsed);
    public double RedemptionRatePercent { get; set; }
}

public class DailyActivityViewModel
{
    public DateTime Date { get; set; }
    public int TapStamps { get; set; }
    public int ManualStamps { get; set; }
    public int RewardsEarned { get; set; }
    public int RewardsUsed { get; set; }
    public int TotalStamps => TapStamps + ManualStamps;
}

public class AdminRecentEventViewModel
{
    public long EventId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string ProgramName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerEmail { get; set; }
    public string EventTypeLabel { get; set; } = string.Empty;
    public string EventBadgeClass { get; set; } = "bg-secondary";
    public string SourceLabel { get; set; } = string.Empty;
    public string? DetailLabel { get; set; }
}
