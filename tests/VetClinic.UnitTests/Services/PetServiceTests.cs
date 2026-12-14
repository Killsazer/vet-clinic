using Microsoft.Extensions.Time.Testing;
using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

/// <summary>
/// R3–R4 — тварини: допустима дата народження, заборона видалення тварини, яка має записи на прийом.
/// </summary>
public class PetServiceTests
{
    private readonly Mock<IPetRepository> _pets = new();
    private readonly Mock<IOwnerRepository> _owners = new();
    private readonly Mock<IAppointmentRepository> _appointments = new();
    private readonly FakeTimeProvider _time = CreateClock();

    public PetServiceTests()
    {
        _pets.Setup(r => r.GetByIdAsync(PetId)).ReturnsAsync(Dog());
        _owners.Setup(r => r.GetByIdAsync(It.IsAny<int>())).ReturnsAsync((int id) => new Owner { Id = id });
        _appointments.Setup(r => r.GetByPetAsync(It.IsAny<int>())).ReturnsAsync(new List<Appointment>());
    }

    private PetService CreateSut() => new(_pets.Object, _owners.Object, _appointments.Object, _time);

    private static Pet NewPet(DateOnly birthDate)
    {
        var pet = Dog();
        pet.Id = 0;
        pet.BirthDate = birthDate;
        return pet;
    }

    /// <summary>
    /// UT-51. Межі дати народження включно: сьогоднішня дата (01.03.2027) і рівно 30 років тому (01.03.1997)
    /// дозволені — тварина додається один раз.
    /// </summary>
    [Theory]
    [InlineData("2027-03-01")]
    [InlineData("1997-03-01")]
    public async Task CreateAsync_BirthDateAtAllowedLimits_AddsPet(string birthDate)
    {
        // Arrange
        var sut = CreateSut();
        var pet = NewPet(DateOnly.FromDateTime(At(birthDate)));

        // Act
        await sut.CreateAsync(pet);

        // Assert
        _pets.Verify(r => r.AddAsync(It.IsAny<Pet>()), Times.Once);
    }

    /// <summary>
    /// UT-52. Дата народження за межами: завтра (02.03.2027) — PET_BIRTHDATE_FUTURE; на день давніше 30 років
    /// (28.02.1997) — PET_BIRTHDATE_TOO_OLD; тварина не додається.
    /// </summary>
    [Theory]
    [InlineData("2027-03-02", "PET_BIRTHDATE_FUTURE")]
    [InlineData("1997-02-28", "PET_BIRTHDATE_TOO_OLD")]
    public async Task CreateAsync_BirthDateOutOfRange_ThrowsAndDoesNotAdd(string birthDate, string expectedCode)
    {
        // Arrange
        var sut = CreateSut();
        var pet = NewPet(DateOnly.FromDateTime(At(birthDate)));

        // Act
        Func<Task> act = () => sut.CreateAsync(pet);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal(expectedCode, ex.Code);
        _pets.Verify(r => r.AddAsync(It.IsAny<Pet>()), Times.Never);
    }

    /// <summary>
    /// UT-53. Тварину із запланованим прийомом (поряд із завершеним) видалити не можна —
    /// «Неможливо видалити тварину, яка має записи на прийом.», видалення не виконується.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_PetWithScheduledAppointment_ThrowsAndDoesNotDelete()
    {
        // Arrange
        _appointments.Setup(r => r.GetByPetAsync(PetId)).ReturnsAsync(new List<Appointment>
        {
            Appointment(1, At("2027-03-02T10:00")),
            Appointment(2, At("2027-02-01T10:00"), AppointmentStatus.Completed)
        });
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.DeleteAsync(PetId);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("Неможливо видалити тварину, яка має записи на прийом.", ex.Message);
        _pets.Verify(r => r.DeleteAsync(It.IsAny<Pet>()), Times.Never);
    }

    /// <summary>
    /// UT-54. Тварина без жодного запису на прийом видаляється рівно один раз — саме той об'єкт,
    /// який повернув репозиторій.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_NoAppointments_DeletesOnce()
    {
        // Arrange
        var stored = Dog();
        _pets.Setup(r => r.GetByIdAsync(PetId)).ReturnsAsync(stored);
        var sut = CreateSut();

        // Act
        await sut.DeleteAsync(PetId);

        // Assert
        _pets.Verify(r => r.DeleteAsync(stored), Times.Once);
    }

