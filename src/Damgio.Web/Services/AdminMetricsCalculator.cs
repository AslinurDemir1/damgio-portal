using System.Globalization;
using System.Text;
using Damgio.Web.Models.Admin;

namespace Damgio.Web.Services;

/// <summary>
/// Admin metrik ve raporlama hesaplamaları için yardımcı sınıf.
/// </summary>
public static class AdminMetricsCalculator
{
    /// <summary>
    /// Belirli bir alt kümenin toplam içindeki yüzdesini 1 ondalık basamakla hesaplar.
    /// </summary>
    public static double CalculatePercentage(int part, int total)
    {
        if (total <= 0 || part <= 0)
        {
            return 0.0;
        }

        return Math.Round(part * 100.0 / total, 1);
    }

    /// <summary>
    /// CSV hücresi için güvenli kaçış (virgül, tırnak ve satır sonu koruması) uygular.
    /// </summary>
    public static string EscapeCsvField(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var sanitized = value;
        // Spreadsheet formül enjeksiyonu koruması (=, +, -, @)
        if (sanitized.StartsWith('=') || sanitized.StartsWith('+') || sanitized.StartsWith('-') || sanitized.StartsWith('@'))
        {
            sanitized = "'" + sanitized;
        }

        if (sanitized.Contains('"') || sanitized.Contains(',') || sanitized.Contains('\n') || sanitized.Contains('\r'))
        {
            return $"\"{sanitized.Replace("\"", "\"\"")}\"";
        }

        return sanitized;
    }

    /// <summary>
    /// İşletme bazlı metrik satırlarını UTF-8 BOM uyumlu CSV metnine dönüştürür.
    /// </summary>
    public static byte[] BuildShopMetricsCsv(IEnumerable<ShopMetricsRowViewModel> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Isletme,Slug,Durum,ProgramSayisi,CihazSayisi,KartSayisi,ToplamDamga,NfcDamga,ManuelDamga,KazanilanOdul,KullanilanOdul,BekleyenOdul,OdulKullanimOrani(%)");

        foreach (var row in rows)
        {
            sb.Append(EscapeCsvField(row.ShopName)).Append(',');
            sb.Append(EscapeCsvField(row.ShopSlug)).Append(',');
            sb.Append(row.IsActive ? "Aktif" : "Pasif").Append(',');
            sb.Append(row.ProgramCount).Append(',');
            sb.Append(row.DeviceCount).Append(',');
            sb.Append(row.CardCount).Append(',');
            sb.Append(row.TotalStamps).Append(',');
            sb.Append(row.TapStamps).Append(',');
            sb.Append(row.ManualStamps).Append(',');
            sb.Append(row.RewardsEarned).Append(',');
            sb.Append(row.RewardsUsed).Append(',');
            sb.Append(row.PendingRewards).Append(',');
            sb.AppendLine(row.RedemptionRatePercent.ToString("0.0", CultureInfo.InvariantCulture));
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
        return result;
    }
}
