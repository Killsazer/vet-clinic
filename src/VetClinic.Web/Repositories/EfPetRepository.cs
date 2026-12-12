using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public class EfPetRepository : IPetRepository
{
    private readonly VetClinicDbContext _db;

    public EfPetRepository(VetClinicDbContext db) => _db = db;

    public Task<Pet?> GetByIdAsync(int id) =>
        _db.Pets.Include(p => p.Owner).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<Pet>> SearchAsync(string? term, Species? species)
    {
        var query = _db.Pets.AsNoTracking().Include(p => p.Owner).AsQueryable();
        if (species.HasValue)
        {
            query = query.Where(p => p.Species == species.Value);
        }

        var pets = await query.ToListAsync();
        var needle = term?.Trim();

        return pets
            .Where(p => string.IsNullOrEmpty(needle)
                        || p.Name.Contains(needle, StringComparison.OrdinalIgnoreCase)
                        || (p.Owner != null && p.Owner.FullName.Contains(needle, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(p => p.Name, StringComparer.Create(UkFormat.Culture, ignoreCase: true))
            .ToList();
    }

    public async Task<IReadOnlyList<Pet>> GetByOwnerAsync(int ownerId) =>
        await _db.Pets.AsNoTracking().Where(p => p.OwnerId == ownerId).OrderBy(p => p.Id).ToListAsync();

    public async Task AddAsync(Pet p)
    {
        _db.Pets.Add(p);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Pet p)
    {
        if (_db.Entry(p).State == EntityState.Detached)
        {
            _db.Pets.Update(p);
        }

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Pet p)
    {
        _db.Pets.Remove(p);
        await _db.SaveChangesAsync();
    }
}
