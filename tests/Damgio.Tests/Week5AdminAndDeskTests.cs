using System.ComponentModel.DataAnnotations;
using System.Text;
using Damgio.Web.Models.Admin;
using Damgio.Web.Models.Desk;
using Damgio.Web.Services;
using Xunit;

namespace Damgio.Tests;

public class Week5AdminAndDeskTests
{
    private static IList<ValidationResult> ValidateModel(object model)
    {
        var results = new List<ValidationResult>();
        var ctx = new ValidationContext(model, null, null);
        Validator.TryValidateObject(model, ctx, results, true);
        return results;
    }

    [Fact]
    public void DeviceCreateInputModel_ValidInput_PassesValidation()
    {
        var model = new DeviceCreateInputModel
        {
            ShopId = 1,
            ProgramId = 2,
            Name = "Kasa 1 NFC Tokmak",
            CustomKey = "my-custom-key-1234",
            IsActive = true
        };

        var results = ValidateModel(model);
        Assert.Empty(results);
    }

    [Theory]
    [InlineData("", "my-valid-key-123", "Cihaz adı zorunludur.")]
    [InlineData("Kasa 1", "short", "Özel anahtar 8 ile 100 karakter arasında olmalıdır.")]
    public void DeviceCreateInputModel_InvalidInput_ReturnsExpectedError(
        string name, string customKey, string expectedError)
    {
        var model = new DeviceCreateInputModel
        {
            ShopId = 1,
            ProgramId = 1,
            Name = name,
            CustomKey = customKey
        };

        var results = ValidateModel(model);
        Assert.Contains(results, r => r.ErrorMessage == expectedError);
    }

    [Theory]
    [InlineData(0, 10, 0.0)]
    [InlineData(5, 0, 0.0)]
    [InlineData(3, 4, 75.0)]
    [InlineData(2, 3, 66.7)]
    public void AdminMetricsCalculator_CalculatePercentage_ComputesExpectedValue(int part, int total, double expected)
    {
        var actual = AdminMetricsCalculator.CalculatePercentage(part, total);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("Kadikoy Cafe", "Kadikoy Cafe")]
    [InlineData("Moda, Kadikoy", "\"Moda, Kadikoy\"")]
    [InlineData("Cafe \"Damgio\"", "\"Cafe \"\"Damgio\"\"\"")]
    [InlineData("=SUM(A1:A2)", "'=SUM(A1:A2)")]
    [InlineData("+1234", "'+1234")]
    public void AdminMetricsCalculator_EscapeCsvField_SanitizesProperly(string? input, string expected)
    {
        var actual = AdminMetricsCalculator.EscapeCsvField(input);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void AdminMetricsCalculator_BuildShopMetricsCsv_IncludesUtf8BomAndShopRow()
    {
        var rows = new List<ShopMetricsRowViewModel>
        {
            new()
            {
                ShopId = 1,
                ShopName = "Kadıköy Damgio Cafe",
                ShopSlug = "kadikoy-damgio-cafe",
                IsActive = true,
                ProgramCount = 1,
                DeviceCount = 2,
                CardCount = 14,
                TotalStamps = 45,
                TapStamps = 35,
                ManualStamps = 10,
                RewardsEarned = 6,
                RewardsUsed = 4,
                RedemptionRatePercent = 66.7
            }
        };

        var bytes = AdminMetricsCalculator.BuildShopMetricsCsv(rows);

        // UTF-8 BOM: EF BB BF
        Assert.True(bytes.Length > 3);
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);

        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("Isletme,Slug,Durum", text);
        Assert.Contains("Kadıköy Damgio Cafe,kadikoy-damgio-cafe,Aktif,1,2,14,45,35,10,6,4,2,66.7", text);
    }

    [Fact]
    public void PendingRewards_NeverReturnsNegative()
    {
        var dashboard = new AdminDashboardViewModel
        {
            TotalRewardsEarned = 2,
            TotalRewardsUsed = 5
        };

        var shopRow = new ShopMetricsRowViewModel
        {
            RewardsEarned = 1,
            RewardsUsed = 3
        };

        Assert.Equal(0, dashboard.PendingRewards);
        Assert.Equal(0, shopRow.PendingRewards);
    }

    [Fact]
    public void DeskCardViewModel_DefaultValuesAreInitialized()
    {
        var card = new DeskCardViewModel
        {
            CardId = 10,
            CustomerName = "Demo Müşteri",
            CurrentStamps = 4,
            RequiredStamps = 7,
            LifetimeStamps = 11,
            AvailableRewards = 1
        };

        Assert.Equal(10, card.CardId);
        Assert.Equal(1, card.AvailableRewards);
        Assert.Equal(4, card.CurrentStamps);
    }
}
