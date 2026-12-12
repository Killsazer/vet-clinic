using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Models;
using VetClinic.Web.Services;

namespace VetClinic.Web.ViewModels;

public class DosageViewModel
{
    public int? MedicationId { get; set; }

    public Species? Species { get; set; }

    public string? Weight { get; set; }

    public int? PetId { get; set; }

    public string? PetName { get; set; }

    public DoseResult? Result { get; set; }

    public List<SelectListItem> Medications { get; set; } = new();
}
