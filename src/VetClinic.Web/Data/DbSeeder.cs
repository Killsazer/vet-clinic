using VetClinic.Web.Models;

namespace VetClinic.Web.Data;

public static class DbSeeder
{
    public static void Seed(VetClinicDbContext db)
    {
        if (db.Veterinarians.Any())
        {
            return;
        }

        db.Veterinarians.AddRange(
            new Veterinarian
            {
                Id = 1, FullName = "Олена Петренко", Specialization = "Терапевт",
                WorkDays = WorkDays.Mon | WorkDays.Tue | WorkDays.Wed | WorkDays.Thu | WorkDays.Fri,
                WorkStart = new TimeOnly(9, 0), WorkEnd = new TimeOnly(17, 0)
            },
            new Veterinarian
            {
                Id = 2, FullName = "Андрій Шевчук", Specialization = "Хірург",
                WorkDays = WorkDays.Tue | WorkDays.Thu | WorkDays.Sat,
                WorkStart = new TimeOnly(10, 0), WorkEnd = new TimeOnly(18, 0)
            },
            new Veterinarian
            {
                Id = 3, FullName = "Марія Бондар", Specialization = "Дерматолог",
                WorkDays = WorkDays.Mon | WorkDays.Wed | WorkDays.Fri,
                WorkStart = new TimeOnly(8, 0), WorkEnd = new TimeOnly(14, 0)
            });

        db.Owners.AddRange(
            new Owner { Id = 1, FullName = "Ірина Коваленко", Phone = "+380501112233", Email = "iryna.k@example.com" },
            new Owner { Id = 2, FullName = "Сергій Мельник", Phone = "+380671234567" },
            new Owner { Id = 3, FullName = "Оксана Ткаченко", Phone = "+380931112244" },
            new Owner { Id = 4, FullName = "Петро Гнатюк", Phone = "+380661234500", Email = "petro.h@example.com" });

        db.Pets.AddRange(
            new Pet { Id = 1, Name = "Барсик", Species = Species.Cat, BirthDate = new DateOnly(2022, 5, 10), WeightKg = 4.2m, OwnerId = 1 },
            new Pet { Id = 2, Name = "Рекс", Species = Species.Dog, BirthDate = new DateOnly(2019, 8, 20), WeightKg = 32.0m, OwnerId = 2 },
            new Pet { Id = 3, Name = "Пухнастик", Species = Species.Rabbit, BirthDate = new DateOnly(2024, 1, 15), WeightKg = 2.1m, OwnerId = 2 },
            new Pet { Id = 4, Name = "Бім", Species = Species.Dog, BirthDate = new DateOnly(2021, 6, 1), WeightKg = 18.0m, OwnerId = 4 },
            new Pet { Id = 5, Name = "Лайка", Species = Species.Dog, BirthDate = new DateOnly(2026, 12, 1), WeightKg = 6.5m, OwnerId = 4 });

        db.Appointments.AddRange(
            Visit(1, 1, 1, new DateTime(2026, 11, 2, 10, 0, 0), AppointmentStatus.Completed, 500m, 500m, 0),
            Visit(2, 1, 1, new DateTime(2026, 12, 7, 10, 0, 0), AppointmentStatus.Completed, 500m, 500m, 1),
            Visit(3, 1, 1, new DateTime(2027, 1, 11, 10, 0, 0), AppointmentStatus.Completed, 500m, 500m, 2),
            Visit(4, 1, 1, new DateTime(2027, 2, 8, 10, 0, 0), AppointmentStatus.Completed, 500m, 500m, 3),
            Visit(5, 2, 1, new DateTime(2027, 3, 1, 9, 30, 0), AppointmentStatus.Scheduled, 500m),
            Visit(6, 3, 1, new DateTime(2027, 3, 1, 10, 0, 0), AppointmentStatus.Scheduled, 500m),
            Visit(7, 4, 2, new DateTime(2027, 3, 2, 10, 0, 0), AppointmentStatus.Scheduled, 500m),
            Visit(8, 4, 2, new DateTime(2027, 3, 4, 10, 0, 0), AppointmentStatus.Scheduled, 500m),
            Visit(9, 4, 2, new DateTime(2027, 3, 9, 10, 0, 0), AppointmentStatus.Scheduled, 500m),
            Visit(10, 2, 1, new DateTime(2027, 3, 2, 11, 0, 0), AppointmentStatus.Scheduled, 500m),
            Visit(11, 1, 1, new DateTime(2027, 3, 2, 12, 0, 0), AppointmentStatus.Cancelled, 450m));

        db.Vaccinations.AddRange(
            new Vaccination { Id = 1, PetId = 1, Type = VaccineType.Rabies, VaccinatedOn = new DateOnly(2026, 2, 20), NextDueOn = new DateOnly(2027, 2, 20) },
            new Vaccination { Id = 2, PetId = 1, Type = VaccineType.Complex, VaccinatedOn = new DateOnly(2026, 3, 15), NextDueOn = new DateOnly(2027, 3, 15) },
            new Vaccination { Id = 3, PetId = 2, Type = VaccineType.Rabies, VaccinatedOn = new DateOnly(2026, 6, 1), NextDueOn = new DateOnly(2027, 6, 1) },
            new Vaccination { Id = 4, PetId = 3, Type = VaccineType.Rhd, VaccinatedOn = new DateOnly(2026, 9, 1), NextDueOn = new DateOnly(2027, 2, 28) },
            new Vaccination { Id = 5, PetId = 4, Type = VaccineType.Rabies, VaccinatedOn = new DateOnly(2026, 3, 31), NextDueOn = new DateOnly(2027, 3, 31) },
            new Vaccination { Id = 6, PetId = 4, Type = VaccineType.Complex, VaccinatedOn = new DateOnly(2026, 5, 10), NextDueOn = new DateOnly(2027, 5, 10) });

        db.Medications.AddRange(
            new Medication { Id = 1, Name = "Амоксицилін", MgPerKg = 10m, MinDoseMg = 25m, MaxDoseMg = 500m, AllowedSpecies = SpeciesFlags.Dog | SpeciesFlags.Cat },
            new Medication { Id = 2, Name = "Карпрофен", MgPerKg = 4m, MinDoseMg = 10m, MaxDoseMg = 200m, AllowedSpecies = SpeciesFlags.Dog },
            new Medication { Id = 3, Name = "Мелоксикам", MgPerKg = 0.1m, MinDoseMg = 0.5m, MaxDoseMg = 7.5m, AllowedSpecies = SpeciesFlags.Dog | SpeciesFlags.Cat | SpeciesFlags.Rabbit });

        db.SaveChanges();
    }

    private static Appointment Visit(int id, int petId, int vetId, DateTime start, AppointmentStatus status,
        decimal estimated, decimal? final = null, int? completedBefore = null) => new()
    {
        Id = id,
        PetId = petId,
        VeterinarianId = vetId,
        StartTime = start,
        DurationMinutes = 30,
        Type = AppointmentType.Consultation,
        IsUrgent = false,
        Status = status,
        EstimatedPrice = estimated,
        FinalPrice = final,
        CompletedVisitsBefore = completedBefore,
        CreatedAt = start.AddDays(-7)
    };
}
