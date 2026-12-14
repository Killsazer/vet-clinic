using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services.Exceptions;

namespace VetClinic.Web.Services;

public class PetService : IPetService
{
    private readonly IPetRepository _pets;
    private readonly IOwnerRepository _owners;
    private readonly IAppointmentRepository _appointments;
    private readonly TimeProvider _time;

    public PetService(IPetRepository pets, IOwnerRepository owners, IAppointmentRepository appointments,
        TimeProvider time)
    {
        _pets = pets;
        _owners = owners;
        _appointments = appointments;
        _time = time;
    }

    public async Task<Pet> GetByIdAsync(int id) =>
        await _pets.GetByIdAsync(id) ?? throw new NotFoundException(Messages.PetNotFound);

    public Task<IReadOnlyList<Pet>> SearchAsync(string? term, Species? species) => _pets.SearchAsync(term, species);

    public Task<IReadOnlyList<Pet>> GetByOwnerAsync(int ownerId) => _pets.GetByOwnerAsync(ownerId);

    public async Task<Pet> CreateAsync(Pet pet)
    {
        ValidateBirthDate(pet.BirthDate);
        await EnsureOwnerExistsAsync(pet.OwnerId);
        await _pets.AddAsync(pet);
        return pet;
    }

    public async Task<Pet> UpdateAsync(Pet pet)
    {
        ValidateBirthDate(pet.BirthDate);

        var stored = await _pets.GetByIdAsync(pet.Id) ?? throw new NotFoundException(Messages.PetNotFound);
        await EnsureOwnerExistsAsync(pet.OwnerId);
        stored.Name = pet.Name;
        stored.Species = pet.Species;
        stored.BirthDate = pet.BirthDate;
        stored.WeightKg = pet.WeightKg;
        stored.OwnerId = pet.OwnerId;
        await _pets.UpdateAsync(stored);
        return stored;
    }

    public async Task DeleteAsync(int id)
    {
        var pet = await _pets.GetByIdAsync(id) ?? throw new NotFoundException(Messages.PetNotFound);

        // completed visits count towards the owner's loyalty discount, so the history must stay
        var appointments = await _appointments.GetByPetAsync(id);
        if (appointments.Count > 0)
        {
            throw new BusinessRuleException("PET_HAS_APPOINTMENTS",
                "Неможливо видалити тварину, яка має записи на прийом.");
        }

        await _pets.DeleteAsync(pet);
    }

    private async Task EnsureOwnerExistsAsync(int ownerId)
    {
        if (await _owners.GetByIdAsync(ownerId) is null)
        {
            throw new NotFoundException(Messages.OwnerNotFound);
        }
    }

    private void ValidateBirthDate(DateOnly birthDate)
    {
        var today = _time.GetClinicToday();

        if (birthDate > today)
        {
            throw new BusinessRuleException("PET_BIRTHDATE_FUTURE", "Дата народження не може бути в майбутньому.");
        }

        if (birthDate < today.AddYears(-ClinicRules.MaxPetAgeYears))
        {
            throw new BusinessRuleException("PET_BIRTHDATE_TOO_OLD",
                $"Дата народження не може бути давнішою ніж {ClinicRules.MaxPetAgeYears} років.");
        }
    }
}
