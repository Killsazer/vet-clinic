using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public interface IVaccinationRepository
{
    Task<IReadOnlyList<Vaccination>> GetByPetAsync(int petId);
    /// <summary>All vaccinations, each with its Pet loaded.</summary>
    Task<IReadOnlyList<Vaccination>> GetAllAsync();
    Task AddAsync(Vaccination v);
}
