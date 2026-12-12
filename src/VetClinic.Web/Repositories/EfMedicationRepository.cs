using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public class EfMedicationRepository : IMedicationRepository
{
    private readonly VetClinicDbContext _db;

    public EfMedicationRepository(VetClinicDbContext db) => _db = db;

    public Task<Medication?> GetByIdAsync(int id) =>
        _db.Medications.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);

    public async Task<IReadOnlyList<Medication>> GetAllAsync() =>
        await _db.Medications.AsNoTracking().OrderBy(m => m.Id).ToListAsync();
}
