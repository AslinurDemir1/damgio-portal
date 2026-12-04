using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Damgio.Web.Auth;

/// <summary>Short JWT claim names written into Damgio access tokens (readable by the iOS client).</summary>
public static class JwtClaimNames
{
    public const string Subject = "sub";
    public const string TokenId = "jti";
    public const string Email = "email";
    public const string Name = "name";
    public const string Role = "role";
}

/// <summary>An issued access token.</summary>
public sealed record IssuedToken(string AccessToken, DateTime ExpiresAtUtc, int ExpiresInSeconds);

/// <summary>Creates signed JWT access tokens for the Web API (D05).</summary>
public interface IJwtTokenService
{
    IssuedToken CreateToken(string userId, string? email, string? fullName, IEnumerable<string> roles);
}

/// <summary>
/// HS256 JWT issuer. Claims: <c>sub</c> (user id), <c>email</c>, <c>name</c>, one <c>role</c> per role, <c>jti</c>.
/// </summary>
public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public IssuedToken CreateToken(string userId, string? email, string? fullName, IEnumerable<string> roles)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(roles);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(_options.ExpiresMinutes);

        var claims = new List<Claim>
        {
            new(JwtClaimNames.Subject, userId),
            new(JwtClaimNames.TokenId, Guid.NewGuid().ToString("N")),
        };

        if (!string.IsNullOrWhiteSpace(email))
        {
            claims.Add(new Claim(JwtClaimNames.Email, email));
        }

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            claims.Add(new Claim(JwtClaimNames.Name, fullName));
        }

        foreach (var role in roles.Distinct(StringComparer.Ordinal))
        {
            claims.Add(new Claim(JwtClaimNames.Role, role));
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(CreateSigningKey(_options.SigningKey), SecurityAlgorithms.HmacSha256),
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        var expiresIn = (int)Math.Round((expires - now).TotalSeconds);

        return new IssuedToken(token, expires, expiresIn);
    }

    /// <summary>Symmetric key shared by the issuer and the JWT bearer validator.</summary>
    public static SymmetricSecurityKey CreateSigningKey(string signingKey)
    {
        if (string.IsNullOrWhiteSpace(signingKey) || signingKey.Length < JwtOptions.MinSigningKeyLength)
        {
            throw new InvalidOperationException(
                $"Jwt:SigningKey must be at least {JwtOptions.MinSigningKeyLength} characters. " +
                "Set it with: dotnet user-secrets set \"Jwt:SigningKey\" \"<random-64-chars>\" (see README).");
        }

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
    }

    /// <summary>Validation parameters matching <see cref="CreateToken"/>; used by JwtBearer and by tests.</summary>
    public static TokenValidationParameters CreateValidationParameters(JwtOptions options) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = options.Issuer,
        ValidateAudience = true,
        ValidAudience = options.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = CreateSigningKey(options.SigningKey),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = JwtClaimNames.Name,
        RoleClaimType = JwtClaimNames.Role,
    };
}
