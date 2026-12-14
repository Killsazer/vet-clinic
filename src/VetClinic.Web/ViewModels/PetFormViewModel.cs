using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Services;

namespace VetClinic.Web.ViewModels;

public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Вкажіть кличку тварини.")]
    [StringLength(50, ErrorMessage = "Кличка має містити до {1} символів.")]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Оберіть вид тварини.")]
    public Species? Species { get; set; }

    [Required(ErrorMessage = "Вкажіть дату народження.")]
    public string? BirthDate { get; set; }

    public string? Weight { get; set; }

    [Required(ErrorMessage = "Оберіть власника.")]
    public int? OwnerId { get; set; }

    public List<SelectListItem> Owners { get; set; } = new();

    public bool IsNew => Id == 0;

    /// <summary>Parses text fields (date, weight) and checks the weight range; errors go under the fields.</summary>
    public bool TryParse(ModelStateDictionary modelState, out DateOnly birthDate, out decimal weightKg)
    {
        var ok = true;
        birthDate = default;
        weightKg = 0;

        if (!string.IsNullOrWhiteSpace(BirthDate) && !UkParse.TryDate(BirthDate, out birthDate))
        {
            modelState.AddModelError(nameof(BirthDate), UkParse.DateFormatError);
            ok = false;
        }

        if (!UkParse.TryDecimal(Weight, out weightKg))
        {
            modelState.AddModelError(nameof(Weight), WeightMessages.NotANumber);
            ok = false;
        }
        else if (weightKg < ClinicRules.MinWeightKg || weightKg > ClinicRules.MaxWeightKg)
        {
            modelState.AddModelError(nameof(Weight), WeightMessages.OutOfRange);
            ok = false;
        }

        return ok && modelState.IsValid;
    }

    public static PetFormViewModel From(Pet pet) => new()
    {
        Id = pet.Id,
        Name = pet.Name,
        Species = pet.Species,
        BirthDate = UkFormat.Date(pet.BirthDate),
        Weight = UkFormat.Number(pet.WeightKg),
        OwnerId = pet.OwnerId
    };

    public Pet ToPet(DateOnly birthDate, decimal weightKg) => new()
    {
        Id = Id,
        Name = Name!.Trim(),
        Species = Species!.Value,
        BirthDate = birthDate,
        WeightKg = weightKg,
        OwnerId = OwnerId!.Value
    };
}
