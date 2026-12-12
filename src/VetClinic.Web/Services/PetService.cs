using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services.Exceptions;

namespace VetClinic.Web.Services;

public class PetService : IPetService
{
    private readonly IPetRepository _pets;
    private readonly IAppointmentRepository _appointments;
    private readonly TimeProvider _time;

    public PetService(IPetRepository pets, IAppointmentRepository appointments, TimeProvider time)
    {
        _pets = pets;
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
        await _pets.AddAsync(pet);
        return pet;
    }

    public async Task<Pet> UpdateAsync(Pet pet)
    {
        ValidateBirthDate(pet.BirthDate);

        var stored = await _pets.GetByIdAsync(pet.Id) ?? throw new NotFoundException(Messages.PetNotFound);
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

        var appointments = await _appointments.GetByPetAsync(id);
        if (appointments.Any(a => a.Status == AppointmentStatus.Scheduled))
        {
            throw new BusinessRuleException("PET_HAS_SCHEDULED",
                "Неможливо видалити тварину із запланованими прийомами.");
        }

        await _pets.DeleteAsync(pet);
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
