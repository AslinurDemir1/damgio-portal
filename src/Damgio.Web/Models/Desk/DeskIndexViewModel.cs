
namespace Damgio.Web.Models.Desk;

public class DeskIndexViewModel
{
    // Seçilen işletme
    public int? SelectedShopId { get; set; }

    // Arama kutusuna yazılan telefon, e-posta veya kart numarası
    public string? SearchQuery { get; set; }

    // Arama metni geçersizse (çok kısa / çok uzun) kullanıcıya gösterilecek uyarı
    public string? SearchWarning { get; set; }

    // Kullanıcının erişebileceği işletmeler
    public List<DeskShopViewModel> Shops { get; set; } = new();

    // Arama sonucunda bulunan müşteri kartları
    public List<DeskCardViewModel> Cards { get; set; } = new();
}

public class DeskShopViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class DeskCardViewModel
{
    public int CardId { get; set; }
    public int ShopId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }

    public string ShopName { get; set; } = string.Empty;
    public string ProgramName { get; set; } = string.Empty;
    public string RewardName { get; set; } = string.Empty;

    public int CurrentStamps { get; set; }
    public int RequiredStamps { get; set; }
    public int LifetimeStamps { get; set; }

    public int AvailableRewards { get; set; }

    public DateTime? LastStampAt { get; set; }

    // Programın damga soğuma süresi (D07) ve kalan bekleme
    public int CooldownSeconds { get; set; }
    public int RemainingCooldownSeconds { get; set; }
    public bool CanStampNow => RemainingCooldownSeconds <= 0;
}

/// <summary>/Desk/History/{cardId} ekranı: kartın tüm damga ve ödül geçmişi.</summary>
public class DeskHistoryViewModel
{
    public required DeskCardViewModel Card { get; set; }
    public string? Query { get; set; }
    public string? TypeFilter { get; set; }
    public required Damgio.Web.Models.Api.StampCards.StampEventPageDto Events { get; set; }
}
