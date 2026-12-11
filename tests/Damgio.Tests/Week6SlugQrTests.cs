using Damgio.Core.Common;
using Damgio.Web.Controllers;
using Damgio.Web.Services;
using Xunit;

namespace Damgio.Tests;

/// <summary>W6 — QR/slug ile kart açma: URL'den gelen slug ve NFC anahtarı doğrulaması.</summary>
public class Week6SlugQrTests
{
    [Theory]
    [InlineData("kadikoy-damgio-cafe", "kadikoy-damgio-cafe")]
    [InlineData("  Kadikoy-Damgio-Cafe ", "kadikoy-damgio-cafe")]
    [InlineData("cafe42", "cafe42")]
    public void TryNormalizeRouteSlug_ValidInput_ReturnsCanonicalSlug(string raw, string expected)
    {
        Assert.True(SlugHelper.TryNormalizeRouteSlug(raw, out var slug));
        Assert.Equal(expected, slug);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a")]
    [InlineData("-cafe")]
    [InlineData("cafe-")]
    [InlineData("cafe--bar")]
    [InlineData("kadıköy")]
    [InlineData("cafe%20bar")]
    [InlineData("cafe/../admin")]
    [InlineData("<script>")]
    public void TryNormalizeRouteSlug_MalformedInput_IsRejected(string? raw)
    {
        Assert.False(SlugHelper.TryNormalizeRouteSlug(raw, out var slug));
        Assert.Equal(string.Empty, slug);
    }

    [Fact]
    public void TryNormalizeRouteSlug_TooLong_IsRejected()
    {
        Assert.True(SlugHelper.TryNormalizeRouteSlug(new string('a', SlugHelper.MaxRouteSlugLength), out _));
        Assert.False(SlugHelper.TryNormalizeRouteSlug(new string('a', SlugHelper.MaxRouteSlugLength + 1), out _));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("1234567", false)]
    [InlineData("12345678", true)]
    public void IsValidTapKey_EnforcesApiLengthRule(string? key, bool expected)
    {
        Assert.Equal(expected, CustomerCardController.IsValidTapKey(key));
    }

    [Fact]
    public void IsValidTapKey_RejectsKeysLongerThan200()
    {
        Assert.True(CustomerCardController.IsValidTapKey(new string('k', 200)));
        Assert.False(CustomerCardController.IsValidTapKey(new string('k', 201)));
    }

    [Fact]
    public void QrCardUrl_AlwaysPassesRouteSlugValidation()
    {
        // QR'a basılan adresin slug kısmı, /s/{slug} doğrulamasından geçmeli (aksi halde basılı kart 404 verir).
        var url = QrCodeService.BuildCardUrl(null, "http://localhost:5282", "Kadikoy-Damgio-Cafe");
        var slugPart = url[(url.LastIndexOf('/') + 1)..];

        Assert.True(SlugHelper.TryNormalizeRouteSlug(slugPart, out var normalized));
        Assert.Equal(slugPart, normalized);
    }
}
