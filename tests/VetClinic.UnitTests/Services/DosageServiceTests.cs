using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

/// <summary>
/// F6 — калькулятор дози препарату за вагою.
/// </summary>
public class DosageServiceTests
{
    private readonly Mock<IMedicationRepository> _medications = new();

    public DosageServiceTests()
    {
        _medications.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(Amoxicillin());
        _medications.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(Carprofen());
        _medications.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(Meloxicam());
    }

    private DosageService CreateSut() => new(_medications.Object);

    /// <summary>
    /// UT-31. Звичайна вага: Амоксицилін 10 мг/кг для собаки 12,5 кг дає 125,00 мг без коригування до мін/макс.
    /// </summary>
    [Fact]
    public async Task CalculateDoseAsync_NormalWeight_ReturnsWeightTimesRate()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.CalculateDoseAsync(1, 12.5m, Species.Dog);

        // Assert
        Assert.Equal(125.00m, result.DoseMg);
        Assert.False(result.AdjustedToMin);
        Assert.False(result.AdjustedToMax);
    }

    /// <summary>
    /// UT-32. Межа максимуму: розрахункова доза рівно 500 мг (50,0 кг) повертається як є, без прапорця AdjustedToMax.
    /// </summary>
    [Fact]
    public async Task CalculateDoseAsync_RawEqualsMax_ReturnsMaxWithoutFlag()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.CalculateDoseAsync(1, 50.0m, Species.Dog);

        // Assert
        Assert.Equal(500m, result.DoseMg);
        Assert.False(result.AdjustedToMax);
    }

    /// <summary>
    /// UT-33. Понад максимум: 50,1 кг дає розрахункову дозу 501 мг, яка обмежується до 500 мг з прапорцем AdjustedToMax.
    /// </summary>
    [Fact]
    public async Task CalculateDoseAsync_RawAboveMax_CapsAndFlags()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.CalculateDoseAsync(1, 50.1m, Species.Dog);

        // Assert
        Assert.Equal(500m, result.DoseMg);
        Assert.Equal(501m, result.RawDoseMg);
        Assert.True(result.AdjustedToMax);
    }

    /// <summary>
    /// UT-34. Межа мінімуму: 1,0 кг (10 мг) піднімається до мінімуму 25 мг з прапорцем; 2,5 кг (рівно 25 мг) — без прапорця.
    /// </summary>
    [Theory]
    [InlineData(1.0, true)]
    [InlineData(2.5, false)]
    public async Task CalculateDoseAsync_RawBelowOrAtMin_ReturnsMin(double weight, bool expectedFlag)
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.CalculateDoseAsync(1, (decimal)weight, Species.Dog);

        // Assert
        Assert.Equal(25m, result.DoseMg);
        Assert.Equal(expectedFlag, result.AdjustedToMin);
    }

    /// <summary>
    /// UT-35. Вага поза діапазоном 0,1–100 кг (0,09; 0; −1; 100,01) відхиляється кодом DOSE_WEIGHT_OUT_OF_RANGE
    /// ще до звернення до репозиторію препаратів.
    /// </summary>
    [Theory]
    [InlineData(0.09)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100.01)]
    public async Task CalculateDoseAsync_WeightOutsideRange_ThrowsWithoutRepositoryCall(double weight)
    {
        // Arrange
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CalculateDoseAsync(1, (decimal)weight, Species.Dog);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("DOSE_WEIGHT_OUT_OF_RANGE", ex.Code);
        _medications.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// UT-36. Межі ваги включно приймаються: 0,1 кг (розрахунково 1 мг) піднімається до мінімуму 25 мг,
    /// 100,0 кг (1000 мг) обмежується максимумом 500 мг; відповідні прапорці встановлені.
    /// </summary>
    [Theory]
    [InlineData(0.1, 1.0, 25.0, true, false)]
    [InlineData(100.0, 1000.0, 500.0, false, true)]
    public async Task CalculateDoseAsync_WeightAtRangeLimits_Succeeds(
        double weight, double expectedRaw, double expectedDose, bool toMin, bool toMax)
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.CalculateDoseAsync(1, (decimal)weight, Species.Dog);

        // Assert
        Assert.Equal((decimal)expectedRaw, result.RawDoseMg);
        Assert.Equal((decimal)expectedDose, result.DoseMg);
        Assert.True(result.AdjustedToMin == toMin && result.AdjustedToMax == toMax);
    }

    /// <summary>
    /// UT-37. Карпрофен призначений лише для собак — для кролика виняток MEDICATION_SPECIES_NOT_ALLOWED
    /// з назвою препарату в повідомленні.
    /// </summary>
    [Fact]
    public async Task CalculateDoseAsync_SpeciesNotAllowed_Throws()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CalculateDoseAsync(2, 2.0m, Species.Rabbit);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("MEDICATION_SPECIES_NOT_ALLOWED", ex.Code);
        Assert.Contains("Карпрофен", ex.Message);
    }

    /// <summary>
    /// UT-38. Неіснуючий препарат: NotFoundException, репозиторій запитано рівно один раз.
    /// </summary>
    [Fact]
    public async Task CalculateDoseAsync_UnknownMedication_ThrowsNotFound()
    {
        // Arrange
        _medications.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Medication?)null);
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CalculateDoseAsync(99, 10m, Species.Dog);

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Препарат не знайдено.", ex.Message);
        _medications.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Once);
    }

    /// <summary>
    /// UT-55. Округлення половинного значення від нуля: Мелоксикам 0,1 мг/кг для собаки 45,65 кг дає 4,565 → 4,57 мг
    /// (банківське округлення дало б 4,56), без підняття до мінімуму.
    /// </summary>
    [Fact]
    public async Task CalculateDoseAsync_HalfStepRaw_RoundsAwayFromZero()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.CalculateDoseAsync(3, 45.65m, Species.Dog);

        // Assert
        Assert.Equal(4.57m, result.DoseMg);
        Assert.False(result.AdjustedToMin);
    }

    // ---------- додаткові випадки (UT-56+) ----------

    /// <summary>
    /// UT-68. Повідомлення про недозволений вид містить і препарат, і вид українською:
    /// «Препарат «Карпрофен» не призначений для виду «Кіт».».
    /// </summary>
    [Fact]
    public async Task CalculateDoseAsync_CarprofenForCat_MessageNamesMedicationAndSpecies()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CalculateDoseAsync(2, 4.0m, Species.Cat);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("MEDICATION_SPECIES_NOT_ALLOWED", ex.Code);
        Assert.Equal("Препарат «Карпрофен» не призначений для виду «Кіт».", ex.Message);
    }

    /// <summary>
    /// UT-69. Мелоксикам дозволений для кролика: 2,0 кг дає 0,2 мг, що піднімається до мінімуму 0,5 мг;
    /// у результаті повертається назва препарату.
    /// </summary>
    [Fact]
    public async Task CalculateDoseAsync_MeloxicamForSmallRabbit_RaisesToMinAndReturnsName()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.CalculateDoseAsync(3, 2.0m, Species.Rabbit);

        // Assert
        Assert.Equal("Мелоксикам", result.MedicationName);
        Assert.Equal(0.20m, result.RawDoseMg);
        Assert.Equal(0.5m, result.DoseMg);
        Assert.True(result.AdjustedToMin);
    }
}
