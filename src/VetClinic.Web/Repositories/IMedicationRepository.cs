using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public interface IMedicationRepository
{
    Task<Medication?> GetByIdAsync(int id);
    Task<IReadOnlyList<Medication>> GetAllAsync();
}
