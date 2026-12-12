using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;

namespace VetClinic.Web.Services;

public class DashboardService : IDashboardService
{
    private const int UpcomingCount = 5;

    private readonly IOwnerRepository _owners;
    private readonly IPetRepository _pets;
    private readonly IAppointmentRepository _appointments;
    private readonly IVaccinationService _vaccinations;
    private readonly TimeProvider _time;

    public DashboardService(IOwnerRepository owners, IPetRepository pets, IAppointmentRepository appointments,
        IVaccinationService vaccinations, TimeProvider time)
    {
        _owners = owners;
        _pets = pets;
        _appointments = appointments;
        _vaccinations = vaccinations;
        _time = time;
    }

    public async Task<DashboardData> GetAsync()
    {
        var now = _time.GetClinicNow();
        var today = DateOnly.FromDateTime(now);

        var todayScheduled = await _appointments.SearchAsync(AppointmentStatus.Scheduled, null, today);
        var allScheduled = await _appointments.SearchAsync(AppointmentStatus.Scheduled, null, null);
        var owners = await _owners.SearchAsync(null);
        var pets = await _pets.SearchAsync(null, null);
        var overdue = await _vaccinations.CountOverdueAsync();

        var upcoming = allScheduled
            .Where(a => a.StartTime >= now)
            .OrderBy(a => a.StartTime)
            .Take(UpcomingCount)
            .ToList();

        return new DashboardData(todayScheduled.Count, owners.Count, pets.Count, overdue, upcoming);
    }
}
