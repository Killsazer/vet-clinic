using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

public class DosageController : Controller
{
    private readonly IDosageService _dosage;
    private readonly IPetService _pets;

    public DosageController(IDosageService dosage, IPetService pets)
    {
        _dosage = dosage;
        _pets = pets;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? petId)
    {
        var model = new DosageViewModel { Species = Species.Dog };
        if (petId.HasValue)
        {
            try
            {
                var pet = await _pets.GetByIdAsync(petId.Value);
                model.PetId = pet.Id;
                model.PetName = pet.Name;
                model.Species = pet.Species;
                model.Weight = UkFormat.Number(pet.WeightKg);
            }
            catch (NotFoundException ex)
            {
                this.FlashError(ex.Message);
            }
        }

        await FillMedicationsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(DosageViewModel model)
    {
        if (model.MedicationId is null)
        {
            ModelState.AddModelError(nameof(model.MedicationId), "Оберіть препарат.");
        }

        if (model.Species is null)
        {
            ModelState.AddModelError(nameof(model.Species), "Оберіть вид тварини.");
        }

        if (!UkParse.TryDecimal(model.Weight, out var weight))
        {
            ModelState.AddModelError(nameof(model.Weight), WeightMessages.NotANumber);
        }

        if (ModelState.IsValid)
        {
            try
            {
                model.Result = await _dosage.CalculateDoseAsync(model.MedicationId!.Value, weight, model.Species!.Value);
            }
            catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
            {
                this.FormError(ex.Message);
            }
        }

        await FillMedicationsAsync(model);
        return View(model);
    }

    private async Task FillMedicationsAsync(DosageViewModel model)
    {
        var medications = await _dosage.GetMedicationsAsync();
        model.MedicationId ??= medications.FirstOrDefault()?.Id;
        model.Medications = medications
            .Select(m => new SelectListItem(m.Name, m.Id.ToString(), m.Id == model.MedicationId))
            .ToList();
    }
}
