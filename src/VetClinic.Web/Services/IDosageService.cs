using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public interface IDosageService
{
    Task<DoseResult> CalculateDoseAsync(int medicationId, decimal weightKg, Species species);
    Task<IReadOnlyList<Medication>> GetMedicationsAsync();
}
