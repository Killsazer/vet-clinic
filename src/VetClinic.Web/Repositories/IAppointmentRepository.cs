using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public interface IAppointmentRepository
{
    /// <summary>Appointment with Pet (+Owner) and Veterinarian.</summary>
    Task<Appointment?> GetByIdAsync(int id);

    /// <summary>All statuses, with Pet and Owner.</summary>
    Task<IReadOnlyList<Appointment>> GetForVeterinarianOnDateAsync(int vetId, DateOnly date);

    /// <summary>All statuses.</summary>
    Task<IReadOnlyList<Appointment>> GetByPetAsync(int petId);

    Task<IReadOnlyList<Appointment>> SearchAsync(AppointmentStatus? status, int? vetId, DateOnly? date);

    /// <summary>Completed appointments across all pets of the owner.</summary>
    Task<int> CountCompletedForOwnerAsync(int ownerId);

    Task AddAsync(Appointment a);
    Task UpdateAsync(Appointment a);
}
