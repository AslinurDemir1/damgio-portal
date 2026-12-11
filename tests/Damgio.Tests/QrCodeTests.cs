using Damgio.Web.Services;
using Xunit;

namespace Damgio.Tests;

/// <summary>Hafta 6 — QR/slug ile kart açma: QR üretimi ve kart adresi.</summary>
public class QrCodeTests
{
    [Fact]
    public void CreatePng_ReturnsPngImage()
    {
        var png = new QrCodeService().CreatePng("http://localhost:5282/s/kadikoy-damgio-cafe");

        Assert.True(png.Length > 100);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png.Take(4).ToArray());
    }

    [Fact]
    public void CreatePng_BiggerModulesMakeBiggerImage()
    {
        var service = new QrCodeService();
        Assert.True(service.CreatePng("https://damgio.example/s/test", 20).Length >
                    service.CreatePng("https://damgio.example/s/test", 2).Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreatePng_RejectsEmptyText(string text)
    {
        Assert.ThrowsAny<ArgumentException>(() => new QrCodeService().CreatePng(text));
    }

    [Fact]
    public void CreatePng_RejectsTooLongText()
    {
        Assert.Throws<ArgumentException>(() => new QrCodeService().CreatePng(new string('a', QrCodeService.MaxTextLength + 1)));
    }

    [Theory]
    [InlineData(null, "http://localhost:5282", "kadikoy-damgio-cafe", "http://localhost:5282/s/kadikoy-damgio-cafe")]
    [InlineData("", "http://localhost:5282", "Kadikoy-Damgio-Cafe", "http://localhost:5282/s/kadikoy-damgio-cafe")]
    [InlineData("http://192.168.1.20:5282/", "http://localhost:5282", "moda", "http://192.168.1.20:5282/s/moda")]
    [InlineData("https://damgio.app", "http://localhost:5282", " moda ", "https://damgio.app/s/moda")]
    public void BuildCardUrl_PrefersConfiguredBase(string? configured, string request, string slug, string expected)
    {
        Assert.Equal(expected, QrCodeService.BuildCardUrl(configured, request, slug));
    }
}
