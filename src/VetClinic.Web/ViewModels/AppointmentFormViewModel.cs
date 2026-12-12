using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;

namespace VetClinic.Web.ViewModels;

public class AppointmentFormViewModel
{
    [Required(ErrorMessage = "Оберіть тварину.")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Оберіть лікаря.")]
    public int? VeterinarianId { get; set; }

    public string? Date { get; set; }

    public string? Time { get; set; } = "09:00";

    public int DurationMinutes { get; set; } = 30;

    public AppointmentType Type { get; set; } = AppointmentType.Consultation;

    public bool IsUrgent { get; set; }

    [StringLength(500, ErrorMessage = "Примітка — до 500 символів.")]
    public string? Notes { get; set; }

    public List<SelectListItem> Pets { get; set; } = new();
    public List<SelectListItem> Vets { get; set; } = new();

    public bool TryGetStart(ModelStateDictionary modelState, out DateTime start)
    {
        start = default;
        var ok = true;

        if (!UkParse.TryDate(Date, out var date))
        {
            modelState.AddModelError(nameof(Date), UkParse.DateFormatError);
            ok = false;
        }

        if (!UkParse.TryTime(Time, out var time))
        {
            modelState.AddModelError(nameof(Time), "Оберіть час прийому.");
            ok = false;
        }

        if (ok)
        {
            start = date.ToDateTime(time);
        }

        return ok && modelState.IsValid;
    }
}
