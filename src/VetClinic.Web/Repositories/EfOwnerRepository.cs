using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public class EfOwnerRepository : IOwnerRepository
{
    private const int SqliteUniqueConstraint = 2067;

    private readonly VetClinicDbContext _db;

    public EfOwnerRepository(VetClinicDbContext db) => _db = db;

    public Task<Owner?> GetByIdAsync(int id) =>
        _db.Owners.Include(o => o.Pets).FirstOrDefaultAsync(o => o.Id == id);

    public async Task<IReadOnlyList<Owner>> SearchAsync(string? term)
    {
        var owners = await _db.Owners.AsNoTracking().Include(o => o.Pets).ToListAsync();
        var needle = term?.Trim();

        // SQLite lower()/LIKE are not case-insensitive for Cyrillic, so filter in memory.
        return owners
            .Where(o => string.IsNullOrEmpty(needle)
                        || o.FullName.Contains(needle, StringComparison.OrdinalIgnoreCase)
                        || o.Phone.Contains(needle, StringComparison.OrdinalIgnoreCase))
            .OrderBy(o => o.FullName, StringComparer.Create(UkFormat.Culture, ignoreCase: true))
            .ToList();
    }

    public Task<Owner?> GetByPhoneAsync(string phone) =>
        _db.Owners.AsNoTracking().FirstOrDefaultAsync(o => o.Phone == phone);

    public async Task AddAsync(Owner o)
    {
        _db.Owners.Add(o);
        await SaveAsync();
    }

    public async Task UpdateAsync(Owner o)
    {
        if (_db.Entry(o).State == EntityState.Detached)
        {
            _db.Owners.Update(o);
        }

        await SaveAsync();
    }

    public async Task DeleteAsync(Owner o)
    {
        _db.Owners.Remove(o);
        await _db.SaveChangesAsync();
    }

    // the phone check in the service and the insert are not atomic; the unique index is the last guard
    private async Task SaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraint })
        {
            throw new DuplicateValueException(ex);
        }
    }
}
