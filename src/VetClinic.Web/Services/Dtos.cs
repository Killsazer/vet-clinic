using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public record BookAppointmentRequest(int PetId, int VeterinarianId, DateTime StartTime,
    int DurationMinutes, AppointmentType Type, bool IsUrgent, string? Notes);

public record PriceBreakdown(decimal BasePrice, decimal DurationExtra, decimal UrgentSurcharge,
    decimal Subtotal, decimal Discount, decimal Total);

public record DoseResult(string MedicationName, decimal RawDoseMg, decimal DoseMg, bool AdjustedToMin, bool AdjustedToMax);

public record VaccinationStatusItem(VaccineType Type, DateOnly? LastVaccinatedOn, DateOnly? NextDueOn, VaccinationState State);

public record DaySchedule(Veterinarian Vet, DateOnly Date, bool IsWorkingDay,
    IReadOnlyList<Appointment> Appointments, int BookedMinutes, int WorkingMinutes);

public record DashboardData(int TodayAppointments, int Owners, int Pets, int OverdueVaccinations,
    IReadOnlyList<Appointment> Upcoming);
