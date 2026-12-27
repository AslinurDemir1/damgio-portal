using Damgio.Infrastructure.Identity;
using Damgio.Web.Auth;
using Damgio.Web.Models.Api.Auth;
using Damgio.Web.Models.Api.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Damgio.Web.Controllers.Api;

/// <summary>
/// Web API kimlik doğrulama (Karar D05).
/// iOS istemcisi ve Swagger, e-posta + şifre ile JWT erişim anahtarı alır.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IJwtTokenService _tokenService;

    public AuthController(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        IJwtTokenService tokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
    }

    /// <summary>
    /// E-posta ve şifre ile JWT erişim anahtarı üretir.
    /// Dönen <c>accessToken</c>, sonraki isteklerde <c>Authorization: Bearer ...</c> başlığıyla gönderilir.
    /// </summary>
    /// <param name="request">E-posta ve şifre</param>
    /// <returns>Erişim anahtarı, süresi ve kullanıcı rolleri</returns>
    /// <response code="200">Giriş başarılı, token üretildi</response>
    /// <response code="400">Doğrulama hatası</response>
    /// <response code="401">E-posta veya şifre hatalı</response>
    /// <response code="429">Çok fazla hatalı deneme; hesap geçici olarak kilitlendi</response>
    [HttpPost("token")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<TokenResponse>> CreateToken([FromBody] TokenRequest request)
    {
        var invalidCredentials = new ApiErrorResponse("UNAUTHENTICATED", "E-posta veya şifre hatalı.");

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return Unauthorized(invalidCredentials);
        }

        // Lockout is counted here too, so the API cannot be used to brute-force passwords.
        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new ApiErrorResponse("RATE_LIMITED", "Çok fazla hatalı deneme yapıldı. Lütfen birkaç dakika sonra tekrar deneyin."));
        }

        if (!result.Succeeded)
        {
            return Unauthorized(invalidCredentials);
        }

        var roles = (await _userManager.GetRolesAsync(user)).OrderBy(r => r, StringComparer.Ordinal).ToList();
        var issued = _tokenService.CreateToken(user.Id, user.Email, user.FullName, roles, user.SecurityStamp);

        return Ok(new TokenResponse
        {
            AccessToken = issued.AccessToken,
            TokenType = "Bearer",
            ExpiresIn = issued.ExpiresInSeconds,
            ExpiresAt = issued.ExpiresAtUtc,
            User = ToDto(user, roles),
        });
    }

    /// <summary>
    /// Oturumdaki (token sahibi) kullanıcının bilgilerini ve rollerini döner.
    /// iOS uygulaması açılışta token'ın hâlâ geçerli olduğunu ve hangi ekranı göstereceğini buradan öğrenir.
    /// </summary>
    /// <response code="200">Kullanıcı bilgileri</response>
    /// <response code="401">Token yok, süresi dolmuş veya kullanıcı silinmiş</response>
    [HttpGet("me")]
    [ApiAuthorize]
    [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrentUserDto>> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized(new ApiErrorResponse("UNAUTHENTICATED", "Kullanıcı bulunamadı. Lütfen yeniden giriş yapın."));
        }

        var roles = (await _userManager.GetRolesAsync(user)).OrderBy(r => r, StringComparer.Ordinal).ToList();
        return Ok(ToDto(user, roles));
    }

    private static CurrentUserDto ToDto(AppUser user, IReadOnlyList<string> roles) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        Roles = roles,
    };
}
