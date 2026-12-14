using Microsoft.Extensions.Time.Testing;
using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

/// <summary>
/// Дашборд: лічильники прийомів на сьогодні, власників, тварин і прострочених щеплень,
/// список найближчих прийомів.
/// </summary>
public class DashboardServiceTests
{
    private readonly Mock<IOwnerRepository> _owners = new();
    private readonly Mock<IPetRepository> _pets = new();
    private readonly Mock<IAppointmentRepository> _appointments = new();
    private readonly Mock<IVaccinationService> _vaccinations = new();
    private readonly FakeTimeProvider _time = CreateClock();

    public DashboardServiceTests()
    {
        _owners.Setup(r => r.SearchAsync(null)).ReturnsAsync(new List<Owner>());
        _pets.Setup(r => r.SearchAsync(null, null)).ReturnsAsync(new List<Pet>());
        _appointments.Setup(r => r.SearchAsync(It.IsAny<AppointmentStatus?>(), It.IsAny<int?>(), It.IsAny<DateOnly?>()))
            .ReturnsAsync(new List<Appointment>());
        _vaccinations.Setup(v => v.CountOverdueAsync()).ReturnsAsync(0);
    }

    private DashboardService CreateSut() =>
        new(_owners.Object, _pets.Object, _appointments.Object, _vaccinations.Object, _time);

    /// <summary>
    /// UT-108. Лічильники: прийоми на сьогодні — кількість запланованих записів саме за сьогоднішню дату
    /// (01.03.2027), власники й тварини — розміри списків репозиторіїв, прострочені щеплення — значення
    /// сервісу щеплень.
    /// </summary>
    [Fact]
    public async Task GetAsync_SeedLikeData_ReturnsCounters()
    {
        // Arrange
        _appointments.Setup(r => r.SearchAsync(AppointmentStatus.Scheduled, null, Today)).ReturnsAsync(new List<Appointment>
        {
            Appointment(1, At("2027-03-01T09:30")),
            Appointment(2, At("2027-03-01T10:00"))
        });
        _owners.Setup(r => r.SearchAsync(null)).ReturnsAsync(new List<Owner> { new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 } });
        _pets.Setup(r => r.SearchAsync(null, null)).ReturnsAsync(new List<Pet> { Dog(), Rabbit() });
        _vaccinations.Setup(v => v.CountOverdueAsync()).ReturnsAsync(2);
        var sut = CreateSut();

        // Act
        var result = await sut.GetAsync();

        // Assert
        Assert.Equal(2, result.TodayAppointments);
        Assert.Equal(3, result.Owners);
        Assert.Equal(2, result.Pets);
        Assert.Equal(2, result.OverdueVaccinations);
        _appointments.Verify(r => r.SearchAsync(AppointmentStatus.Scheduled, null,
            It.Is<DateOnly?>(d => d == Today)), Times.Once);
        _vaccinations.Verify(v => v.CountOverdueAsync(), Times.Once);
    }

    /// <summary>
    /// UT-109. Найближчі прийоми: із запланованих беруться лише ті, що починаються не раніше поточного моменту,
    /// упорядковані за часом, і не більше 5.
    /// </summary>
    [Fact]
    public async Task GetAsync_ManyScheduled_ReturnsFiveNearestFutureSorted()
    {
        // Arrange
        _appointments.Setup(r => r.SearchAsync(AppointmentStatus.Scheduled, null, null)).ReturnsAsync(new List<Appointment>
        {
            Appointment(7, At("2027-03-09T10:00")),
            Appointment(1, At("2027-02-27T10:00")),
            Appointment(3, At("2027-03-02T10:00")),
            Appointment(2, At("2027-03-01T09:30")),
            Appointment(6, At("2027-03-05T10:00")),
            Appointment(4, At("2027-03-02T11:00")),
            Appointment(5, At("2027-03-04T10:00"))
        });
        var sut = CreateSut();

        // Act
        var result = await sut.GetAsync();

        // Assert
        Assert.Equal(new[] { 2, 3, 4, 5, 6 }, result.Upcoming.Select(a => a.Id).ToArray());
    }

    /// <summary>
    /// UT-110. Межа «поточний момент» для найближчих прийомів: запис рівно на 08:00 (зараз) показується,
    /// запис на 07:59 — уже ні.
    /// </summary>
    [Theory]
    [InlineData("2027-03-01T08:00", true)]
    [InlineData("2027-03-01T07:59", false)]
    public async Task GetAsync_AppointmentAroundNow_IncludedOnlyFromNow(string start, bool expected)
    {
        // Arrange
        _appointments.Setup(r => r.SearchAsync(AppointmentStatus.Scheduled, null, null))
            .ReturnsAsync(new List<Appointment> { Appointment(1, At(start)) });
        var sut = CreateSut();

        // Act
        var result = await sut.GetAsync();

        // Assert
        Assert.Equal(expected, result.Upcoming.Any(a => a.Id == 1));
    }

    /// <summary>
    /// UT-111. Порожня база: усі лічильники дорівнюють 0, список найближчих прийомів порожній, помилок немає.
    /// </summary>
    [Fact]
    public async Task GetAsync_NoData_ReturnsZerosAndEmptyUpcoming()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.GetAsync();

        // Assert
        Assert.Equal(0, result.TodayAppointments);
        Assert.Equal(0, result.Owners);
        Assert.Equal(0, result.Pets);
        Assert.Equal(0, result.OverdueVaccinations);
        Assert.Empty(result.Upcoming);
    }

    /// <summary>
    /// UT-112. Скасовані й завершені записи на сьогодні не потрапляють у лічильник: сервіс запитує в репозиторію
    /// лише записи зі статусом «Заплановано» і ніколи не запитує інші статуси.
    /// </summary>
    [Fact]
    public async Task GetAsync_CountsOnlyScheduledStatus()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        await sut.GetAsync();

        // Assert
        _appointments.Verify(r => r.SearchAsync(
            It.Is<AppointmentStatus?>(s => s != AppointmentStatus.Scheduled), It.IsAny<int?>(), It.IsAny<DateOnly?>()),
            Times.Never);
        _appointments.Verify(r => r.SearchAsync(AppointmentStatus.Scheduled, null, Today), Times.Once);
    }
}
