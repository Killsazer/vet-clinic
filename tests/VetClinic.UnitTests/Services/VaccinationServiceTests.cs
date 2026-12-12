using Microsoft.Extensions.Time.Testing;
using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

/// <summary>
/// F7 — vaccination schedule.
/// </summary>
public class VaccinationServiceTests
{
    private readonly Mock<IVaccinationRepository> _vaccinations = new();
    private readonly Mock<IPetRepository> _pets = new();
    private readonly FakeTimeProvider _time = CreateClock();

    private static readonly DateOnly DogBirth = new(2021, 6, 1);
    private static readonly DateOnly RabbitBirth = new(2023, 6, 1);

    public VaccinationServiceTests()
    {
        _pets.Setup(r => r.GetByIdAsync(PetId)).ReturnsAsync(Dog());
        _pets.Setup(r => r.GetByIdAsync(RabbitId)).ReturnsAsync(Rabbit());
        _vaccinations.Setup(r => r.GetByPetAsync(It.IsAny<int>())).ReturnsAsync(new List<Vaccination>());
        _vaccinations.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Vaccination>());
    }

    private VaccinationService CreateSut() => new(_vaccinations.Object, _pets.Object, _time);

    /// <summary>
    /// UT-39. Межа віку для комплексної вакцини: у віці 364 дні наступна дата — через 28 днів (серія),
    /// у віці 365 днів — через 365 днів (щорічна).
    /// </summary>
    [Theory]
    [InlineData(364, 28)]
    [InlineData(365, 365)]
    public void CalculateNextDueDate_ComplexAgeBoundary_ReturnsSeriesOrAnnualDate(int ageDays, int expectedInterval)
    {
        // Arrange
        var sut = CreateSut();
        var vaccinatedOn = DogBirth.AddDays(ageDays);

        // Act
        var result = sut.CalculateNextDueDate(Species.Dog, VaccineType.Complex, DogBirth, vaccinatedOn);

        // Assert
        Assert.Equal(vaccinatedOn.AddDays(expectedInterval), result);
    }

    /// <summary>
    /// UT-40. На день молодша за мінімальний вік тварина (сказ 83, комплексна 41, ГХВК 69 днів)
    /// не може бути щеплена — код VACCINE_TOO_YOUNG.
    /// </summary>
    [Theory]
    [InlineData(Species.Dog, VaccineType.Rabies, 83)]
    [InlineData(Species.Cat, VaccineType.Complex, 41)]
    [InlineData(Species.Rabbit, VaccineType.Rhd, 69)]
    public void CalculateNextDueDate_BelowMinimumAge_Throws(Species species, VaccineType type, int ageDays)
    {
        // Arrange
        var sut = CreateSut();
        var birth = new DateOnly(2026, 6, 1);

        // Act
        Action act = () => sut.CalculateNextDueDate(species, type, birth, birth.AddDays(ageDays));

        // Assert
        var ex = Assert.Throws<BusinessRuleException>(act);
        Assert.Equal("VACCINE_TOO_YOUNG", ex.Code);
    }

    /// <summary>
    /// UT-41. Рівно мінімальний вік (сказ 84, комплексна 42, ГХВК 70 днів) дозволений; наступна дата —
    /// через 365, 28 і 180 днів відповідно.
    /// </summary>
    [Theory]
    [InlineData(Species.Dog, VaccineType.Rabies, 84, 365)]
    [InlineData(Species.Cat, VaccineType.Complex, 42, 28)]
    [InlineData(Species.Rabbit, VaccineType.Rhd, 70, 180)]
    public void CalculateNextDueDate_ExactlyMinimumAge_ReturnsDate(Species species, VaccineType type, int ageDays, int interval)
    {
        // Arrange
        var sut = CreateSut();
        var birth = new DateOnly(2026, 6, 1);
        var vaccinatedOn = birth.AddDays(ageDays);

        // Act
        var result = sut.CalculateNextDueDate(species, type, birth, vaccinatedOn);

        // Assert
        Assert.Equal(vaccinatedOn.AddDays(interval), result);
    }

    /// <summary>
    /// UT-42. Вакцина ГХВК не застосовується для собак — виняток із назвою вакцини «ГХВК» у повідомленні.
    /// </summary>
    [Fact]
    public void CalculateNextDueDate_VaccineNotForSpecies_Throws()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        Action act = () => sut.CalculateNextDueDate(Species.Dog, VaccineType.Rhd, DogBirth, Today);

        // Assert
        var ex = Assert.Throws<BusinessRuleException>(act);
        Assert.Contains("ГХВК", ex.Message);
    }

    /// <summary>
    /// UT-43. Стан щеплення за кількістю днів до наступної дати: −1 — протерміновано, 0 і 30 — незабаром (межі включно),
    /// 31 — актуально.
    /// </summary>
    [Theory]
    [InlineData(-1, VaccinationState.Overdue)]
    [InlineData(0, VaccinationState.DueSoon)]
    [InlineData(30, VaccinationState.DueSoon)]
    [InlineData(31, VaccinationState.Ok)]
    public async Task GetScheduleAsync_NextDueOffset_ReturnsExpectedState(int offsetDays, VaccinationState expected)
    {
        // Arrange
        var nextDue = Today.AddDays(offsetDays);
        _vaccinations.Setup(r => r.GetByPetAsync(RabbitId)).ReturnsAsync(new List<Vaccination>
        {
            Vaccination(RabbitId, VaccineType.Rhd, nextDue.AddDays(-180), nextDue)
        });
        var sut = CreateSut();

        // Act
        var result = await sut.GetScheduleAsync(RabbitId);

        // Assert
        Assert.Equal(expected, result.Single(i => i.Type == VaccineType.Rhd).State);
    }

    /// <summary>
    /// UT-44. Кролик без щеплень: у графіку лише ГХВК зі станом «Відсутнє» і без наступної дати; комплексної вакцини немає.
    /// </summary>
    [Fact]
    public async Task GetScheduleAsync_RabbitWithoutVaccinations_ReturnsOnlyRhdMissing()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.GetScheduleAsync(RabbitId);

        // Assert
        var types = result.Select(i => i.Type).ToList();
        Assert.NotEmpty(result);
        Assert.Contains(VaccineType.Rhd, types);
        Assert.DoesNotContain(VaccineType.Complex, types);
        var item = result.Single();
        Assert.Null(item.NextDueOn);
        Assert.Equal(VaccinationState.Missing, item.State);
    }

    /// <summary>
    /// UT-45. Щеплення від сказу сьогоднішньою датою (межа «не в майбутньому») зберігається один раз
    /// з обчисленою наступною датою через 365 днів.
    /// </summary>
    [Fact]
    public async Task RecordAsync_TodayDate_AddsVaccinationWithComputedNextDue()
    {
        // Arrange
        var sut = CreateSut();
        var expected = Today.AddDays(365);

        // Act
        var result = await sut.RecordAsync(PetId, VaccineType.Rabies, Today);

        // Assert
        Assert.NotNull(result);
        _vaccinations.Verify(r => r.AddAsync(It.Is<Vaccination>(v => v.NextDueOn == expected)), Times.Once);
    }

    /// <summary>
    /// UT-46. Дата щеплення завтра — VACCINE_DATE_IN_FUTURE, нічого не зберігається.
    /// </summary>
    [Fact]
    public async Task RecordAsync_TomorrowDate_ThrowsAndDoesNotSave()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.RecordAsync(PetId, VaccineType.Rabies, Today.AddDays(1));

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("VACCINE_DATE_IN_FUTURE", ex.Code);
        _vaccinations.Verify(r => r.AddAsync(It.IsAny<Vaccination>()), Times.Never);
    }

    // ---------- additional cases (UT-56+) ----------

    /// <summary>
    /// UT-70. Повідомлення про замалий вік містить мінімальний вік саме цієї вакцини:
    /// «Тварина надто молода для цього щеплення (мінімальний вік — 84 дн.).».
    /// </summary>
    [Fact]
    public void CalculateNextDueDate_RabiesTooYoung_MessageContainsMinimumAge()
    {
        // Arrange
        var sut = CreateSut();
        var birth = new DateOnly(2027, 1, 1);

        // Act
        Action act = () => sut.CalculateNextDueDate(Species.Cat, VaccineType.Rabies, birth, birth.AddDays(30));

        // Assert
        var ex = Assert.Throws<BusinessRuleException>(act);
        Assert.Equal("Тварина надто молода для цього щеплення (мінімальний вік — 84 дн.).", ex.Message);
    }

    /// <summary>
    /// UT-71. Запис щеплення для неіснуючої тварини: NotFoundException «Тварину не знайдено.», нічого не зберігається.
    /// </summary>
    [Fact]
    public async Task RecordAsync_UnknownPet_ThrowsNotFoundAndDoesNotSave()
    {
        // Arrange
        _pets.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Pet?)null);
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.RecordAsync(99, VaccineType.Rabies, Today);

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Тварину не знайдено.", ex.Message);
        _vaccinations.Verify(r => r.AddAsync(It.IsAny<Vaccination>()), Times.Never);
    }

    /// <summary>
    /// UT-72. Розрахунок у RecordAsync використовує вид і дату народження тварини з репозиторію:
    /// якщо тварина — кролик, щеплення від сказу відхиляється (VACCINE_NOT_APPLICABLE) і не зберігається.
    /// </summary>
    [Fact]
    public async Task RecordAsync_RabiesForRabbit_ThrowsNotApplicable()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.RecordAsync(RabbitId, VaccineType.Rabies, Today);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("VACCINE_NOT_APPLICABLE", ex.Code);
        Assert.Equal("Щеплення «Сказ» не застосовується для виду «Кролик».", ex.Message);
        _vaccinations.Verify(r => r.AddAsync(It.IsAny<Vaccination>()), Times.Never);
    }

    /// <summary>
    /// UT-73. Графік собаки бере останнє щеплення кожного типу: старе протерміноване щеплення від сказу
    /// перекривається новішим (стан «Актуально»), а комплексна вакцина без записів — «Відсутнє»; порядок — за enum.
    /// </summary>
    [Fact]
    public async Task GetScheduleAsync_SeveralRabiesShots_UsesLatestAndListsMissingComplex()
    {
        // Arrange
        var latest = Vaccination(PetId, VaccineType.Rabies, new DateOnly(2026, 6, 1), new DateOnly(2027, 6, 1));
        _vaccinations.Setup(r => r.GetByPetAsync(PetId)).ReturnsAsync(new List<Vaccination>
        {
            latest,
            Vaccination(PetId, VaccineType.Rabies, new DateOnly(2025, 6, 1), new DateOnly(2026, 6, 1))
        });
        var sut = CreateSut();

        // Act
        var result = await sut.GetScheduleAsync(PetId);

        // Assert
        Assert.Equal(new[] { VaccineType.Rabies, VaccineType.Complex }, result.Select(i => i.Type).ToArray());
        Assert.Equal(latest.VaccinatedOn, result[0].LastVaccinatedOn);
        Assert.Equal(VaccinationState.Ok, result[0].State);
        Assert.Equal(VaccinationState.Missing, result[1].State);
    }

    /// <summary>
    /// UT-74. Лічильник прострочених рахує пари (тварина, тип) лише за останнім щепленням: старе протерміноване,
    /// перекрите новим, не враховується; протерміновані комплексна (собака) і ГХВК (кролик) — так, разом 2.
    /// Репозиторій тварин при цьому не використовується.
    /// </summary>
    [Fact]
    public async Task CountOverdueAsync_OldOverdueSupersededByNewShot_CountsOnlyLatestPerPair()
    {
        // Arrange
        _vaccinations.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Vaccination>
        {
            Vaccination(PetId, VaccineType.Rabies, new DateOnly(2025, 1, 10), new DateOnly(2026, 1, 10)),
            Vaccination(PetId, VaccineType.Rabies, new DateOnly(2026, 12, 1), new DateOnly(2027, 12, 1)),
            Vaccination(PetId, VaccineType.Complex, new DateOnly(2026, 2, 28), new DateOnly(2027, 2, 28)),
            Vaccination(RabbitId, VaccineType.Rhd, new DateOnly(2026, 7, 5), new DateOnly(2027, 1, 1))
        });
        var sut = CreateSut();

        // Act
        var result = await sut.CountOverdueAsync();

        // Assert
        Assert.Equal(2, result);
        _pets.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }
}
