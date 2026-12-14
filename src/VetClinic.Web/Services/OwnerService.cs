using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services.Exceptions;

namespace VetClinic.Web.Services;

public class OwnerService : IOwnerService
{
    private const string DuplicatePhoneMessage = "Власник з таким номером телефону вже існує.";

    private readonly IOwnerRepository _owners;

    public OwnerService(IOwnerRepository owners) => _owners = owners;

    public async Task<Owner> GetByIdAsync(int id) =>
        await _owners.GetByIdAsync(id) ?? throw new NotFoundException(Messages.OwnerNotFound);

    public Task<IReadOnlyList<Owner>> SearchAsync(string? term) => _owners.SearchAsync(term);

    public async Task<Owner> CreateAsync(Owner owner)
    {
        var existing = await _owners.GetByPhoneAsync(owner.Phone);
        if (existing is not null)
        {
            throw new BusinessRuleException("OWNER_PHONE_DUPLICATE", DuplicatePhoneMessage);
        }

        await SaveAsync(() => _owners.AddAsync(owner));
        return owner;
    }

    public async Task<Owner> UpdateAsync(Owner owner)
    {
        var stored = await _owners.GetByIdAsync(owner.Id) ?? throw new NotFoundException(Messages.OwnerNotFound);

        var samePhone = await _owners.GetByPhoneAsync(owner.Phone);
        if (samePhone is not null && samePhone.Id != owner.Id)
        {
            throw new BusinessRuleException("OWNER_PHONE_DUPLICATE", DuplicatePhoneMessage);
        }

        stored.FullName = owner.FullName;
        stored.Phone = owner.Phone;
        stored.Email = owner.Email;
        await SaveAsync(() => _owners.UpdateAsync(stored));
        return stored;
    }

    public async Task DeleteAsync(int id)
    {
        var owner = await _owners.GetByIdAsync(id) ?? throw new NotFoundException(Messages.OwnerNotFound);

        if (owner.Pets is { Count: > 0 })
        {
            throw new BusinessRuleException("OWNER_HAS_PETS",
                "Неможливо видалити власника, за яким закріплені тварини.");
        }

        await _owners.DeleteAsync(owner);
    }

    private static async Task SaveAsync(Func<Task> save)
    {
        try
        {
            await save();
        }
        catch (DuplicateValueException)
        {
            throw new BusinessRuleException("OWNER_PHONE_DUPLICATE", DuplicatePhoneMessage);
        }
    }
}
