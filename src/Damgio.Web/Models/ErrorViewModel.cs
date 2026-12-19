namespace Damgio.Web.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    /// <summary>HTTP status code shown on the page (W8).</summary>
    public int StatusCode { get; set; } = 500;

    /// <summary>Turkish page title, from <c>ErrorMessages.ForPage</c>.</summary>
    public string Title { get; set; } = "Beklenmeyen bir hata oluştu";

    /// <summary>Turkish explanation, from <c>ErrorMessages.ForPage</c>.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Path the user originally requested (only for re-executed status pages).</summary>
    public string? OriginalPath { get; set; }
}
