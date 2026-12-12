using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

public class PetsController : Controller
{
    private readonly IPetService _pets;
    private readonly IOwnerService _owners;
    private readonly IAppointmentService _appointments;
    private readonly IVaccinationService _vaccinations;
    private readonly TimeProvider _time;

    public PetsController(IPetService pets, IOwnerService owners, IAppointmentService appointments,
        IVaccinationService vaccinations, TimeProvider time)
    {
        _pets = pets;
        _owners = owners;
        _appointments = appointments;
        _vaccinations = vaccinations;
        _time = time;
    }

    public async Task<IActionResult> Index(string? q, string? species, bool overdue = false)
    {
        Species? speciesFilter = Enum.TryParse<Species>(species, out var parsed) && Enum.IsDefined(parsed) ? parsed : null;
        var pets = await _pets.SearchAsync(q, speciesFilter);
        var overdueIds = await _vaccinations.GetPetIdsWithOverdueAsync();

        if (overdue)
        {
            pets = pets.Where(p => overdueIds.Contains(p.Id)).ToList();
        }

        return View(new PetsIndexViewModel
        {
            Query = q,
            Species = speciesFilter,
            OverdueOnly = overdue,
            Pets = pets,
            OverduePetIds = overdueIds,
            Today = _time.GetClinicToday()
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        try
        {
            return View(await BuildDetailsAsync(id, new VaccinationFormViewModel()));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    public async Task<IActionResult> Create(int? ownerId)
    {
        var model = new PetFormViewModel { OwnerId = ownerId };
        await FillOwnersAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        model.Id = 0;
        if (!model.TryParse(ModelState, out var birthDate, out var weight))
        {
            await FillOwnersAsync(model);
            return View("Form", model);
        }

        try
        {
            var pet = await _pets.CreateAsync(model.ToPet(birthDate, weight));
            this.FlashSuccess($"Тварину «{pet.Name}» додано.");
            return RedirectToAction(nameof(Details), new { id = pet.Id });
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            this.FormError(ex.Message);
            await FillOwnersAsync(model);
            return View("Form", model);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var model = PetFormViewModel.From(await _pets.GetByIdAsync(id));
            await FillOwnersAsync(model);
            return View("Form", model);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        model.Id = id;
        if (!model.TryParse(ModelState, out var birthDate, out var weight))
        {
            await FillOwnersAsync(model);
            return View("Form", model);
        }

        try
        {
            await _pets.UpdateAsync(model.ToPet(birthDate, weight));
            this.FlashSuccess("Дані тварини оновлено.");
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            this.FormError(ex.Message);
            await FillOwnersAsync(model);
            return View("Form", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _pets.DeleteAsync(id);
            this.FlashSuccess("Тварину видалено.");
            return RedirectToAction(nameof(Index));
        }
        catch (BusinessRuleException ex)
        {
            this.FlashError(ex.Message);
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (NotFoundException ex)
        {
            this.FlashError(ex.Message);
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost("/Pets/{id:int}/Vaccinations")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Vaccinations(int id, [Bind(Prefix = "Vaccination")] VaccinationFormViewModel form)
    {
        Pet pet;
        try
        {
            pet = await _pets.GetByIdAsync(id);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }

        if (form.Type is null)
        {
            ModelState.AddModelError("Vaccination.Type", "Оберіть тип щеплення.");
        }

        if (!UkParse.TryDate(form.Date, out var vaccinatedOn))
        {
            ModelState.AddModelError("Vaccination.Date", UkParse.DateFormatError);
        }

        if (ModelState.ErrorCount == 0)
        {
            try
            {
                var vaccination = await _vaccinations.RecordAsync(pet.Id, form.Type!.Value, vaccinatedOn);
                this.FlashSuccess(
                    $"Щеплення «{UkLabels.Of(vaccination.Type)}» записано. Наступне — {UkFormat.Date(vaccination.NextDueOn)}.");
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
            {
                this.FormError(ex.Message);
            }
        }

        return View(nameof(Details), await BuildDetailsAsync(id, form));
    }

    private async Task<PetDetailsViewModel> BuildDetailsAsync(int id, VaccinationFormViewModel form)
    {
        var pet = await _pets.GetByIdAsync(id);
        return new PetDetailsViewModel
        {
            Pet = pet,
            Today = _time.GetClinicToday(),
            History = (await _appointments.GetByPetAsync(id)).OrderByDescending(a => a.StartTime).ToList(),
            ActiveCount = (await _appointments.GetActiveForPetAsync(id)).Count,
            Schedule = await _vaccinations.GetScheduleAsync(id),
            ApplicableTypes = _vaccinations.GetApplicableTypes(pet.Species),
            Vaccination = form
        };
    }

    private async Task FillOwnersAsync(PetFormViewModel model)
    {
        var owners = await _owners.SearchAsync(null);
        model.Owners = owners
            .Select(o => new SelectListItem(o.FullName, o.Id.ToString(), o.Id == model.OwnerId))
            .ToList();
    }
}
