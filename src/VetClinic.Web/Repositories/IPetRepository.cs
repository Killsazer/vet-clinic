using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public interface IPetRepository
{
    /// <summary>Pet with owner.</summary>
    Task<Pet?> GetByIdAsync(int id);

    /// <summary>Term matches Name or Owner.FullName (case-insensitive).</summary>
    Task<IReadOnlyList<Pet>> SearchAsync(string? term, Species? species);

    Task<IReadOnlyList<Pet>> GetByOwnerAsync(int ownerId);

    Task AddAsync(Pet p);
    Task UpdateAsync(Pet p);
    Task DeleteAsync(Pet p);
}
