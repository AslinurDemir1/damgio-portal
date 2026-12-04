using Microsoft.AspNetCore.Authorization;

namespace Damgio.Web.Auth;

/// <summary>Authentication scheme names used by the Web API (D05).</summary>
public static class ApiAuthDefaults
{
    /// <summary>
    /// Policy scheme for <c>/api/v1</c>: requests with an <c>Authorization: Bearer …</c> header are
    /// authenticated with JWT (iOS, Swagger); everything else falls back to the Identity cookie (mobile web).
    /// </summary>
    public const string Scheme = "DamgioApi";

    /// <summary>Path prefix of every Web API endpoint.</summary>
    public const string PathPrefix = "/api";
}

/// <summary>
/// <c>[Authorize]</c> for API controllers: accepts a JWT bearer token or the web cookie and
/// answers 401/403 with an <c>ApiErrorResponse</c> body instead of redirecting to the login page.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class ApiAuthorizeAttribute : AuthorizeAttribute
{
    public ApiAuthorizeAttribute()
    {
        AuthenticationSchemes = ApiAuthDefaults.Scheme;
    }
}
