using System.Globalization;
using Microsoft.Extensions.Time.Testing;
using VetClinic.Web.Models;
using VetClinic.Web.Services;

namespace VetClinic.UnitTests.TestData;

/// <summary>
/// Спільні тестові дані (білдери). Id навмисно не збігаються із seed.
/// «Зараз» — 01.03.2027 08:00 (понеділок).
/// </summary>
public static class TestData
{
    public const int VetId = 10;
    public const int OtherVetId = 2;
    public const int PetId = 50;
    public const int RabbitId = 51;
    public const int OwnerId = 40;

    public static readonly DateTime Now = new(2027, 3, 1, 8, 0, 0);
    public static readonly DateOnly Today = new(2027, 3, 1);
    public static readonly DateOnly DefaultDate = new(2027, 3, 2);

    public static FakeTimeProvider CreateClock(DateTime? now = null)
    {
        var time = new FakeTimeProvider();
        time.SetLocalTimeZone(TimeZoneInfo.Utc);
        var value = now ?? Now;
        time.SetUtcNow(new DateTimeOffset(value.Year, value.Month, value.Day,
            value.Hour, value.Minute, value.Second, TimeSpan.Zero));
        return time;
    }

    public static DateTime At(string value) =>
        DateTime.Parse(value, CultureInfo.InvariantCulture);

    public static DateTime OnDefaultDate(int hour, int minute = 0) =>
        DefaultDate.ToDateTime(new TimeOnly(hour, minute));

    public static Veterinarian Vet(int id = VetId,
        WorkDays days = WorkDays.Mon | WorkDays.Tue | WorkDays.Wed | WorkDays.Thu | WorkDays.Fri,
        int startHour = 9, int endHour = 17) => new()
    {
        Id = id,
        FullName = "Тестовий Лікар",
        Specialization = "Терапевт",
        WorkDays = days,
        WorkStart = new TimeOnly(startHour, 0),
        WorkEnd = new TimeOnly(endHour, 0)
    };

    public static Pet Dog() => new()
    {
        Id = PetId,
        Name = "Бобік",
        Species = Species.Dog,
        BirthDate = new DateOnly(2021, 6, 1),
        WeightKg = 12.5m,
        OwnerId = OwnerId
    };

    public static Pet Rabbit() => new()
    {
        Id = RabbitId,
        Name = "Вушко",
        Species = Species.Rabbit,
        BirthDate = new DateOnly(2023, 6, 1),
        WeightKg = 2.0m,
        OwnerId = OwnerId
    };

    public static Appointment Appointment(int id, DateTime start,
        AppointmentStatus status = AppointmentStatus.Scheduled,
        int duration = 30, int vetId = VetId, int petId = PetId,
        AppointmentType type = AppointmentType.Consultation, bool isUrgent = false) => new()
    {
        Id = id,
        PetId = petId,
        VeterinarianId = vetId,
        StartTime = start,
        DurationMinutes = duration,
        Type = type,
        IsUrgent = isUrgent,
        Status = status,
        EstimatedPrice = 500m,
        Pet = new Pet { Id = petId, OwnerId = OwnerId },
        CreatedAt = Now.AddDays(-1)
    };

    public static BookAppointmentRequest Booking(DateTime start, int duration = 30,
        AppointmentType type = AppointmentType.Consultation, bool isUrgent = false,
        string? notes = null, int petId = PetId, int vetId = VetId) =>
        new(petId, vetId, start, duration, type, isUrgent, notes);

    public static PriceBreakdown Price(decimal total) => new(total, 0m, 0m, total, 0m, total);

    public static Medication Amoxicillin() => new()
    {
        Id = 1, Name = "Амоксицилін", MgPerKg = 10m, MinDoseMg = 25m, MaxDoseMg = 500m,
        AllowedSpecies = SpeciesFlags.Dog | SpeciesFlags.Cat
    };

    public static Medication Carprofen() => new()
    {
        Id = 2, Name = "Карпрофен", MgPerKg = 4m, MinDoseMg = 10m, MaxDoseMg = 200m,
        AllowedSpecies = SpeciesFlags.Dog
    };

    public static Medication Meloxicam() => new()
    {
        Id = 3, Name = "Мелоксикам", MgPerKg = 0.1m, MinDoseMg = 0.5m, MaxDoseMg = 7.5m,
        AllowedSpecies = SpeciesFlags.Dog | SpeciesFlags.Cat | SpeciesFlags.Rabbit
    };

    /// <summary>Щеплення разом із твариною — так його повертає репозиторій.</summary>
    public static Vaccination Vaccination(Pet pet, VaccineType type, DateOnly on, DateOnly nextDue) => new()
    {
        PetId = pet.Id, Pet = pet, Type = type, VaccinatedOn = on, NextDueOn = nextDue
    };
}
