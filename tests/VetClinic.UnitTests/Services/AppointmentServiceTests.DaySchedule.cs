using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Services.Exceptions;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

public partial class AppointmentServiceTests
{
    /// <summary>
    /// UT-49. Розклад на неробочий день лікаря (субота 06.03.2027): IsWorkingDay = false, список записів порожній,
    /// записи дня з репозиторію не запитуються.
    /// </summary>
    [Fact]
    public async Task GetDayScheduleAsync_VetDayOff_ReturnsEmptySchedule()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.GetDayScheduleAsync(VetId, new DateOnly(2027, 3, 6));

        // Assert
        Assert.Empty(result.Appointments);
        Assert.False(result.IsWorkingDay);
        Assert.Equal(0, result.WorkingMinutes);
        _appointments.Verify(r => r.GetForVeterinarianOnDateAsync(It.IsAny<int>(), It.IsAny<DateOnly>()), Times.Never);
    }

    /// <summary>
    /// UT-50. Завантаженість робочого дня рахує лише заплановані й завершені записи (30 + 60 = 90 хв, скасований не враховується),
    /// робочий час 09:00–17:00 = 480 хв.
    /// </summary>
    [Fact]
    public async Task GetDayScheduleAsync_WorkingDay_SumsActiveMinutesOnly()
    {
        // Arrange
        SetupVetDay(DefaultDate,
            Appointment(301, OnDefaultDate(9), AppointmentStatus.Scheduled, 30),
            Appointment(302, OnDefaultDate(10), AppointmentStatus.Completed, 60),
            Appointment(303, OnDefaultDate(12), AppointmentStatus.Cancelled, 30));
        var sut = CreateSut();

        // Act
        var result = await sut.GetDayScheduleAsync(VetId, DefaultDate);

        // Assert
        Assert.Equal(90, result.BookedMinutes);
        Assert.Equal(480, result.WorkingMinutes);
    }

    /// <summary>
    /// UT-64. Розклад робочого дня повертає всі записи дня (усіх статусів), відсортовані за часом початку,
    /// незалежно від порядку, у якому їх віддав репозиторій.
    /// </summary>
    [Fact]
    public async Task GetDayScheduleAsync_UnsortedRepositoryData_ReturnsAllSortedByStart()
    {
        // Arrange
        SetupVetDay(DefaultDate,
            Appointment(303, OnDefaultDate(14), AppointmentStatus.NoShow),
            Appointment(301, OnDefaultDate(9)),
            Appointment(302, OnDefaultDate(11), AppointmentStatus.Cancelled));
        var sut = CreateSut();

        // Act
        var result = await sut.GetDayScheduleAsync(VetId, DefaultDate);

        // Assert
        Assert.True(result.IsWorkingDay);
        Assert.Equal(new[] { 301, 302, 303 }, result.Appointments.Select(a => a.Id).ToArray());
        Assert.Equal(30, result.BookedMinutes);
    }

    /// <summary>
    /// UT-65. Розклад неіснуючого лікаря: NotFoundException «Лікаря не знайдено.», записи дня не запитуються.
    /// </summary>
    [Fact]
    public async Task GetDayScheduleAsync_UnknownVet_ThrowsNotFound()
    {
        // Arrange
        _vets.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Veterinarian?)null);
        var sut = CreateSut();

        // Act
        Func<Task> act = () => sut.GetDayScheduleAsync(99, DefaultDate);

        // Assert
        var ex = await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal("Лікаря не знайдено.", ex.Message);
        _appointments.Verify(r => r.GetForVeterinarianOnDateAsync(It.IsAny<int>(), It.IsAny<DateOnly>()), Times.Never);
    }

    /// <summary>
    /// UT-102. Список лікарів для фільтрів і форми запису береться з репозиторію одним зверненням
    /// і повертається без змін.
    /// </summary>
    [Fact]
    public async Task GetVeterinariansAsync_ReturnsRepositoryList()
    {
        // Arrange
        var vets = new List<Veterinarian> { Vet(), Vet(OtherVetId) };
        _vets.Setup(r => r.GetAllAsync()).ReturnsAsync(vets);
        var sut = CreateSut();

        // Act
        var result = await sut.GetVeterinariansAsync();

        // Assert
        Assert.Same(vets, result);
        _vets.Verify(r => r.GetAllAsync(), Times.Once);
    }
}
