using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Services;
using VetClinic.Web.Services.Exceptions;
using VetClinic.Web.ViewModels;

namespace VetClinic.Web.Controllers;

public class VeterinariansController : Controller
{
    private readonly IAppointmentService _appointments;
    private readonly TimeProvider _time;

    public VeterinariansController(IAppointmentService appointments, TimeProvider time)
    {
        _appointments = appointments;
        _time = time;
    }

    public async Task<IActionResult> Index() => View(await _appointments.GetVeterinariansAsync());

    public async Task<IActionResult> Schedule(int id, string? date)
    {
        var day = _time.GetClinicToday();
        if (!string.IsNullOrWhiteSpace(date) && !UkParse.TryQueryDate(date, out day))
        {
            day = _time.GetClinicToday();
            this.FlashError(UkParse.DateFormatError);
        }

        try
        {
            var schedule = await _appointments.GetDayScheduleAsync(id, day);
            return View(new ScheduleViewModel
            {
                Schedule = schedule,
                ReturnUrl = $"/Veterinarians/Schedule/{id}?date={UkFormat.Date(day)}"
            });
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }
}
