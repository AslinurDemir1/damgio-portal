using System.ComponentModel.DataAnnotations;
using Damgio.Core.Enums;

namespace Damgio.Web.Models.Admin;

/// <summary>
/// İşletmeye personel (Owner / Cashier) atama girdi modeli.
/// </summary>
public class ShopMemberInputModel
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Geçersiz işletme.")]
    public int ShopId { get; set; }

    [Required(ErrorMessage = "Personel e-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256, ErrorMessage = "E-posta en fazla 256 karakter olabilir.")]
    public string UserEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Rol seçimi zorunludur.")]
    [EnumDataType(typeof(ShopRole), ErrorMessage = "Geçersiz personel rolü.")]
    public ShopRole Role { get; set; } = ShopRole.Cashier;
}
