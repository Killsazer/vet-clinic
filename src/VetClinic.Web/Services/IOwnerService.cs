using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public interface IOwnerService
{
    Task<Owner> GetByIdAsync(int id);
    Task<IReadOnlyList<Owner>> SearchAsync(string? term);
    Task<Owner> CreateAsync(Owner owner);
    Task<Owner> UpdateAsync(Owner owner);
    Task DeleteAsync(int id);
}
