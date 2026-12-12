using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public class EfVeterinarianRepository : IVeterinarianRepository
{
    private readonly VetClinicDbContext _db;

    public EfVeterinarianRepository(VetClinicDbContext db) => _db = db;

    public Task<Veterinarian?> GetByIdAsync(int id) =>
        _db.Veterinarians.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);

    public async Task<IReadOnlyList<Veterinarian>> GetAllAsync() =>
        await _db.Veterinarians.AsNoTracking().OrderBy(v => v.Id).ToListAsync();
}
