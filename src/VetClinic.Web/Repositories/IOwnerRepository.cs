using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public interface IOwnerRepository
{
    /// <summary>Owner with pets.</summary>
    Task<Owner?> GetByIdAsync(int id);

    /// <summary>Case-insensitive substring in FullName or Phone; empty term returns all. Sorted by FullName.</summary>
    Task<IReadOnlyList<Owner>> SearchAsync(string? term);

    Task<Owner?> GetByPhoneAsync(string phone);

    Task AddAsync(Owner o);
    Task UpdateAsync(Owner o);
    Task DeleteAsync(Owner o);
}
