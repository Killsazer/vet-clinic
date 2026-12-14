using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services.Exceptions;

namespace VetClinic.Web.Services;

public class VaccinationService : IVaccinationService
{
    private sealed record VaccineRule(VaccineType Type, Species[] Species, int MinAgeDays);

    private static readonly VaccineRule[] Rules =
    [
        new(VaccineType.Rabies, [Species.Dog, Species.Cat], ClinicRules.RabiesMinAgeDays),
        new(VaccineType.Complex, [Species.Dog, Species.Cat], ClinicRules.ComplexMinAgeDays),
        new(VaccineType.Rhd, [Species.Rabbit], ClinicRules.RhdMinAgeDays)
    ];

    private readonly IVaccinationRepository _vaccinations;
    private readonly IPetRepository _pets;
    private readonly TimeProvider _time;

    public VaccinationService(IVaccinationRepository vaccinations, IPetRepository pets, TimeProvider time)
    {
        _vaccinations = vaccinations;
        _pets = pets;
        _time = time;
    }

    public DateOnly CalculateNextDueDate(Species species, VaccineType type, DateOnly birthDate, DateOnly vaccinatedOn)
    {
        var rule = Rules.FirstOrDefault(r => r.Type == type);
        if (rule is null || !rule.Species.Contains(species))
        {
            throw new BusinessRuleException("VACCINE_NOT_APPLICABLE",
                $"Щеплення «{UkLabels.Of(type)}» не застосовується для виду «{UkLabels.Of(species)}».");
        }

        var ageDays = vaccinatedOn.DayNumber - birthDate.DayNumber;
        if (ageDays < rule.MinAgeDays)
        {
            throw new BusinessRuleException("VACCINE_TOO_YOUNG",
                $"Тварина надто молода для цього щеплення (мінімальний вік — {rule.MinAgeDays} дн.).");
        }

        var interval = type switch
        {
            VaccineType.Rabies => ClinicRules.RabiesIntervalDays,
            VaccineType.Complex => ageDays < ClinicRules.ComplexAdultAgeDays
                ? ClinicRules.ComplexSeriesIntervalDays
                : ClinicRules.ComplexAnnualIntervalDays,
            _ => ClinicRules.RhdIntervalDays
        };

        return vaccinatedOn.AddDays(interval);
    }

    public async Task<Vaccination> RecordAsync(int petId, VaccineType type, DateOnly vaccinatedOn)
    {
        var pet = await _pets.GetByIdAsync(petId) ?? throw new NotFoundException(Messages.PetNotFound);

        if (vaccinatedOn > _time.GetClinicToday())
        {
            throw new BusinessRuleException("VACCINE_DATE_IN_FUTURE", "Дата щеплення не може бути в майбутньому.");
        }

        var nextDue = CalculateNextDueDate(pet.Species, type, pet.BirthDate, vaccinatedOn);

        var vaccination = new Vaccination
        {
            PetId = petId,
            Type = type,
            VaccinatedOn = vaccinatedOn,
            NextDueOn = nextDue
        };

        await _vaccinations.AddAsync(vaccination);
        return vaccination;
    }

    public async Task<IReadOnlyList<VaccinationStatusItem>> GetScheduleAsync(int petId)
    {
        var pet = await _pets.GetByIdAsync(petId) ?? throw new NotFoundException(Messages.PetNotFound);
        var today = _time.GetClinicToday();
        var history = await _vaccinations.GetByPetAsync(petId);

        var result = new List<VaccinationStatusItem>();
        foreach (var type in GetApplicableTypes(pet.Species))
        {
            var last = history
                .Where(v => v.Type == type)
                .OrderByDescending(v => v.VaccinatedOn)
                .FirstOrDefault();

            result.Add(last is null
                ? new VaccinationStatusItem(type, null, null, VaccinationState.Missing)
                : new VaccinationStatusItem(type, last.VaccinatedOn, last.NextDueOn, StateOf(last.NextDueOn, today)));
        }

        return result;
    }

    public async Task<int> CountOverdueAsync() => (await GetOverduePairsAsync()).Count;

    public async Task<IReadOnlySet<int>> GetPetIdsWithOverdueAsync() =>
        (await GetOverduePairsAsync()).Select(p => p.PetId).ToHashSet();

    public async Task<IReadOnlyList<Pet>> SearchPetsAsync(string? term, Species? species, bool overdueOnly)
    {
        var pets = await _pets.SearchAsync(term, species);
        if (!overdueOnly)
        {
            return pets;
        }

        var overdueIds = await GetPetIdsWithOverdueAsync();
        return pets.Where(p => overdueIds.Contains(p.Id)).ToList();
    }

    public IReadOnlyList<VaccineType> GetApplicableTypes(Species species) =>
        Rules.Where(r => r.Species.Contains(species))
            .Select(r => r.Type)
            .OrderBy(t => (int)t)
            .ToList();

    private async Task<List<(int PetId, VaccineType Type)>> GetOverduePairsAsync()
    {
        var today = _time.GetClinicToday();
        var all = await _vaccinations.GetAllAsync();

        // a pet's species may have changed since the shot; vaccines that no longer apply are not shown
        // on the card and must not be counted either
        return all
            .Where(v => IsApplicable(v.Type, PetOf(v).Species))
            .GroupBy(v => (v.PetId, v.Type))
            .Select(g => g.OrderByDescending(v => v.VaccinatedOn).First())
            .Where(v => StateOf(v.NextDueOn, today) == VaccinationState.Overdue)
            .Select(v => (v.PetId, v.Type))
            .ToList();
    }

    private static Pet PetOf(Vaccination v) =>
        v.Pet ?? throw new InvalidOperationException("Vaccinations must be loaded together with their pet.");

    private static bool IsApplicable(VaccineType type, Species species) =>
        Rules.Any(r => r.Type == type && r.Species.Contains(species));

    private static VaccinationState StateOf(DateOnly nextDue, DateOnly today)
    {
        var days = nextDue.DayNumber - today.DayNumber;
        if (days < 0)
        {
            return VaccinationState.Overdue;
        }

        return days <= ClinicRules.DueSoonDays ? VaccinationState.DueSoon : VaccinationState.Ok;
    }
}
