using Microsoft.Extensions.Time.Testing;
using Moq;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services;
using static VetClinic.UnitTests.TestData.TestData;

namespace VetClinic.UnitTests.Services;

/// <summary>
/// Спільне налаштування тестів AppointmentService. Самі тести розділено за файлами:
/// бронювання (F1–F3), зміна статусів (F4) і розклад лікаря на день.
/// </summary>
public partial class AppointmentServiceTests
{
    private readonly Mock<IAppointmentRepository> _appointments = new();
    private readonly Mock<IPetRepository> _pets = new();
    private readonly Mock<IVeterinarianRepository> _vets = new();
    private readonly Mock<IPricingService> _pricing = new();
    private readonly FakeTimeProvider _time = CreateClock();

    public AppointmentServiceTests()
    {
        _pets.Setup(r => r.GetByIdAsync(PetId)).ReturnsAsync(Dog());
        _vets.Setup(r => r.GetByIdAsync(VetId)).ReturnsAsync(Vet());
        _appointments.Setup(r => r.GetByPetAsync(It.IsAny<int>()))
            .ReturnsAsync(new List<Appointment>());
        _appointments.Setup(r => r.GetForVeterinarianOnDateAsync(It.IsAny<int>(), It.IsAny<DateOnly>()))
            .ReturnsAsync(new List<Appointment>());
        _appointments.Setup(r => r.CountCompletedForOwnerAsync(It.IsAny<int>())).ReturnsAsync(0);
        _pricing.Setup(p => p.CalculatePrice(It.IsAny<AppointmentType>(), It.IsAny<int>(),
                It.IsAny<bool>(), It.IsAny<int>()))
            .Returns(new PriceBreakdown(500m, 0m, 0m, 500m, 0m, 500m));
    }

    private AppointmentService CreateSut() =>
        new(_appointments.Object, _pets.Object, _vets.Object, _pricing.Object, _time);

    private void SetupPetAppointments(params Appointment[] items) =>
        _appointments.Setup(r => r.GetByPetAsync(PetId)).ReturnsAsync(items.ToList());

    private void SetupVetDay(DateOnly date, params Appointment[] items) =>
        _appointments.Setup(r => r.GetForVeterinarianOnDateAsync(VetId, date)).ReturnsAsync(items.ToList());

    private void SetupAppointment(Appointment appointment) =>
        _appointments.Setup(r => r.GetByIdAsync(appointment.Id)).ReturnsAsync(appointment);
}
