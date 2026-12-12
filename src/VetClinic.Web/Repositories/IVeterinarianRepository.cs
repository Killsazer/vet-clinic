using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public interface IVeterinarianRepository
{
    Task<Veterinarian?> GetByIdAsync(int id);
    Task<IReadOnlyList<Veterinarian>> GetAllAsync();
}
