using QRCoder;

namespace Damgio.Web.Services;

/// <summary>
/// Settings for links printed on QR codes and NFC tags.
/// <c>Damgio:PublicBaseUrl</c> is the address phones use to reach the portal
/// (e.g. <c>http://192.168.1.20:5282</c> on a local network). When empty, the current request's address is used.
/// </summary>
public class PublicUrlOptions
{
    public const string SectionName = "Damgio";

    public string? PublicBaseUrl { get; set; }
}

/// <summary>Creates QR code images for shop card links (W6 — QR/slug ile kart açma).</summary>
public interface IQrCodeService
{
    /// <summary>PNG image of a QR code that encodes <paramref name="text"/>.</summary>
    byte[] CreatePng(string text, int pixelsPerModule = 10);
}

public sealed class QrCodeService : IQrCodeService
{
    public const int MinPixelsPerModule = 2;
    public const int MaxPixelsPerModule = 40;
    public const int MaxTextLength = 1000;

    public byte[] CreatePng(string text, int pixelsPerModule = 10)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (text.Length > MaxTextLength)
        {
            throw new ArgumentException($"QR içeriği en fazla {MaxTextLength} karakter olabilir.", nameof(text));
        }

        var size = Math.Clamp(pixelsPerModule, MinPixelsPerModule, MaxPixelsPerModule);

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(size);
    }

    /// <summary>
    /// Absolute customer-card URL for a shop: <c>{base}/s/{slug}</c>.
    /// <paramref name="configuredBaseUrl"/> wins; otherwise <paramref name="requestBaseUrl"/> (scheme://host) is used.
    /// </summary>
    public static string BuildCardUrl(string? configuredBaseUrl, string requestBaseUrl, string slug)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        var baseUrl = string.IsNullOrWhiteSpace(configuredBaseUrl) ? requestBaseUrl : configuredBaseUrl;
        return $"{baseUrl.Trim().TrimEnd('/')}/s/{Uri.EscapeDataString(slug.Trim().ToLowerInvariant())}";
    }
}
