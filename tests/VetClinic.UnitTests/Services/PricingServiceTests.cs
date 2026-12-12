using VetClinic.Web.Models;
using VetClinic.Web.Services;

namespace VetClinic.UnitTests.Services;

/// <summary>
/// F5 — appointment price. PricingService has no dependencies, so the real class is tested directly.
/// </summary>
public class PricingServiceTests
{
    private readonly PricingService _sut = new();

    /// <summary>
    /// UT-26. Еталонні набори зі специфікації дають очікувану підсумкову ціну:
    /// базова ціна за типом, доплата за тривалість, терміновість +25 % і знижка 10 %.
    /// </summary>
    [Theory]
    [InlineData(AppointmentType.Consultation, 30, false, 0, 500.00)]
    [InlineData(AppointmentType.Vaccination, 15, false, 0, 350.00)]
    [InlineData(AppointmentType.Dental, 30, false, 0, 900.00)]
    [InlineData(AppointmentType.Consultation, 60, false, 0, 800.00)]
    [InlineData(AppointmentType.Consultation, 45, true, 0, 812.50)]
    [InlineData(AppointmentType.Dental, 120, true, 4, 2025.00)]
    public void CalculatePrice_ReferenceInputs_ReturnsExpectedTotal(
        AppointmentType type, int duration, bool urgent, int visits, double expected)
    {
        // Arrange
        var expectedTotal = (decimal)expected;

        // Act
        var result = _sut.CalculatePrice(type, duration, urgent, visits);

        // Assert
        Assert.Equal(expectedTotal, result.Total);
    }

    /// <summary>
    /// UT-27. Межа знижки: 3 завершені візити — знижки ще немає, консультація коштує 500,00.
    /// </summary>
    [Fact]
    public void CalculatePrice_ThreeCompletedVisits_NoDiscount()
    {
        // Arrange
        const int visits = 3;

        // Act
        var result = _sut.CalculatePrice(AppointmentType.Consultation, 30, false, visits);

        // Assert
        Assert.Equal(0m, result.Discount);
        Assert.Equal(500m, result.Total);
    }

    /// <summary>
    /// UT-28. Межа знижки: 4 завершені візити (тобто 5-й візит) — знижка 10 %, ціна 450,00 замість 500,00.
    /// </summary>
    [Fact]
    public void CalculatePrice_FourCompletedVisits_AppliesTenPercent()
    {
        // Arrange
        const int visits = 4;

        // Act
        var result = _sut.CalculatePrice(AppointmentType.Consultation, 30, false, visits);

        // Assert
        Assert.Equal(450m, result.Total);
        Assert.NotEqual(500m, result.Total);
        Assert.True(result.Discount > 0);
    }

    /// <summary>
    /// UT-29. Терміновість застосовується до знижки: доплата 125,00, знижка 10 % від 625,00 = 62,50, разом 562,50.
    /// </summary>
    [Fact]
    public void CalculatePrice_UrgentAndLoyal_AppliesSurchargeBeforeDiscount()
    {
        // Arrange
        const bool urgent = true;

        // Act
        var result = _sut.CalculatePrice(AppointmentType.Consultation, 30, urgent, 4);

        // Assert
        Assert.Equal(125m, result.UrgentSurcharge);
        Assert.Equal(62.50m, result.Discount);
        Assert.Equal(562.50m, result.Total);
    }

    /// <summary>
    /// UT-30. Некоректні аргументи (від'ємна кількість візитів, тривалість 14, 121 або не кратна 15)
    /// спричиняють ArgumentOutOfRangeException.
    /// </summary>
    [Theory]
    [InlineData(30, -1)]
    [InlineData(14, 0)]
    [InlineData(121, 0)]
    [InlineData(20, 0)]
    public void CalculatePrice_InvalidArguments_ThrowsArgumentOutOfRange(int duration, int visits)
    {
        // Arrange
        var type = AppointmentType.Consultation;

        // Act
        Action act = () => _sut.CalculatePrice(type, duration, false, visits);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    /// <summary>
    /// UT-66. Повна розбивка для найдорожчого випадку (стоматологія 120 хв, терміново, 4 візити):
    /// база 900, доплата за тривалість 900, терміновість 450, проміжна сума 2250, знижка 225, разом 2025.
    /// </summary>
    [Fact]
    public void CalculatePrice_DentalLongUrgentLoyal_ReturnsFullBreakdown()
    {
        // Arrange
        var expected = new PriceBreakdown(900m, 900m, 450m, 2250m, 225m, 2025m);

        // Act
        var result = _sut.CalculatePrice(AppointmentType.Dental, 120, true, 4);

        // Assert
        Assert.Equal(expected, result);
    }

    /// <summary>
    /// UT-67. Доплата за тривалість нараховується лише за повні 15 хв понад 30: 15 і 30 хв — 0, 45 — 150, 60 — 300, 120 — 900.
    /// </summary>
    [Theory]
    [InlineData(15, 0)]
    [InlineData(30, 0)]
    [InlineData(45, 150)]
    [InlineData(60, 300)]
    [InlineData(120, 900)]
    public void CalculatePrice_Duration_AddsExtraPerFifteenMinutesOverThirty(int duration, int expectedExtra)
    {
        // Arrange
        var type = AppointmentType.Vaccination;

        // Act
        var result = _sut.CalculatePrice(type, duration, false, 0);

        // Assert
        Assert.Equal((decimal)expectedExtra, result.DurationExtra);
        Assert.Equal(350m + expectedExtra, result.Total);
    }
}
