using Damgio.Web.Models.Api.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Damgio.Web.Services;

/// <summary>Turkish title + explanation for an HTML error page.</summary>
public sealed record ErrorPageText(string Title, string Message);

/// <summary>
/// W8: single place for user-facing error texts.
/// MVC pages use <see cref="ForPage"/>, the Web API uses <see cref="ForApiStatus"/> and <see cref="ForApiException"/>
/// so every error — including unhandled exceptions and unknown routes — has a Turkish message and the
/// standard <see cref="ApiErrorResponse"/> shape.
/// </summary>
public static class ErrorMessages
{
    /// <summary>Text for the HTML error page of a status code (unknown codes fall back to a generic text).</summary>
    public static ErrorPageText ForPage(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => new("Geçersiz istek",
            "İstek işlenemedi. Form uzun süre açık kaldıysa sayfayı yenileyip tekrar deneyin."),
        StatusCodes.Status401Unauthorized => new("Giriş gerekli",
            "Bu sayfayı görmek için giriş yapmanız gerekiyor."),
        StatusCodes.Status403Forbidden => new("Yetkisiz erişim",
            "Bu sayfaya erişim yetkiniz bulunmuyor."),
        StatusCodes.Status404NotFound => new("Sayfa bulunamadı",
            "Aradığınız sayfa taşınmış, silinmiş ya da hiç var olmamış olabilir. Adresi kontrol edin."),
        StatusCodes.Status405MethodNotAllowed => new("İşlem desteklenmiyor",
            "Bu adres bu şekilde kullanılamaz. Lütfen sayfadaki bağlantıları kullanın."),
        StatusCodes.Status429TooManyRequests => new("Çok fazla istek",
            "Kısa sürede çok fazla istek gönderildi. Lütfen biraz bekleyip tekrar deneyin."),
        >= 500 => new("Beklenmeyen bir hata oluştu",
            "Sunucu isteğinizi işlerken bir sorunla karşılaştı. Lütfen biraz sonra tekrar deneyin; sorun sürerse aşağıdaki hata kodunu bize iletin."),
        _ => new("Bir sorun oluştu", "İsteğiniz tamamlanamadı. Lütfen tekrar deneyin."),
    };

    /// <summary>
    /// Error body for an API response that has a status code but no body
    /// (unknown <c>/api</c> route, wrong HTTP method, unsupported content type …).
    /// </summary>
    public static ApiErrorResponse ForApiStatus(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => new("VALIDATION", "İstek verileri doğrulamadan geçemedi."),
        StatusCodes.Status401Unauthorized => new("UNAUTHENTICATED", "Bu işlem için giriş yapmanız gerekiyor."),
        StatusCodes.Status403Forbidden => new("PERMISSION_DENIED", "Bu işlem için yetkiniz bulunmuyor."),
        StatusCodes.Status404NotFound => new("NOT_FOUND", "İstenen API adresi bulunamadı. Adresi ve sürümü (/api/v1) kontrol edin."),
        StatusCodes.Status405MethodNotAllowed => new("METHOD_NOT_ALLOWED", "Bu adres bu HTTP yöntemini desteklemiyor."),
        StatusCodes.Status415UnsupportedMediaType => new("VALIDATION", "İstek gövdesi 'application/json' olarak gönderilmelidir."),
        StatusCodes.Status429TooManyRequests => new("RATE_LIMITED", "Çok fazla istek gönderildi. Lütfen biraz bekleyin."),
        >= 500 => new("INTERNAL", "Sunucuda beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin."),
        _ => new("ERROR", "İstek tamamlanamadı."),
    };

    /// <summary>
    /// Maps an unhandled exception thrown inside an <c>/api</c> request to a status code and a safe Turkish
    /// error body. Exception details are never sent to the client; <paramref name="traceId"/> lets support find the log entry.
    /// </summary>
    public static (int StatusCode, ApiErrorResponse Body) ForApiException(Exception exception, string? traceId)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var suffix = string.IsNullOrWhiteSpace(traceId) ? string.Empty : $" (Hata kodu: {traceId})";

        return exception switch
        {
            BadHttpRequestException bad => (bad.StatusCode,
                new ApiErrorResponse("VALIDATION", "İstek okunamadı. Gönderilen veriyi kontrol edin." + suffix)),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
                new ApiErrorResponse("CONFLICT", "Kayıt bu sırada başka biri tarafından değiştirildi. Lütfen yenileyip tekrar deneyin." + suffix)),
            _ => (StatusCodes.Status500InternalServerError,
                new ApiErrorResponse("INTERNAL", "Sunucuda beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin." + suffix)),
        };
    }
}