    /// <summary>
    /// UT-101. Тварину лише із завершеним, скасованим або пропущеним прийомом теж не можна видалити:
    /// історія візитів зберігається (від неї залежить знижка постійного клієнта) — PET_HAS_APPOINTMENTS,
    /// видалення не виконується.
    /// </summary>
    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.NoShow)]
    public async Task DeleteAsync_OnlyFinishedAppointment_ThrowsAndDoesNotDelete(AppointmentStatus status)
    {
        // Arrange
        _appointments.Setup(r => r.GetByPetAsync(PetId)).ReturnsAsync(new List<Appointment>
        {
            Appointment(1, At("2027-02-01T10:00"), status)
        });
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.DeleteAsync(PetId);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("PET_HAS_APPOINTMENTS", ex.Code);
        _pets.Verify(r => r.DeleteAsync(It.IsAny<Pet>()), Times.Never);
    }

    // ---------- додаткові випадки (UT-56+) ----------

    /// <summary>
    /// UT-79. Запланований прийом у минулому теж блокує видалення (правило R4 — будь-який запис будь-якої дати).
    /// </summary>
    [Fact]
    public async Task DeleteAsync_ScheduledInPast_StillBlocksDeletion()
    {
        // Arrange
        _appointments.Setup(r => r.GetByPetAsync(PetId)).ReturnsAsync(new List<Appointment>
        {
            Appointment(1, At("2027-02-10T10:00"))
        });
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.DeleteAsync(PetId);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("PET_HAS_APPOINTMENTS", ex.Code);
        _pets.Verify(r => r.DeleteAsync(It.IsAny<Pet>()), Times.Never);
    }

    /// <summary>
    /// UT-80. Видалення неіснуючої тварини: NotFoundException «Тварину не знайдено.», прийоми не запитуються.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_UnknownPet_ThrowsNotFoundWithoutAppointmentQuery()
    {
        // Arrange
        _pets.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Pet?)null);
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.DeleteAsync(99);

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Тварину не знайдено.", ex.Message);
        _appointments.Verify(r => r.GetByPetAsync(It.IsAny<int>()), Times.Never);
    }

    /// <summary>
    /// UT-81. Редагування тварини копіює кличку, вид, дату народження, вагу і власника в збережений об'єкт
    /// (від чого далі залежать доза і графік щеплень) та оновлює його рівно один раз.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_ChangedAttributes_CopiedToStoredPet()
    {
        // Arrange
        var stored = Dog();
        _pets.Setup(r => r.GetByIdAsync(PetId)).ReturnsAsync(stored);
        var sut = CreateSut();
        var edited = new Pet
        {
            Id = PetId, Name = "Мурка", Species = Species.Cat,
            BirthDate = new DateOnly(2024, 1, 15), WeightKg = 4.5m, OwnerId = 41
        };

        // Act
        var result = await sut.UpdateAsync(edited);

        // Assert
        Assert.Same(stored, result);
        Assert.Equal("Мурка", stored.Name);
        Assert.Equal(Species.Cat, stored.Species);
        Assert.Equal(new DateOnly(2024, 1, 15), stored.BirthDate);
        Assert.Equal(4.5m, stored.WeightKg);
        Assert.Equal(41, stored.OwnerId);
        _pets.Verify(r => r.UpdateAsync(It.Is<Pet>(p => p.Id == PetId && p.Species == Species.Cat)), Times.Once);
    }

    /// <summary>
    /// UT-82. Редагування з датою народження в майбутньому відхиляється ще до звернення до репозиторію:
    /// PET_BIRTHDATE_FUTURE, GetByIdAsync і UpdateAsync не викликаються.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_FutureBirthDate_ThrowsBeforeRepositoryLookup()
    {
        // Arrange
        var sut = CreateSut();
        var edited = Dog();
        edited.BirthDate = Today.AddDays(1);

        // Act
        Func<Task> act = () => sut.UpdateAsync(edited);

        // Assert
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(act);
        Assert.Equal("PET_BIRTHDATE_FUTURE", ex.Code);
        _pets.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
        _pets.Verify(r => r.UpdateAsync(It.IsAny<Pet>()), Times.Never);
    }

    /// <summary>
    /// UT-105. Створення тварини з неіснуючим власником (підроблений запит): NotFoundException
    /// «Власника не знайдено.», тварина не додається.
    /// </summary>
    [Fact]
    public async Task CreateAsync_UnknownOwner_ThrowsNotFoundAndDoesNotAdd()
    {
        // Arrange
        _owners.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Owner?)null);
        var sut = CreateSut();
        var pet = NewPet(new DateOnly(2024, 1, 15));
        pet.OwnerId = 99;

        // Act
        Func<Task> act = () => sut.CreateAsync(pet);

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Власника не знайдено.", ex.Message);
        _pets.Verify(r => r.AddAsync(It.IsAny<Pet>()), Times.Never);
    }

    /// <summary>
    /// UT-106. Перенесення тварини до неіснуючого власника під час редагування відхиляється
    /// «Власника не знайдено.», збережена тварина не змінюється і не оновлюється.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_UnknownOwner_ThrowsNotFoundAndKeepsStored()
    {
        // Arrange
        var stored = Dog();
        _pets.Setup(r => r.GetByIdAsync(PetId)).ReturnsAsync(stored);
        _owners.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Owner?)null);
        var sut = CreateSut();
        var edited = Dog();
        edited.OwnerId = 99;

        // Act
        Func<Task> act = () => sut.UpdateAsync(edited);

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Власника не знайдено.", ex.Message);
        Assert.Equal(OwnerId, stored.OwnerId);
        _pets.Verify(r => r.UpdateAsync(It.IsAny<Pet>()), Times.Never);
    }
}
