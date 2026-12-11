using Damgio.Core.Entities;

namespace Damgio.Web.Models.Admin;

/// <summary>
/// İşletme detay sayfası için birleşik model (İşletme, Programlar, Personel listesi ve Yeni Personel ekleme formu).
/// </summary>
public class ShopDetailsViewModel
{
    public required Shop Shop { get; set; }
    public List<ShopMemberViewModel> Members { get; set; } = new();
    public ShopMemberInputModel NewMember { get; set; } = new();
    public List<DeviceListItemViewModel> Devices { get; set; } = new();
}

/// <summary>/Shops/QrCard/{id}: yazdırılabilir masa QR kartı.</summary>
public class ShopQrViewModel
{
    public int ShopId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string CardUrl { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? ProgramName { get; set; }
    public string? RewardName { get; set; }
    public int? RequiredStamps { get; set; }
}
