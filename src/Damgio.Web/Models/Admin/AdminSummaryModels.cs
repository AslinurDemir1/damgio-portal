namespace Damgio.Web.Models.Admin;

/// <summary>Hafta 7 — /Admin/Summary özet raporu (dönem karşılaştırmalı).</summary>
public class AdminSummaryViewModel
{
    public int? SelectedShopId { get; set; }
    public int Days { get; set; } = 30;
    public DateTime CurrentStart { get; set; }
    public DateTime PreviousStart { get; set; }
    public List<AdminShopOptionViewModel> Shops { get; set; } = new();

    public SummaryKpiViewModel Stamps { get; set; } = new();
    public SummaryKpiViewModel RewardsEarned { get; set; } = new();
    public SummaryKpiViewModel RewardsUsed { get; set; } = new();
    public SummaryKpiViewModel ActiveCustomers { get; set; } = new();
    public SummaryKpiViewModel NewCards { get; set; } = new();

    public List<ProgramSummaryRowViewModel> Programs { get; set; } = new();
    public List<TopCustomerViewModel> TopCustomers { get; set; } = new();

    /// <summary>Pzt…Paz damga sayıları (seçili dönem).</summary>
    public int[] WeekdayStamps { get; set; } = new int[7];

    /// <summary>Tüm kartların döngü ilerleme dağılımı (%0–24, %25–49, %50–74, %75–99).</summary>
    public int[] ProgressBuckets { get; set; } = new int[4];
}

public class SummaryKpiViewModel
{
    public string Label { get; set; } = string.Empty;
    public int Current { get; set; }
    public int Previous { get; set; }

    /// <summary>Yüzde değişim; <c>null</c> = önceki dönem 0 ("yeni").</summary>
    public double? ChangePercent { get; set; }
}

public class ProgramSummaryRowViewModel
{
    public int ProgramId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public string ShopName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int RequiredStamps { get; set; }
    public string RewardName { get; set; } = string.Empty;
    public int CardCount { get; set; }
    public int ActiveCardsInPeriod { get; set; }
    public int StampsInPeriod { get; set; }
    public int RewardsEarnedInPeriod { get; set; }
    public int RewardsUsedInPeriod { get; set; }
    public double AverageLifetimeStamps { get; set; }
    public int NearRewardCards { get; set; }
}

public class TopCustomerViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public int Stamps { get; set; }
    public int RewardsEarned { get; set; }
    public int CardCount { get; set; }
}
