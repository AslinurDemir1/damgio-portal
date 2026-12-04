using System.ComponentModel.DataAnnotations;

namespace Damgio.Web.Models.Admin;

/// <summary>
/// Admin panelindeki NFC cihaz listesi görünüm modeli.
/// </summary>
public class DeviceListViewModel
{
    public int? FilterShopId { get; set; }
    public string? FilterShopName { get; set; }
    public List<DeviceListItemViewModel> Devices { get; set; } = new();

    // Tek seferlik gösterilen yeni/yenilenmiş cihaz anahtarı (Karar D09: DB'de düz metin tutulmaz)
    public string? RevealedDeviceName { get; set; }
    public string? RevealedKey { get; set; }
    public string? RevealedTapUrl { get; set; }
    public bool RevealedIsRotation { get; set; }
}

public class DeviceListItemViewModel
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public string ShopSlug { get; set; } = string.Empty;
    public int ProgramId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string KeyHashPrefix { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? RotatedAt { get; set; }
    public int TapCount { get; set; }
}

public class DeviceCreateInputModel
{
    [Required(ErrorMessage = "İşletme seçimi zorunludur.")]
    [Display(Name = "İşletme")]
    public int ShopId { get; set; }

    [Required(ErrorMessage = "Sadakat programı seçimi zorunludur.")]
    [Display(Name = "Sadakat Programı")]
    public int ProgramId { get; set; }

    [Required(ErrorMessage = "Cihaz adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Cihaz adı en fazla 50 karakter olabilir.")]
    [Display(Name = "Cihaz Adı (Örn: Kasa 1 NFC Tokmak)")]
    public string Name { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = 8, ErrorMessage = "Özel anahtar 8 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Özel Anahtar (Opsiyonel)")]
    public string? CustomKey { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;
}

public class DeviceProgramOption
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public string Name { get; set; } = string.Empty;
}
