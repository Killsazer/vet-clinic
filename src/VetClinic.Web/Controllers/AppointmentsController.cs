using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Models;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointments;
    private readonly IPetService _pets;
    private readonly IVeterinarianRepository _vets;
    private readonly TimeProvider _time;

    public AppointmentsController(IAppointmentService appointments, IPetService pets,
        IVeterinarianRepository vets, TimeProvider time)
    {
        _appointments = appointments;
        _pets = pets;
        _vets = vets;
        _time = time;
    }

    public async Task<IActionResult> Index(string? status, int? vetId, string? date)
    {
        AppointmentStatus? statusFilter =
            Enum.TryParse<AppointmentStatus>(status, out var parsed) && Enum.IsDefined(parsed) ? parsed : null;

        DateOnly? dateFilter = null;
        var dateText = date;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (UkParse.TryQueryDate(date, out var day))
            {
                dateFilter = day;
                dateText = UkFormat.Date(day);
            }
            else
            {
                dateFilter = _time.GetClinicToday();
                dateText = UkFormat.Date(dateFilter.Value);
                this.FlashError(UkParse.DateFormatError);
            }
        }

        var vets = await _vets.GetAllAsync();
        return View(new AppointmentsIndexViewModel
        {
            Status = statusFilter,
            VetId = vetId,
            Date = dateText,
            Appointments = await _appointments.SearchAsync(statusFilter, vetId, dateFilter),
            Vets = vets.Select(v => new SelectListItem(v.FullName, v.Id.ToString(), v.Id == vetId)).ToList()
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var appointment = await _appointments.GetByIdAsync(id);
            return View(new AppointmentDetailsViewModel
            {
                Appointment = appointment,
                Breakdown = _appointments.GetFinalBreakdown(appointment)
            });
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    public async Task<IActionResult> Create(int? petId)
    {
        var model = new AppointmentFormViewModel { PetId = petId };
        await FillListsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        if (!model.TryGetStart(ModelState, out var start))
        {
            await FillListsAsync(model);
            return View(model);
        }

        try
        {
            var appointment = await _appointments.BookAsync(new BookAppointmentRequest(
                model.PetId!.Value, model.VeterinarianId!.Value, start, model.DurationMinutes,
                model.Type, model.IsUrgent, model.Notes));
            this.FlashSuccess("Запис на прийом створено.");
            return RedirectToAction(nameof(Details), new { id = appointment.Id });
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            this.FormError(ex.Message);
            await FillListsAsync(model);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Cancel(int id, string? returnUrl) =>
        ChangeStatusAsync(id, returnUrl, () => _appointments.CancelAsync(id), _ => "Запис скасовано.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Complete(int id, string? returnUrl) =>
        ChangeStatusAsync(id, returnUrl, () => _appointments.CompleteAsync(id),
            a => $"Прийом завершено. До сплати: {UkFormat.Number(a.FinalPrice ?? 0m)} грн.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> NoShow(int id, string? returnUrl) =>
        ChangeStatusAsync(id, returnUrl, () => _appointments.MarkNoShowAsync(id), _ => "Позначено неявку.");

    private async Task<IActionResult> ChangeStatusAsync(int id, string? returnUrl,
        Func<Task<Appointment>> action, Func<Appointment, string> successMessage)
    {
        try
        {
            var appointment = await action();
            this.FlashSuccess(successMessage(appointment));
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            this.FlashError(ex.Message);
        }

        return this.RedirectToLocal(returnUrl, $"/Appointments/Details/{id}");
    }

    private async Task FillListsAsync(AppointmentFormViewModel model)
    {
        var pets = await _pets.SearchAsync(null, null);
        model.Pets = pets
            .Select(p => new SelectListItem($"{p.Name} ({p.Owner?.FullName})", p.Id.ToString(), p.Id == model.PetId))
            .ToList();

        var vets = await _vets.GetAllAsync();
        model.Vets = vets
            .Select(v => new SelectListItem($"{v.FullName} — {v.Specialization}", v.Id.ToString(), v.Id == model.VeterinarianId))
            .ToList();
    }
}
