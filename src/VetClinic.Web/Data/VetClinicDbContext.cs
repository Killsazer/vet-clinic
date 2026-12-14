using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Models;

namespace VetClinic.Web.Data;

public class VetClinicDbContext : DbContext
{
    public VetClinicDbContext(DbContextOptions<VetClinicDbContext> options) : base(options)
    {
    }

    public DbSet<Owner> Owners => Set<Owner>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Medication> Medications => Set<Medication>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Owner>(e =>
        {
            e.Property(o => o.FullName).HasMaxLength(100).IsRequired();
            e.Property(o => o.Phone).HasMaxLength(13).IsRequired();
            e.Property(o => o.Email).HasMaxLength(100);
            e.HasIndex(o => o.Phone).IsUnique();
        });

        modelBuilder.Entity<Pet>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(50).IsRequired();
            e.Property(p => p.WeightKg).HasConversion<double>();
            e.HasOne(p => p.Owner)
                .WithMany(o => o.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Veterinarian>(e =>
        {
            e.Property(v => v.FullName).HasMaxLength(100).IsRequired();
            e.Property(v => v.Specialization).HasMaxLength(60).IsRequired();
        });

        modelBuilder.Entity<Appointment>(e =>
        {
            e.Ignore(a => a.EndTime);
            e.Property(a => a.Notes).HasMaxLength(500);
            e.Property(a => a.EstimatedPrice).HasConversion<double>();
            e.Property(a => a.FinalPrice).HasConversion<double?>();
            e.HasIndex(a => new { a.VeterinarianId, a.StartTime });
            e.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Vaccination>(e =>
        {
            e.HasOne(v => v.Pet)
                .WithMany(p => p.Vaccinations)
                .HasForeignKey(v => v.PetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Medication>(e =>
        {
            e.Property(m => m.Name).HasMaxLength(60).IsRequired();
            e.Property(m => m.MgPerKg).HasConversion<double>();
            e.Property(m => m.MinDoseMg).HasConversion<double>();
            e.Property(m => m.MaxDoseMg).HasConversion<double>();
        });
    }
}
