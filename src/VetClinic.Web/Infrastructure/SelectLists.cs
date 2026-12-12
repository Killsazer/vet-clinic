using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Models;

namespace VetClinic.Web.Infrastructure;

public static class SelectLists
{
    public static List<SelectListItem> SpeciesOptions() =>
        Enum.GetValues<Species>()
            .Select(s => new SelectListItem(UkLabels.Of(s), s.ToString()))
            .ToList();

    public static List<SelectListItem> AppointmentTypes() =>
        Enum.GetValues<AppointmentType>()
            .Select(t => new SelectListItem(UkLabels.Of(t), t.ToString()))
            .ToList();

    public static List<SelectListItem> Statuses() =>
        Enum.GetValues<AppointmentStatus>()
            .Select(s => new SelectListItem(UkLabels.Of(s), s.ToString()))
            .ToList();

    public static List<SelectListItem> Durations()
    {
        var items = new List<SelectListItem>();
        for (var m = Services.ClinicRules.MinDurationMinutes; m <= Services.ClinicRules.MaxDurationMinutes; m += Services.ClinicRules.SlotStepMinutes)
        {
            items.Add(new SelectListItem($"{m} хв", m.ToString()));
        }

        return items;
    }

    /// <summary>Booking time slots 08:00…19:45 with a 15-minute step.</summary>
    public static List<SelectListItem> TimeSlots()
    {
        var items = new List<SelectListItem>();
        var first = new TimeOnly(8, 0);
        var last = new TimeOnly(19, 45);
        for (var t = first; t <= last; t = t.AddMinutes(Services.ClinicRules.SlotStepMinutes))
        {
            var text = UkFormat.Time(t);
            items.Add(new SelectListItem(text, text));
            if (t == last)
            {
                break;
            }
        }

        return items;
    }
}
