using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Repositories;

public class EfAppointmentRepository : IAppointmentRepository
{
    private readonly VetClinicDbContext _db;

    public EfAppointmentRepository(VetClinicDbContext db) => _db = db;

    private IQueryable<Appointment> WithDetails() =>
        _db.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian);

    public Task<Appointment?> GetByIdAsync(int id) =>
        WithDetails().FirstOrDefaultAsync(a => a.Id == id);

    public async Task<IReadOnlyList<Appointment>> GetForVeterinarianOnDateAsync(int vetId, DateOnly date)
    {
        var from = date.ToDateTime(TimeOnly.MinValue);
        var to = from.AddDays(1);
        return await WithDetails().AsNoTracking()
            .Where(a => a.VeterinarianId == vetId && a.StartTime >= from && a.StartTime < to)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Appointment>> GetByPetAsync(int petId) =>
        await _db.Appointments.AsNoTracking()
            .Include(a => a.Veterinarian)
            .Where(a => a.PetId == petId)
            .OrderBy(a => a.StartTime)
            .ToListAsync();

    public async Task<IReadOnlyList<Appointment>> SearchAsync(AppointmentStatus? status, int? vetId, DateOnly? date)
    {
        var query = WithDetails().AsNoTracking();
        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (vetId.HasValue)
        {
            query = query.Where(a => a.VeterinarianId == vetId.Value);
        }

        if (date.HasValue)
        {
            var from = date.Value.ToDateTime(TimeOnly.MinValue);
            var to = from.AddDays(1);
            query = query.Where(a => a.StartTime >= from && a.StartTime < to);
        }

        return await query.OrderBy(a => a.StartTime).ToListAsync();
    }

    public Task<int> CountCompletedForOwnerAsync(int ownerId) =>
        _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Completed && a.Pet!.OwnerId == ownerId);

    public async Task AddAsync(Appointment a)
    {
        _db.Appointments.Add(a);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Appointment a)
    {
        if (_db.Entry(a).State == EntityState.Detached)
        {
            _db.Appointments.Update(a);
        }

        await _db.SaveChangesAsync();
    }
}
