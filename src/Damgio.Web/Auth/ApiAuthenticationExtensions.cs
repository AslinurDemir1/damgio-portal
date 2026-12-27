using System.Security.Claims;
using System.Security.Cryptography;
using Damgio.Infrastructure.Identity;
using Damgio.Web.Models.Api.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Damgio.Web.Auth;

/// <summary>The token is genuine but was revoked: account deleted or locked, or roles changed (W9).</summary>
public sealed class TokenRevokedException() : Exception("The access token has been revoked.");

/// <summary>
/// Wires D05: Identity cookie for MVC, JWT bearer for <c>/api/v1</c>, and a policy scheme that picks one per request.
/// </summary>
public static class ApiAuthenticationExtensions
{
    /// <summary>
    /// Registers <see cref="JwtOptions"/>, <see cref="IJwtTokenService"/>, the JWT bearer handler and the
    /// <see cref="ApiAuthDefaults.Scheme"/> policy scheme. Call after <c>AddInfrastructure</c> (Identity).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Source of the <c>Jwt</c> section.</param>
    /// <param name="environment">Decides whether a missing signing key is an error.</param>
    /// <param name="usesEphemeralKey">
    /// True when no <c>Jwt:SigningKey</c> was configured in Development and a random per-process key is used
    /// (tokens stop working after a restart). Outside Development a missing key is a startup error (D10).
    /// </param>
    public static AuthenticationBuilder AddDamgioApiAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment,
        out bool usesEphemeralKey)
    {
        var section = configuration.GetSection(JwtOptions.SectionName);
        string? ephemeralKey = null;

        if (string.IsNullOrWhiteSpace(section[nameof(JwtOptions.SigningKey)]))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "Jwt:SigningKey is not set. Use 'dotnet user-secrets set \"Jwt:SigningKey\" \"...\"' " +
                    "or the Jwt__SigningKey environment variable (see README, D10).");
            }

            // Generated once here (not inside an options callback) so the issuer and the validator share it.
            ephemeralKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        }

        usesEphemeralKey = ephemeralKey is not null;

        services.AddOptions<JwtOptions>()
            .Bind(section)
            .PostConfigure(options =>
            {
                if (ephemeralKey is not null)
                {
                    options.SigningKey = ephemeralKey;
                }
            })
            .ValidateDataAnnotations()
            .Validate(
                options => options.SigningKey.Length >= JwtOptions.MinSigningKeyLength,
                $"Jwt:SigningKey must be at least {JwtOptions.MinSigningKeyLength} characters.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                // Keep the short claim names ("sub", "role") exactly as issued.
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = JwtTokenService.CreateValidationParameters(jwt.Value);
            });

        return services
            .AddAuthentication()
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, bearer =>
            {
                bearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        // UserManager.GetUserId reads ClaimTypes.NameIdentifier; mirror "sub" into it.
                        if (context.Principal?.Identity is ClaimsIdentity identity &&
                            !identity.HasClaim(c => c.Type == ClaimTypes.NameIdentifier))
                        {
                            var subject = identity.FindFirst(JwtClaimNames.Subject)?.Value;
                            if (!string.IsNullOrEmpty(subject))
                            {
                                identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, subject));
                            }
                        }

                        // W9: a signed, unexpired token is not enough. If the account was deleted or locked, or its
                        // roles changed, the security stamp no longer matches and the token is rejected at once.
                        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
                        var userId = context.Principal?.FindFirst(JwtClaimNames.Subject)?.Value;
                        var user = string.IsNullOrEmpty(userId) ? null : await users.FindByIdAsync(userId);
                        var tokenStamp = context.Principal?.FindFirst(JwtClaimNames.StampHash)?.Value;

                        if (user is null || !JwtTokenService.IsStampCurrent(tokenStamp, user.SecurityStamp))
                        {
                            context.Fail(new TokenRevokedException());
                        }
                    },
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        var message = context.AuthenticateFailure switch
                        {
                            SecurityTokenExpiredException => "Oturum süresi doldu. Lütfen yeniden giriş yapın.",
                            TokenRevokedException => "Oturumunuz artık geçerli değil. Lütfen yeniden giriş yapın.",
                            _ => "Bu işlem için geçerli bir erişim anahtarı (Bearer token) gereklidir.",
                        };
                        context.Response.Headers.WWWAuthenticate = "Bearer";
                        await WriteApiErrorAsync(context.Response, StatusCodes.Status401Unauthorized, "UNAUTHENTICATED", message);
                    },
                    OnForbidden = context => WriteApiErrorAsync(
                        context.Response,
                        StatusCodes.Status403Forbidden,
                        "PERMISSION_DENIED",
                        "Bu işlem için yetkiniz bulunmuyor."),
                };
            })
            .AddPolicyScheme(ApiAuthDefaults.Scheme, "Damgio API (JWT veya çerez)", options =>
            {
                options.ForwardDefaultSelector = context =>
                {
                    var header = context.Request.Headers.Authorization.ToString();
                    return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                        ? JwtBearerDefaults.AuthenticationScheme
                        : IdentityConstants.ApplicationScheme;
                };
            });
    }

    /// <summary>
    /// Makes the Identity cookie answer <c>/api/...</c> requests with 401/403 JSON instead of a 302 to the login page.
    /// MVC pages keep the normal redirects.
    /// </summary>
    public static void UseApiStatusCodesForApiPaths(this CookieAuthenticationOptions options)
    {
        var redirectToLogin = options.Events.OnRedirectToLogin;
        var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;

        options.Events.OnRedirectToLogin = context => IsApiRequest(context.Request)
            ? WriteApiErrorAsync(context.Response, StatusCodes.Status401Unauthorized, "UNAUTHENTICATED",
                "Bu işlem için giriş yapmanız gerekiyor.")
            : redirectToLogin(context);

        options.Events.OnRedirectToAccessDenied = context => IsApiRequest(context.Request)
            ? WriteApiErrorAsync(context.Response, StatusCodes.Status403Forbidden, "PERMISSION_DENIED",
                "Bu işlem için yetkiniz bulunmuyor.")
            : redirectToAccessDenied(context);
    }

    public static bool IsApiRequest(HttpRequest request) =>
        request.Path.StartsWithSegments(ApiAuthDefaults.PathPrefix, StringComparison.OrdinalIgnoreCase);

    private static Task WriteApiErrorAsync(HttpResponse response, int statusCode, string code, string message)
    {
        response.StatusCode = statusCode;
        return response.WriteAsJsonAsync(new ApiErrorResponse(code, message));
    }
}
