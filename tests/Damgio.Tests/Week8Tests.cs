using Damgio.Infrastructure.Identity;
using Damgio.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Damgio.Tests;

/// <summary>Hafta 8 (Zehra): hata mesajları — HTML hata sayfası metinleri, API hata gövdeleri, Türkçe Identity hataları.</summary>
public class Week8Tests
{
    // ---------- HTML hata sayfaları ----------

    [Theory]
    [InlineData(400, "Geçersiz istek")]
    [InlineData(403, "Yetkisiz erişim")]
    [InlineData(404, "Sayfa bulunamadı")]
    [InlineData(405, "İşlem desteklenmiyor")]
    [InlineData(500, "Beklenmeyen bir hata oluştu")]
    [InlineData(503, "Beklenmeyen bir hata oluştu")]
    public void ForPage_ReturnsTurkishTitle(int statusCode, string expectedTitle)
    {
        var text = ErrorMessages.ForPage(statusCode);

        Assert.Equal(expectedTitle, text.Title);
        Assert.False(string.IsNullOrWhiteSpace(text.Message));
    }

    [Fact]
    public void ForPage_UnknownCode_FallsBackToGenericText()
    {
        var text = ErrorMessages.ForPage(418);

        Assert.Equal("Bir sorun oluştu", text.Title);
    }

    // ---------- API: gövdesiz hata yanıtları ----------

    [Theory]
    [InlineData(400, "VALIDATION")]
    [InlineData(401, "UNAUTHENTICATED")]
    [InlineData(403, "PERMISSION_DENIED")]
    [InlineData(404, "NOT_FOUND")]
    [InlineData(405, "METHOD_NOT_ALLOWED")]
    [InlineData(415, "VALIDATION")]
    [InlineData(429, "RATE_LIMITED")]
    [InlineData(500, "INTERNAL")]
    public void ForApiStatus_MapsToStandardErrorCode(int statusCode, string expectedCode)
    {
        var body = ErrorMessages.ForApiStatus(statusCode);

        Assert.Equal(expectedCode, body.Code);
        Assert.False(string.IsNullOrWhiteSpace(body.Message));
        Assert.Null(body.Details);
    }

    // ---------- API: yakalanmamış istisnalar ----------

    [Fact]
    public void ForApiException_UnknownException_Is500WithoutLeakingDetails()
    {
        var exception = new InvalidOperationException("Npgsql: password authentication failed for user 'damgio'");

        var (status, body) = ErrorMessages.ForApiException(exception, "trace-123");

        Assert.Equal(StatusCodes.Status500InternalServerError, status);
        Assert.Equal("INTERNAL", body.Code);
        Assert.Contains("trace-123", body.Message);
        Assert.DoesNotContain("Npgsql", body.Message);
        Assert.DoesNotContain("password", body.Message);
    }

    [Fact]
    public void ForApiException_BadHttpRequest_KeepsItsStatusCode()
    {
        var exception = new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge);

        var (status, body) = ErrorMessages.ForApiException(exception, null);

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, status);
        Assert.Equal("VALIDATION", body.Code);
        Assert.DoesNotContain("Hata kodu", body.Message);
    }

    [Fact]
    public void ForApiException_ConcurrencyConflict_Is409()
    {
        var (status, body) = ErrorMessages.ForApiException(new DbUpdateConcurrencyException("conflict"), "t1");

        Assert.Equal(StatusCodes.Status409Conflict, status);
        Assert.Equal("CONFLICT", body.Code);
    }

    [Fact]
    public void ForApiException_RejectsNull()
    {
        Assert.Throws<ArgumentNullException>(() => ErrorMessages.ForApiException(null!, null));
    }

    // ---------- Türkçe Identity hataları ----------

    [Fact]
    public void TurkishDescriber_PasswordRules_AreTurkish()
    {
        var describer = new TurkishIdentityErrorDescriber();

        Assert.Equal("Şifre en az 8 karakter olmalıdır.", describer.PasswordTooShort(8).Description);
        Assert.Contains("rakam", describer.PasswordRequiresDigit().Description);
        Assert.Contains("büyük harf", describer.PasswordRequiresUpper().Description);
        Assert.Contains("küçük harf", describer.PasswordRequiresLower().Description);
    }

    [Fact]
    public void TurkishDescriber_KeepsIdentityErrorCodes()
    {
        var turkish = new TurkishIdentityErrorDescriber();
        var english = new IdentityErrorDescriber();

        Assert.Equal(english.DuplicateEmail("a@b.com").Code, turkish.DuplicateEmail("a@b.com").Code);
        Assert.Equal(english.PasswordTooShort(8).Code, turkish.PasswordTooShort(8).Code);
        Assert.Equal(english.UserNotInRole("Admin").Code, turkish.UserNotInRole("Admin").Code);
    }

    [Fact]
    public void TurkishDescriber_DuplicateEmail_MentionsEmail()
    {
        var error = new TurkishIdentityErrorDescriber().DuplicateEmail("musteri@damgio.com");

        Assert.Contains("musteri@damgio.com", error.Description);
        Assert.Contains("zaten", error.Description);
    }
}
