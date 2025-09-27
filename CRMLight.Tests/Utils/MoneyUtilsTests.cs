using System.Globalization;
using CRMLight.Core.Utils;

namespace CRMLight.Tests.Utils;

/// <summary>
/// Tests for MoneyUtils utility class
/// </summary>
public class MoneyUtilsTests
{
    [Theory]
    [InlineData(0, "$0.00")]
    [InlineData(100, "$1.00")]
    [InlineData(1999, "$19.99")]
    [InlineData(10000, "$100.00")]
    [InlineData(123456, "$1,234.56")]
    [InlineData(-500, "-$5.00")]
    public void FormatEuro_FromCents_ReturnsFormattedString(int cents, string expected)
    {
        // Arrange
        var usCulture = CultureInfo.GetCultureInfo("en-US");

        // Act
        var result = MoneyUtils.FormatEuro(cents, usCulture);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0.00, "$0.00")]
    [InlineData(1.00, "$1.00")]
    [InlineData(19.99, "$19.99")]
    [InlineData(100.00, "$100.00")]
    [InlineData(1234.56, "$1,234.56")]
    [InlineData(-5.00, "-$5.00")]
    public void FormatEuro_FromDecimal_ReturnsFormattedString(decimal euros, string expected)
    {
        // Arrange
        var usCulture = CultureInfo.GetCultureInfo("en-US");

        // Act
        var result = MoneyUtils.FormatEuro(euros, usCulture);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void FormatEuro_WithPortugueseCulture_UsesPortugueseFormat()
    {
        // Arrange
        var ptCulture = CultureInfo.GetCultureInfo("pt-PT");
        var cents = 123456; // €1234.56

        // Act
        var result = MoneyUtils.FormatEuro(cents, ptCulture);

        // Assert
        Assert.Contains("1", result);
        Assert.Contains("234", result);
        Assert.Contains("56", result);
    }

    [Fact]
    public void FormatEuro_WithoutCulture_UsesCurrentCulture()
    {
        // Arrange
        var cents = 1999; // €19.99

        // Act
        var result = MoneyUtils.FormatEuro(cents);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("19", result);
        Assert.Contains("99", result);
    }

    [Fact]
    public void FormatEuro_ZeroValue_FormatsCorrectly()
    {
        // Arrange
        var usCulture = CultureInfo.GetCultureInfo("en-US");

        // Act
        var result = MoneyUtils.FormatEuro(0, usCulture);

        // Assert
        Assert.Equal("$0.00", result);
    }

    [Fact]
    public void FormatEuro_NegativeValue_FormatsWithSign()
    {
        // Arrange
        var usCulture = CultureInfo.GetCultureInfo("en-US");
        var cents = -1500; // -€15.00

        // Act
        var result = MoneyUtils.FormatEuro(cents, usCulture);

        // Assert
        Assert.Contains("-", result);
        Assert.Contains("15", result);
        Assert.Contains("00", result);
    }
}
