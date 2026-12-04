using System.ComponentModel.DataAnnotations;

namespace Damgio.Web.Models.Api.Auth;

/// <summary>
/// Erişim anahtarı (JWT) alma isteği.
/// </summary>
public class TokenRequest
{
    /// <summary>Kayıtlı kullanıcı e-posta adresi.</summary>
    [Required(ErrorMessage = "E-posta alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256, ErrorMessage = "E-posta en fazla 256 karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Kullanıcı şifresi.</summary>
    [Required(ErrorMessage = "Şifre alanı zorunludur.")]
    [StringLength(128, ErrorMessage = "Şifre en fazla 128 karakter olabilir.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Başarılı girişte dönen erişim anahtarı.
/// iOS istemcisi <see cref="AccessToken"/> değerini Keychain'de saklar ve her istekte
/// <c>Authorization: Bearer {accessToken}</c> başlığıyla gönderir.
/// </summary>
public class TokenResponse
{
    /// <summary>İmzalı JWT erişim anahtarı.</summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>Her zaman "Bearer".</summary>
    public string TokenType { get; set; } = "Bearer";

    /// <summary>Anahtarın geçerlilik süresi (saniye).</summary>
    public int ExpiresIn { get; set; }

    /// <summary>Anahtarın son geçerlilik zamanı (UTC).</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Giriş yapan kullanıcı.</summary>
    public CurrentUserDto User { get; set; } = new();
}

/// <summary>
/// Oturumdaki kullanıcının özet bilgisi ve rolleri.
/// </summary>
public class CurrentUserDto
{
    /// <summary>Kullanıcı ID'si (AspNetUsers.Id).</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Ad soyad.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>E-posta.</summary>
    public string? Email { get; set; }

    /// <summary>Telefon.</summary>
    public string? PhoneNumber { get; set; }

    /// <summary>Roller (Admin, Cashier, Customer).</summary>
    public IReadOnlyList<string> Roles { get; set; } = [];
}
