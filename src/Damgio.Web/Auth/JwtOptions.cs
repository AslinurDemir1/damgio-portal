using System.ComponentModel.DataAnnotations;

namespace Damgio.Web.Auth;

/// <summary>
/// JWT settings bound from the <c>Jwt</c> configuration section.
/// <see cref="SigningKey"/> is a secret: set it with <c>dotnet user-secrets</c> or the <c>Jwt__SigningKey</c>
/// environment variable, never in <c>appsettings.json</c> (D10).
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Minimum signing-key length in characters (HS256 needs at least 256 bits).</summary>
    public const int MinSigningKeyLength = 32;

    [Required]
    public string Issuer { get; set; } = "damgio-portal";

    [Required]
    public string Audience { get; set; } = "damgio-clients";

    /// <summary>HMAC-SHA256 signing key (≥ 32 characters). Secret — not committed.</summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Access-token lifetime in minutes.</summary>
    [Range(5, 60 * 24 * 7)]
    public int ExpiresMinutes { get; set; } = 120;
}
