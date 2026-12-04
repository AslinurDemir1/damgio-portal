using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Damgio.Web.Models.Api.Common;

/// <summary>
/// Standart API hata yanıt formatı.
/// </summary>
public class ApiErrorResponse
{
    /// <summary>Damgio API standart hata kodu (ör. NOT_FOUND, VALIDATION, ALREADY_EXISTS).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Kullanıcı dostu Türkçe hata açıklaması.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Detaylı alan hataları listesi (validasyon hataları için).</summary>
    public IDictionary<string, string[]>? Details { get; set; }

    public ApiErrorResponse() { }

    public ApiErrorResponse(string code, string message, IDictionary<string, string[]>? details = null)
    {
        Code = code;
        Message = message;
        Details = details;
    }

    /// <summary>
    /// Builds a <c>VALIDATION</c> error whose <see cref="Details"/> lists every invalid field with its Turkish message.
    /// Used for all <c>[ApiController]</c> endpoints so the iOS client always gets the same error shape.
    /// </summary>
    public static ApiErrorResponse FromModelState(ModelStateDictionary modelState)
    {
        ArgumentNullException.ThrowIfNull(modelState);

        var details = modelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .ToDictionary(
                entry => string.IsNullOrEmpty(entry.Key) ? "body" : entry.Key,
                entry => entry.Value!.Errors
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "Geçersiz değer."
                        : error.ErrorMessage)
                    .ToArray());

        return new ApiErrorResponse("VALIDATION", "İstek verileri doğrulamadan geçemedi.", details);
    }
}
