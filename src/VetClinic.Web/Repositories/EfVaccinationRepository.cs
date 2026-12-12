using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public class EfVaccinationRepository : IVaccinationRepository
{
    private readonly VetClinicDbContext _db;

    public EfVaccinationRepository(VetClinicDbContext db) => _db = db;

    public async Task<IReadOnlyList<Vaccination>> GetByPetAsync(int petId) =>
        await _db.Vaccinations.AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderBy(v => v.VaccinatedOn)
            .ToListAsync();

    public async Task<IReadOnlyList<Vaccination>> GetAllAsync() =>
        await _db.Vaccinations.AsNoTracking().Include(v => v.Pet).ToListAsync();

    public async Task AddAsync(Vaccination v)
    {
        _db.Vaccinations.Add(v);
        await _db.SaveChangesAsync();
    }
}
