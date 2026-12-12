using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Models;
using VetClinic.Web.Services;

namespace VetClinic.Web.ViewModels;

public class OwnerDetailsViewModel
{
    public required Owner Owner { get; init; }
    public required IReadOnlyList<Pet> Pets { get; init; }
    public int CompletedVisits { get; init; }
    public bool IsLoyal => CompletedVisits >= ClinicRules.LoyaltyMinCompletedVisits;
}

public class OwnersIndexViewModel
{
    public string? Query { get; init; }
    public required IReadOnlyList<Owner> Owners { get; init; }
}

public class PetsIndexViewModel
{
    public string? Query { get; init; }
    public Species? Species { get; init; }
    public bool OverdueOnly { get; init; }
    public required IReadOnlyList<Pet> Pets { get; init; }
    public required IReadOnlySet<int> OverduePetIds { get; init; }
    public DateOnly Today { get; init; }
}

public class PetDetailsViewModel
{
    public required Pet Pet { get; init; }
    public DateOnly Today { get; init; }
    public required IReadOnlyList<Appointment> History { get; init; }
    public int ActiveCount { get; init; }
    public required IReadOnlyList<VaccinationStatusItem> Schedule { get; init; }
    public required IReadOnlyList<VaccineType> ApplicableTypes { get; init; }
    public VaccinationFormViewModel Vaccination { get; init; } = new();
}

public class ScheduleViewModel
{
    public required DaySchedule Schedule { get; init; }
    public DateOnly Previous => Schedule.Date.AddDays(-1);
    public DateOnly Next => Schedule.Date.AddDays(1);
    public required string ReturnUrl { get; init; }
}

public class AppointmentsIndexViewModel
{
    public AppointmentStatus? Status { get; init; }
    public int? VetId { get; init; }
    public string? Date { get; init; }
    public required IReadOnlyList<Appointment> Appointments { get; init; }
    public required List<SelectListItem> Vets { get; init; }
}

public class AppointmentDetailsViewModel
{
    public required Appointment Appointment { get; init; }
    public PriceBreakdown? Breakdown { get; init; }
}
