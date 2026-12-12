using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public interface IVaccinationService
{
    DateOnly CalculateNextDueDate(Species species, VaccineType type, DateOnly birthDate, DateOnly vaccinatedOn);
    Task<Vaccination> RecordAsync(int petId, VaccineType type, DateOnly vaccinatedOn);
    Task<IReadOnlyList<VaccinationStatusItem>> GetScheduleAsync(int petId);
    Task<int> CountOverdueAsync();

    IReadOnlyList<VaccineType> GetApplicableTypes(Species species);
    Task<IReadOnlySet<int>> GetPetIdsWithOverdueAsync();
}
