using System.Globalization;
using System.Text;
using Damgio.Web.Models.Admin;

namespace Damgio.Web.Services;

/// <summary>
/// Hafta 7 — Özet rapor hesaplamaları: dönem karşılaştırması, ilerleme dağılımı, gün dağılımı ve CSV.
/// </summary>
public static class AdminSummaryCalculator
{
    public static readonly string[] ProgressBucketLabels = ["%0–24", "%25–49", "%50–74", "%75–99"];
    public static readonly string[] WeekdayLabels = ["Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz"];

    /// <summary>Yalnızca 7, 30 veya 90 gün kabul edilir; diğer değerler 30'a döner.</summary>
    public static int NormalizeDays(int days) => days is 7 or 30 or 90 ? days : 30;

    /// <summary>
    /// Seçili dönem ve bir önceki eşit uzunluktaki dönemin başlangıçlarını (UTC gün başı) döner.
    /// Seçili dönem: [CurrentStart, şimdi], önceki dönem: [PreviousStart, CurrentStart).
    /// </summary>
    public static (DateTime CurrentStart, DateTime PreviousStart) GetPeriodWindows(DateTime nowUtc, int days)
    {
        var normalized = NormalizeDays(days);
        var currentStart = nowUtc.Date.AddDays(-normalized + 1);
        var previousStart = currentStart.AddDays(-normalized);
        return (DateTime.SpecifyKind(currentStart, DateTimeKind.Utc), DateTime.SpecifyKind(previousStart, DateTimeKind.Utc));
    }

    /// <summary>
    /// Önceki döneme göre yüzde değişim (1 ondalık). Önceki dönem 0 ve şimdiki &gt; 0 ise <c>null</c> ("yeni").
    /// </summary>
    public static double? ChangePercent(int current, int previous)
    {
        if (previous <= 0)
        {
            return current <= 0 ? 0.0 : null;
        }

        return Math.Round((current - previous) * 100.0 / previous, 1);
    }

    /// <summary>Kartın döngü içindeki ilerlemesini 4 dilimden birine yerleştirir (0: %0–24 … 3: %75–99).</summary>
    public static int ProgressBucketIndex(int currentStamps, int requiredStamps)
    {
        if (requiredStamps <= 0 || currentStamps <= 0)
        {
            return 0;
        }

        var ratio = Math.Min(currentStamps, requiredStamps - 1) / (double)requiredStamps;
        return Math.Clamp((int)(ratio * 4), 0, 3);
    }

    /// <summary>Ödüle tek damga kalan kart mı?</summary>
    public static bool IsNearReward(int currentStamps, int requiredStamps) =>
        requiredStamps > 1 && requiredStamps - currentStamps == 1;

    /// <summary>Pazartesi = 0 … Pazar = 6.</summary>
    public static int WeekdayIndex(DateTime date) => ((int)date.DayOfWeek + 6) % 7;

    /// <summary>Kart başına ortalama damga (1 ondalık).</summary>
    public static double Average(int total, int count) =>
        count <= 0 ? 0.0 : Math.Round(total / (double)count, 1);

    /// <summary>Program özet satırlarını UTF-8 BOM'lu CSV'ye dönüştürür.</summary>
    public static byte[] BuildProgramSummaryCsv(IEnumerable<ProgramSummaryRowViewModel> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Program,Isletme,Durum,GerekenDamga,Odul,KartSayisi,DonemdeAktifKart,DonemDamga,DonemKazanilanOdul,DonemKullanilanOdul,KartBasinaOrtalamaDamga,OduleBirDamgaKalan");

        foreach (var row in rows)
        {
            sb.Append(AdminMetricsCalculator.EscapeCsvField(row.ProgramName)).Append(',');
            sb.Append(AdminMetricsCalculator.EscapeCsvField(row.ShopName)).Append(',');
            sb.Append(row.IsActive ? "Aktif" : "Pasif").Append(',');
            sb.Append(row.RequiredStamps).Append(',');
            sb.Append(AdminMetricsCalculator.EscapeCsvField(row.RewardName)).Append(',');
            sb.Append(row.CardCount).Append(',');
            sb.Append(row.ActiveCardsInPeriod).Append(',');
            sb.Append(row.StampsInPeriod).Append(',');
            sb.Append(row.RewardsEarnedInPeriod).Append(',');
            sb.Append(row.RewardsUsedInPeriod).Append(',');
            sb.Append(row.AverageLifetimeStamps.ToString("0.0", CultureInfo.InvariantCulture)).Append(',');
            sb.AppendLine(row.NearRewardCards.ToString(CultureInfo.InvariantCulture));
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
        return result;
    }
}
