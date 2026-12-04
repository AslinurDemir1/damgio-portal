using Damgio.Web.Models.Desk;

namespace Damgio.Web.Models.Api.Desk;

/// <summary>
/// Kasiyerin işlem yapabileceği işletme.
/// </summary>
public class DeskShopDto
{
    /// <summary>İşletme ID'si.</summary>
    public int Id { get; set; }

    /// <summary>İşletme adı.</summary>
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// Kasiyer ekranında gösterilen müşteri kartı.
/// </summary>
public class DeskCardDto
{
    public int CardId { get; set; }
    public int ShopId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public string RewardName { get; set; } = string.Empty;
    public int CurrentStamps { get; set; }
    public int RequiredStamps { get; set; }
    public int LifetimeStamps { get; set; }

    /// <summary>Kazanılmış ama henüz kullanılmamış ödül sayısı.</summary>
    public int AvailableRewards { get; set; }

    public DateTime? LastStampAt { get; set; }

    /// <summary>Yeni damga için kalan soğuma süresi (saniye, 0 = hemen basılabilir).</summary>
    public int RemainingCooldownSeconds { get; set; }

    public static DeskCardDto From(DeskCardViewModel card) => new()
    {
        CardId = card.CardId,
        ShopId = card.ShopId,
        ShopName = card.ShopName,
        CustomerName = card.CustomerName,
        Email = card.Email,
        PhoneNumber = card.PhoneNumber,
        ProgramName = card.ProgramName,
        RewardName = card.RewardName,
        CurrentStamps = card.CurrentStamps,
        RequiredStamps = card.RequiredStamps,
        LifetimeStamps = card.LifetimeStamps,
        AvailableRewards = card.AvailableRewards,
        LastStampAt = card.LastStampAt,
        RemainingCooldownSeconds = card.RemainingCooldownSeconds,
    };
}

/// <summary>
/// Kasiyer damga / ödül işleminin sonucu.
/// </summary>
public class DeskActionResponse
{
    /// <summary>Kullanıcıya gösterilecek Türkçe mesaj.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Bu damga ile ödül kazanıldı mı (D08).</summary>
    public bool RewardEarned { get; set; }

    /// <summary>İşlem sonrası kartın güncel durumu.</summary>
    public DeskCardDto? Card { get; set; }
}
