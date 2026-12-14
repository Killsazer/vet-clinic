using Microsoft.Extensions.Time.Testing;
using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

/// <summary>
/// F7 — графік щеплень.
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

    private static DateOnly Day(string value) => DateOnly.FromDateTime(At(value));

    /// <summary>
    /// UT-39. Межа віку для комплексної вакцини: у віці 364 дні наступна дата — через 28 днів (серія),
    /// у віці 365 днів — через 365 днів (щорічна).
    /// </summary>
    [Theory]
    [InlineData("2022-05-31", "2022-06-28")] // вік 364 дні
    [InlineData("2022-06-01", "2023-06-01")] // вік 365 днів
    public void CalculateNextDueDate_ComplexAgeBoundary_ReturnsSeriesOrAnnualDate(string vaccinatedOn, string expected)
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = sut.CalculateNextDueDate(Species.Dog, VaccineType.Complex, DogBirth, Day(vaccinatedOn));

        // Assert
        Assert.Equal(Day(expected), result);
    }

    /// <summary>
    /// UT-40. На день молодша за мінімальний вік тварина (сказ 83, комплексна 41, ГХВК 69 днів)
    /// не може бути щеплена — код VACCINE_TOO_YOUNG.
    /// </summary>
    [Theory]
    [InlineData(Species.Dog, VaccineType.Rabies, "2026-08-23")]   // 83 дні
    [InlineData(Species.Cat, VaccineType.Complex, "2026-07-12")]  // 41 день
    [InlineData(Species.Rabbit, VaccineType.Rhd, "2026-08-09")]   // 69 днів
    public void CalculateNextDueDate_BelowMinimumAge_Throws(Species species, VaccineType type, string vaccinatedOn)
    {
        // Arrange
        var sut = CreateSut();
        var birth = new DateOnly(2026, 6, 1);

        // Act
        Action act = () => sut.CalculateNextDueDate(species, type, birth, Day(vaccinatedOn));

        // Assert
        var ex = Assert.Throws<BusinessRuleException>(act);
        Assert.Equal("VACCINE_TOO_YOUNG", ex.Code);
    }

    /// <summary>
    /// UT-41. Рівно мінімальний вік (сказ 84, комплексна 42, ГХВК 70 днів) дозволений; наступна дата —
    /// через 365, 28 і 180 днів відповідно.
    /// </summary>
    [Theory]
    [InlineData(Species.Dog, VaccineType.Rabies, "2026-08-24", "2027-08-24")]   // 84 дні, +365
    [InlineData(Species.Cat, VaccineType.Complex, "2026-07-13", "2026-08-10")]  // 42 дні, +28
    [InlineData(Species.Rabbit, VaccineType.Rhd, "2026-08-10", "2027-02-06")]   // 70 днів, +180
    public void CalculateNextDueDate_ExactlyMinimumAge_ReturnsDate(Species species, VaccineType type, string vaccinatedOn, string expected)
    {
        // Arrange
        var sut = CreateSut();
        var birth = new DateOnly(2026, 6, 1);

        // Act
        var result = sut.CalculateNextDueDate(species, type, birth, Day(vaccinatedOn));

        // Assert
        Assert.Equal(Day(expected), result);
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
            Vaccination(Rabbit(), VaccineType.Rhd, nextDue.AddDays(-180), nextDue)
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
        _vaccinations.Verify(r => r.AddAsync(It.Is<Vaccination>(v =>
            v.PetId == PetId && v.Type == VaccineType.Rabies &&
            v.VaccinatedOn == Today && v.NextDueOn == expected)), Times.Once);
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

    // ---------- додаткові випадки (UT-56+) ----------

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
        var latest = Vaccination(Dog(), VaccineType.Rabies, new DateOnly(2026, 6, 1), new DateOnly(2027, 6, 1));
        _vaccinations.Setup(r => r.GetByPetAsync(PetId)).ReturnsAsync(new List<Vaccination>
        {
            latest,
            Vaccination(Dog(), VaccineType.Rabies, new DateOnly(2025, 6, 1), new DateOnly(2026, 6, 1))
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
            Vaccination(Dog(), VaccineType.Rabies, new DateOnly(2025, 1, 10), new DateOnly(2026, 1, 10)),
            Vaccination(Dog(), VaccineType.Rabies, new DateOnly(2026, 12, 1), new DateOnly(2027, 12, 1)),
            Vaccination(Dog(), VaccineType.Complex, new DateOnly(2026, 2, 28), new DateOnly(2027, 2, 28)),
            Vaccination(Rabbit(), VaccineType.Rhd, new DateOnly(2026, 7, 5), new DateOnly(2027, 1, 1))
        });
        var sut = CreateSut();

        // Act
        var result = await sut.CountOverdueAsync();

        // Assert
        Assert.Equal(2, result);
        _pets.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// UT-90. Щеплення минулою датою (01.12.2026) зберігається саме з цією датою, а не сьогоднішньою;
    /// наступна дата комплексної вакцини для дорослої собаки — через 365 днів (01.12.2027), її ж повертає метод.
    /// </summary>
    [Fact]
    public async Task RecordAsync_PastDate_StoresGivenDateAndComputedNextDue()
    {
        // Arrange
        var sut = CreateSut();
        var vaccinatedOn = new DateOnly(2026, 12, 1);

        // Act
        var result = await sut.RecordAsync(PetId, VaccineType.Complex, vaccinatedOn);

        // Assert
        Assert.Equal(vaccinatedOn, result.VaccinatedOn);
        Assert.Equal(new DateOnly(2027, 12, 1), result.NextDueOn);
        _vaccinations.Verify(r => r.AddAsync(It.Is<Vaccination>(v =>
            v.PetId == PetId && v.Type == VaccineType.Complex && v.VaccinatedOn == vaccinatedOn)), Times.Once);
    }

    /// <summary>
    /// UT-91. Набір тварин із простроченими щепленнями визначається за останнім щепленням кожного типу:
    /// собака, у якої старе протерміноване щеплення перекрите новим, не потрапляє; кролик із протермінованим ГХВК — так.
    /// </summary>
    [Fact]
    public async Task GetPetIdsWithOverdueAsync_SupersededOverdue_ReturnsOnlyPetsOverdueByLatestShot()
    {
        // Arrange
        _vaccinations.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Vaccination>
        {
            Vaccination(Dog(), VaccineType.Rabies, new DateOnly(2025, 1, 10), new DateOnly(2026, 1, 10)),
            Vaccination(Dog(), VaccineType.Rabies, new DateOnly(2026, 12, 1), new DateOnly(2027, 12, 1)),
            Vaccination(Rabbit(), VaccineType.Rhd, new DateOnly(2026, 7, 5), new DateOnly(2027, 1, 1))
        });
        var sut = CreateSut();

        // Act
        var result = await sut.GetPetIdsWithOverdueAsync();

        // Assert
        Assert.Contains(RabbitId, result);
        Assert.DoesNotContain(PetId, result);
        Assert.Single(result);
    }

    /// <summary>
    /// UT-92. Пошук із фільтром «прострочені щеплення» лишає з результату репозиторію лише тварин із простроченим
    /// щепленням; щеплення читаються одним загальним запитом (не менше одного і не більше двох звернень, а не по одному на тварину).
    /// </summary>
    [Fact]
    public async Task SearchPetsAsync_OverdueOnly_FiltersRepositoryResult()
    {
        // Arrange
        var dog = Dog();
        var rabbit = Rabbit();
        var cat = new Pet { Id = 52, Name = "Мурка", Species = Species.Cat, BirthDate = new DateOnly(2022, 5, 10), OwnerId = OwnerId };
        _pets.Setup(r => r.SearchAsync(null, null)).ReturnsAsync(new List<Pet> { dog, rabbit, cat });
        _vaccinations.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Vaccination>
        {
            Vaccination(Dog(), VaccineType.Rabies, new DateOnly(2026, 6, 1), new DateOnly(2027, 6, 1)),
            Vaccination(Rabbit(), VaccineType.Rhd, new DateOnly(2026, 9, 1), new DateOnly(2027, 2, 28))
        });
        var sut = CreateSut();

        // Act
        var result = await sut.SearchPetsAsync(null, null, overdueOnly: true);

        // Assert
        Assert.Equal(new[] { RabbitId }, result.Select(p => p.Id).ToArray());
        _vaccinations.Verify(r => r.GetAllAsync(), Times.AtLeastOnce);
        _vaccinations.Verify(r => r.GetAllAsync(), Times.AtMost(2));
        _vaccinations.Verify(r => r.GetByPetAsync(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// UT-93. Пошук без фільтра «прострочені» повертає результат репозиторію без змін (за терміном і видом),
    /// щеплення взагалі не читаються.
    /// </summary>
    [Fact]
    public async Task SearchPetsAsync_WithoutOverdueFilter_ReturnsRepositoryResultUnchanged()
    {
        // Arrange
        var found = new List<Pet> { Dog() };
        _pets.Setup(r => r.SearchAsync("Боб", Species.Dog)).ReturnsAsync(found);
        var sut = CreateSut();

        // Act
        var result = await sut.SearchPetsAsync("Боб", Species.Dog, overdueOnly: false);

        // Assert
        Assert.Equal(found, result);
        _pets.Verify(r => r.SearchAsync("Боб", Species.Dog), Times.Once);
        _vaccinations.Verify(r => r.GetAllAsync(), Times.Never);
    }

    /// <summary>
    /// UT-97. Після зміни виду тварини (кіт → кролик) старі щеплення від сказу і комплексне лишаються в історії,
    /// але для кролика вони не застосовуються і на картці не показуються, тому не рахуються як прострочені.
    /// Рахується лише протерміноване ГХВК іншого кролика — разом 1. Репозиторій тварин не викликається.
    /// </summary>
    [Fact]
    public async Task CountOverdueAsync_VaccinesNotApplicableAfterSpeciesChange_NotCounted()
    {
        // Arrange
        var formerCat = new Pet { Id = 52, Name = "Барсик", Species = Species.Rabbit, BirthDate = new DateOnly(2022, 4, 15), OwnerId = OwnerId };
        var rabbit = Rabbit();
        _vaccinations.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Vaccination>
        {
            Vaccination(formerCat, VaccineType.Rabies, new DateOnly(2026, 2, 20), new DateOnly(2027, 2, 20)),
            Vaccination(formerCat, VaccineType.Complex, new DateOnly(2026, 2, 1), new DateOnly(2027, 2, 1)),
            Vaccination(rabbit, VaccineType.Rhd, new DateOnly(2026, 9, 1), new DateOnly(2027, 2, 28))
        });
        var sut = CreateSut();

        // Act
        var result = await sut.CountOverdueAsync();

        // Assert
        Assert.Equal(1, result);
        _pets.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// UT-98. Фільтр «прострочені щеплення» не показує тварину, у якої протерміновані лише щеплення,
    /// що не підходять її поточному виду (кіт став кроликом): у результаті лише кролик із протермінованим ГХВК.
    /// </summary>
    [Fact]
    public async Task SearchPetsAsync_OverdueOnlyAfterSpeciesChange_SkipsPetWithInapplicableVaccines()
    {
        // Arrange
        var formerCat = new Pet { Id = 52, Name = "Барсик", Species = Species.Rabbit, BirthDate = new DateOnly(2022, 4, 15), OwnerId = OwnerId };
        var rabbit = Rabbit();
        _pets.Setup(r => r.SearchAsync(null, null)).ReturnsAsync(new List<Pet> { formerCat, rabbit });
        _vaccinations.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Vaccination>
        {
            Vaccination(formerCat, VaccineType.Rabies, new DateOnly(2026, 2, 20), new DateOnly(2027, 2, 20)),
            Vaccination(rabbit, VaccineType.Rhd, new DateOnly(2026, 9, 1), new DateOnly(2027, 2, 28))
        });
        var sut = CreateSut();

        // Act
        var result = await sut.SearchPetsAsync(null, null, overdueOnly: true);

        // Assert
        Assert.Equal(new[] { RabbitId }, result.Select(p => p.Id).ToArray());
        Assert.DoesNotContain(result, p => p.Id == formerCat.Id);
    }

    /// <summary>
    /// UT-107. Контракт репозиторію: щеплення завантажуються разом із твариною. Якщо тварину не завантажено,
    /// сервіс не може перевірити, чи щеплення застосовне до її виду, і явно повідомляє про порушення контракту
    /// (InvalidOperationException), а не рахує такі щеплення мовчки.
    /// </summary>
    [Fact]
    public async Task CountOverdueAsync_VaccinationLoadedWithoutPet_ThrowsInvalidOperation()
    {
        // Arrange
        var withoutPet = Vaccination(Dog(), VaccineType.Rabies, new DateOnly(2025, 6, 1), new DateOnly(2026, 6, 1));
        withoutPet.Pet = null;
        _vaccinations.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Vaccination> { withoutPet });
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CountOverdueAsync();

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
    }
}
