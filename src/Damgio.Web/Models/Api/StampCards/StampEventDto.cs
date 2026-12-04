namespace Damgio.Web.Models.Api.StampCards;

/// <summary>
/// Damga olayı (işlem geçmişi) DTO.
/// </summary>
public class StampEventDto
{
    /// <summary>Olay tekil kimliği.</summary>
    public long Id { get; set; }

    /// <summary>Damga kartı ID'si.</summary>
    public int StampCardId { get; set; }

    /// <summary>Olay türü (Stamp, RewardEarned, RewardUsed).</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>Olay kaynağı (Tap, Manual).</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>İşlemi yapan personel/kullanıcı ID'si (müşteri tap işleminde null).</summary>
    public string? ActorUserId { get; set; }

    /// <summary>İşlemi yapan personelin adı veya e-postası.</summary>
    public string? ActorUserName { get; set; }

    /// <summary>NFC cihaz ID'si (varsa).</summary>
    public int? DeviceId { get; set; }

    /// <summary>NFC cihaz adı (varsa).</summary>
    public string? DeviceName { get; set; }

    /// <summary>Olay türünün Türkçe gösterim metni (ör. "Ödül Kazanıldı").</summary>
    public string TypeLabel { get; set; } = string.Empty;

    /// <summary>Olay kaynağının Türkçe gösterim metni (ör. "Kasa Manuel").</summary>
    public string SourceLabel { get; set; } = string.Empty;

    /// <summary>Olayın gerçekleştiği tarih ve saat (UTC).</summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Sayfalı damga olayı (işlem geçmişi) listesi.
/// </summary>
public class StampEventPageDto
{
    /// <summary>Damga kartı ID'si.</summary>
    public int StampCardId { get; set; }

    /// <summary>Sayfa numarası (1'den başlar).</summary>
    public int Page { get; set; }

    /// <summary>Sayfa başına kayıt sayısı.</summary>
    public int PageSize { get; set; }

    /// <summary>Filtreye uyan toplam olay sayısı.</summary>
    public int TotalCount { get; set; }

    /// <summary>Toplam sayfa sayısı.</summary>
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;

    /// <summary>Bu sayfadaki olaylar (en yeni önce).</summary>
    public IReadOnlyList<StampEventDto> Items { get; set; } = [];
}
