using Damgio.Core.Enums;

namespace Damgio.Web.Services;

/// <summary>Turkish display texts for stamp history rows (web pages and API).</summary>
public static class StampEventLabels
{
    public static string TypeLabel(StampEventType type) => type switch
    {
        StampEventType.Stamp => "Damga",
        StampEventType.RewardEarned => "Ödül Kazanıldı",
        StampEventType.RewardUsed => "Ödül Kullanıldı",
        _ => type.ToString(),
    };

    public static string SourceLabel(StampSource source) => source switch
    {
        StampSource.Tap => "NFC / QR Dokunma",
        StampSource.Manual => "Kasa Manuel",
        _ => source.ToString(),
    };

    /// <summary>Bootstrap badge class for the event type.</summary>
    public static string TypeBadgeClass(StampEventType type) => type switch
    {
        StampEventType.Stamp => "bg-primary",
        StampEventType.RewardEarned => "bg-success",
        StampEventType.RewardUsed => "bg-warning text-dark",
        _ => "bg-secondary",
    };

    /// <summary>Parses an event-type filter value ("Stamp", "RewardEarned", "RewardUsed"); null/empty/unknown = no filter.</summary>
    public static StampEventType? ParseType(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        Enum.TryParse<StampEventType>(value.Trim(), ignoreCase: true, out var parsed) &&
        Enum.IsDefined(parsed)
            ? parsed
            : null;
}
