using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public interface IVaccinationRepository
{
    Task<IReadOnlyList<Vaccination>> GetByPetAsync(int petId);
    Task<IReadOnlyList<Vaccination>> GetAllAsync();
    Task AddAsync(Vaccination v);
}
