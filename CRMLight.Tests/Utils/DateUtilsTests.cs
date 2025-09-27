using CRMLight.Core.Models;
using CRMLight.Core.Utils;

namespace CRMLight.Tests.Utils;

/// <summary>
/// Tests for DateUtils utility class
/// </summary>
public class DateUtilsTests
{
    [Theory]
    [InlineData(1990, 1, 15, 2025, 1, 14, 2025, 1, 15)] // Day before birthday
    [InlineData(1990, 1, 15, 2025, 1, 15, 2026, 1, 15)] // On birthday - next occurrence
    [InlineData(1990, 1, 15, 2025, 1, 16, 2026, 1, 15)] // Day after birthday, next year
    [InlineData(2000, 2, 29, 2025, 2, 27, 2025, 2, 28)] // Leap year birthday in non-leap year
    [InlineData(2000, 2, 29, 2024, 2, 28, 2024, 2, 29)] // Leap year birthday in leap year
    [InlineData(1990, 12, 31, 2025, 12, 30, 2025, 12, 31)] // New Year's Eve
    [InlineData(1990, 12, 31, 2026, 1, 1, 2026, 12, 31)] // After New Year's Eve
    public void NextBirthday_VariousDates_ReturnsCorrectNextBirthday(
        int birthYear, int birthMonth, int birthDay,
        int fromYear, int fromMonth, int fromDay,
        int expectedYear, int expectedMonth, int expectedDay)
    {
        // Arrange
        var birthDate = new DateTime(birthYear, birthMonth, birthDay);
        var from = new DateTime(fromYear, fromMonth, fromDay);
        var expected = new DateTime(expectedYear, expectedMonth, expectedDay);

        // Act
        var nextBirthday = DateUtils.NextBirthday(birthDate, from);

        // Assert
        Assert.Equal(expected, nextBirthday);
    }

    [Fact]
    public void NextBirthday_LeapYearBirthday_InNonLeapYear_AdjustsToFeb28()
    {
        // Arrange
        var birthDate = new DateTime(2000, 2, 29); // Leap year birthday
        var from = new DateTime(2025, 1, 1); // Non-leap year

        // Act
        var nextBirthday = DateUtils.NextBirthday(birthDate, from);

        // Assert - Should be Feb 28 since 2025 is not a leap year
        Assert.Equal(new DateTime(2025, 2, 28), nextBirthday);
    }

    [Fact]
    public void NextBirthday_LeapYearBirthday_InLeapYear_ReturnsFeb29()
    {
        // Arrange
        var birthDate = new DateTime(2000, 2, 29);
        var from = new DateTime(2024, 1, 1); // 2024 is a leap year

        // Act
        var nextBirthday = DateUtils.NextBirthday(birthDate, from);

        // Assert - Should be Feb 29 in leap year
        Assert.Equal(new DateTime(2024, 2, 29), nextBirthday);
    }

    [Theory]
    [InlineData(1990, 1, 15, 2025, 1, 14, true)]  // Birthday tomorrow (Monday)
    [InlineData(1990, 1, 15, 2025, 1, 15, true)]  // Birthday today (Wednesday)
    [InlineData(1990, 1, 15, 2025, 1, 19, true)]  // Birthday this Sunday
    [InlineData(1990, 1, 15, 2025, 1, 20, false)] // Birthday was last Monday
    [InlineData(1990, 1, 15, 2025, 1, 8, false)]  // Birthday next week
    public void IsBirthdayInCurrentWeek_VariousDates_ReturnsCorrectResult(
        int birthYear, int birthMonth, int birthDay,
        int todayYear, int todayMonth, int todayDay,
        bool expected)
    {
        // Arrange
        var birthDate = new DateTime(birthYear, birthMonth, birthDay);
        var today = new DateTime(todayYear, todayMonth, todayDay);

        // Act
        var result = DateUtils.IsBirthdayInCurrentWeek(birthDate, today);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsBirthdayInCurrentWeek_LeapYearBirthday_HandlesCorrectly()
    {
        // Arrange
        var birthDate = new DateTime(2000, 2, 29); // Leap year birthday
        var today = new DateTime(2025, 2, 27); // Thursday in non-leap year

        // Act
        var result = DateUtils.IsBirthdayInCurrentWeek(birthDate, today);

        // Assert - Should find birthday on Feb 28 (Friday) in current week
        Assert.True(result);
    }

    [Theory]
    [InlineData(TipoQuota.Semestral, 2025, 1, 1, 2025, 7, 1)]   // Semestral: +6 months
    [InlineData(TipoQuota.Semestral, 2025, 7, 1, 2026, 1, 1)]   // Semestral: +6 months across year
    [InlineData(TipoQuota.Anual, 2025, 1, 1, 2026, 1, 1)]       // Anual: +1 year
    [InlineData(TipoQuota.Anual, 2025, 6, 15, 2026, 6, 15)]     // Anual: +1 year mid-year
    [InlineData(TipoQuota.Bianual, 2025, 1, 1, 2027, 1, 1)]     // Bianual: +2 years
    [InlineData(TipoQuota.Bianual, 2025, 6, 15, 2027, 6, 15)]   // Bianual: +2 years mid-year
    public void CalculateQuotaDueDate_VariousTypes_ReturnsCorrectDate(
        TipoQuota tipo,
        int startYear, int startMonth, int startDay,
        int expectedYear, int expectedMonth, int expectedDay)
    {
        // Arrange
        var startDate = new DateTime(startYear, startMonth, startDay);
        var expected = new DateTime(expectedYear, expectedMonth, expectedDay);

        // Act
        var dueDate = DateUtils.CalculateQuotaDueDate(startDate, tipo);

        // Assert
        Assert.Equal(expected, dueDate);
    }

    [Fact]
    public void CalculateQuotaDueDate_NullJoinDate_ReturnsNull()
    {
        // Arrange
        DateTime? joinDate = null;
        var tipo = TipoQuota.Semestral;

        // Act
        var dueDate = DateUtils.CalculateQuotaDueDate(joinDate, tipo);

        // Assert
        Assert.Null(dueDate);
    }

    [Fact]
    public void CalculateQuotaDueDate_Semestral_AddsSixMonths()
    {
        // Arrange
        var joinDate = new DateTime(2025, 3, 15);

        // Act
        var dueDate = DateUtils.CalculateQuotaDueDate(joinDate, TipoQuota.Semestral);

        // Assert
        Assert.Equal(new DateTime(2025, 9, 15), dueDate);
    }

    [Fact]
    public void CalculateQuotaDueDate_Anual_AddsOneYear()
    {
        // Arrange
        var joinDate = new DateTime(2025, 3, 15);

        // Act
        var dueDate = DateUtils.CalculateQuotaDueDate(joinDate, TipoQuota.Anual);

        // Assert
        Assert.Equal(new DateTime(2026, 3, 15), dueDate);
    }

    [Fact]
    public void CalculateQuotaDueDate_Bianual_AddsTwoYears()
    {
        // Arrange
        var joinDate = new DateTime(2025, 3, 15);

        // Act
        var dueDate = DateUtils.CalculateQuotaDueDate(joinDate, TipoQuota.Bianual);

        // Assert
        Assert.Equal(new DateTime(2027, 3, 15), dueDate);
    }
}

