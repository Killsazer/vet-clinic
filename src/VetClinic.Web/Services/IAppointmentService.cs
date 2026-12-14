using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public interface IAppointmentService
{
    Task<Appointment> BookAsync(BookAppointmentRequest request);

    /// <summary>Scheduled appointments with StartTime after now, sorted by StartTime.</summary>
    Task<IReadOnlyList<Appointment>> GetActiveForPetAsync(int petId);

    Task<Appointment> CancelAsync(int appointmentId);
    Task<Appointment> CompleteAsync(int appointmentId);
    Task<Appointment> MarkNoShowAsync(int appointmentId);

    Task<DaySchedule> GetDayScheduleAsync(int vetId, DateOnly date);
    Task<IReadOnlyList<Veterinarian>> GetVeterinariansAsync();

    Task<Appointment> GetByIdAsync(int appointmentId);
    Task<IReadOnlyList<Appointment>> GetByPetAsync(int petId);
    Task<IReadOnlyList<Appointment>> SearchAsync(AppointmentStatus? status, int? vetId, DateOnly? date);
    Task<int> CountCompletedForOwnerAsync(int ownerId);

    /// <summary>Breakdown of FinalPrice for a completed appointment (uses stored CompletedVisitsBefore); null otherwise.</summary>
    PriceBreakdown? GetFinalBreakdown(Appointment appointment);
}
