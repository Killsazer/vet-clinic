using VetClinic.UITests.Infrastructure;

namespace VetClinic.UITests.Pages;

/// <summary>Booking form (/Appointments/Create): vet, date, time, duration, type and urgency for a chosen pet.</summary>
public class AppointmentFormPage : PageBase
{
    public AppointmentFormPage(UiContext ctx) : base(ctx)
    {
    }

    public AppointmentFormPage OpenForPet(int petId)
    {
        Open($"/Appointments/Create?petId={petId}");
        WaitVisible("appt-submit");
        return this;
    }

    public void Fill(int vetId, string date, string time, int duration = 30,
        string type = "Consultation", bool urgent = false)
    {
        Select("appt-vet", vetId.ToString());
        Type("appt-date", date);
        Select("appt-time", time);
        Select("appt-duration", duration.ToString());
        Select("appt-type", type);
        SetChecked("appt-urgent", urgent);
    }

    public void Submit() => ClickAndWaitReload("appt-submit");
}

/// <summary>Appointment card: status, time, estimated price and the complete / cancel / no-show actions.</summary>
public class AppointmentDetailsPage : PageBase
{
    public AppointmentDetailsPage(UiContext ctx) : base(ctx)
    {
    }

    public AppointmentDetailsPage OpenPage(int id)
    {
        Open($"/Appointments/Details/{id}");
        WaitVisible("appt-status");
        return this;
    }

    public string Status => TextOf("appt-status");
    public string EstimatedPrice => TextOf("appt-estimated-price");
    public string Time => TextOf("appt-info-time");

    public bool HasActionButtons =>
        IsPresent("appt-complete-btn") || IsPresent("appt-cancel-btn") || IsPresent("appt-noshow-btn");

    public void Complete() => ClickAndWaitReload("appt-complete-btn");
    public void Cancel() => ClickAndWaitReload("appt-cancel-btn");
    public void MarkNoShow() => ClickAndWaitReload("appt-noshow-btn");
}
