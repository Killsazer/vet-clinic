using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services.Exceptions;

namespace VetClinic.Web.Services;

public class DosageService : IDosageService
{
    private readonly IMedicationRepository _medications;

    public DosageService(IMedicationRepository medications) => _medications = medications;

    public async Task<DoseResult> CalculateDoseAsync(int medicationId, decimal weightKg, Species species)
    {
        if (weightKg < ClinicRules.MinWeightKg || weightKg > ClinicRules.MaxWeightKg)
        {
            throw new BusinessRuleException("DOSE_WEIGHT_OUT_OF_RANGE", WeightMessages.OutOfRange);
        }

        var medication = await _medications.GetByIdAsync(medicationId)
                         ?? throw new NotFoundException(Messages.MedicationNotFound);

        if (!medication.IsAllowedFor(species))
        {
            throw new BusinessRuleException("MEDICATION_SPECIES_NOT_ALLOWED",
                $"Препарат «{medication.Name}» не призначений для виду «{UkLabels.Of(species)}».");
        }

        var raw = Math.Round(weightKg * medication.MgPerKg, 2, MidpointRounding.AwayFromZero);

        if (raw < medication.MinDoseMg)
        {
            return new DoseResult(medication.Name, raw, medication.MinDoseMg, AdjustedToMin: true, AdjustedToMax: false);
        }

        if (raw > medication.MaxDoseMg)
        {
            return new DoseResult(medication.Name, raw, medication.MaxDoseMg, AdjustedToMin: false, AdjustedToMax: true);
        }

        return new DoseResult(medication.Name, raw, raw, AdjustedToMin: false, AdjustedToMax: false);
    }

    public Task<IReadOnlyList<Medication>> GetMedicationsAsync() => _medications.GetAllAsync();
}
