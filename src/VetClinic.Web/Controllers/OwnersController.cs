using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

public class OwnersController : Controller
{
    private readonly IOwnerService _owners;
    private readonly IAppointmentService _appointments;

    public OwnersController(IOwnerService owners, IAppointmentService appointments)
    {
        _owners = owners;
        _appointments = appointments;
    }

    public async Task<IActionResult> Index(string? q) =>
        View(new OwnersIndexViewModel { Query = q, Owners = await _owners.SearchAsync(q) });

    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var owner = await _owners.GetByIdAsync(id);
            return View(new OwnerDetailsViewModel
            {
                Owner = owner,
                Pets = owner.Pets.OrderBy(p => p.Id).ToList(),
                CompletedVisits = await _appointments.CountCompletedForOwnerAsync(id)
            });
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    public IActionResult Create() => View("Form", new OwnerFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OwnerFormViewModel model)
    {
        model.Id = 0;
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        try
        {
            var owner = await _owners.CreateAsync(model.ToOwner());
            this.FlashSuccess($"Власника «{owner.FullName}» додано.");
            return RedirectToAction(nameof(Details), new { id = owner.Id });
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            this.FormError(ex.Message);
            return View("Form", model);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            return View("Form", OwnerFormViewModel.From(await _owners.GetByIdAsync(id)));
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OwnerFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        try
        {
            await _owners.UpdateAsync(model.ToOwner());
            this.FlashSuccess("Дані власника оновлено.");
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            this.FormError(ex.Message);
            return View("Form", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _owners.DeleteAsync(id);
            this.FlashSuccess("Власника видалено.");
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
}
