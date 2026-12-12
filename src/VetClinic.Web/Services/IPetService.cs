using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public interface IPetService
{
    Task<Pet> GetByIdAsync(int id);
    Task<IReadOnlyList<Pet>> SearchAsync(string? term, Species? species);
    Task<IReadOnlyList<Pet>> GetByOwnerAsync(int ownerId);
    Task<Pet> CreateAsync(Pet pet);
    Task<Pet> UpdateAsync(Pet pet);
    Task DeleteAsync(int id);
}
