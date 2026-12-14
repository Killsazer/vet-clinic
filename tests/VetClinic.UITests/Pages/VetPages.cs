using VetClinic.UITests.Infrastructure;

namespace VetClinic.UITests.Pages;

/// <summary>Vet day schedule (/Veterinarians/Schedule/{id}): date switch, appointment rows and the load line.</summary>
public class SchedulePage : PageBase
{
    public const string Table = "schedule-table";

    public SchedulePage(UiContext ctx) : base(ctx)
    {
    }

    /// <summary>Goes through the side menu: Лікарі → schedule link of the vet.</summary>
    public SchedulePage OpenViaMenu(int vetId)
    {
        GoTo("nav-vets");
        WaitVisible("vets-table");
        ClickAndWaitReload($"vet-schedule-{vetId}");
        WaitVisible("schedule-title");
        return this;
    }

    public void ShowDate(string date)
    {
        Type("schedule-date", date);
        ClickAndWaitReload("schedule-go");
        WaitVisible("schedule-title");
    }

    public void NextDay()
    {
        ClickAndWaitReload("schedule-next");
        WaitVisible("schedule-title");
    }

    public string Title => TextOf("schedule-title");
    public string Load => TextOf("schedule-load");
    /// <summary>Id of the appointment whose row starts at this time and shows this pet.</summary>
    public int RowId(string time, string petName)
    {
        var row = Rows(Table).FirstOrDefault(r =>
        {
            var text = Normalize(r.Text);
            return text.StartsWith(time, StringComparison.Ordinal) && text.Contains(petName, StringComparison.Ordinal);
        }) ?? throw new Xunit.Sdk.XunitException($"No schedule row at {time} for «{petName}». URL: {Driver.Url}");
        return int.Parse(row.GetDomAttribute("data-testid")!["schedule-row-".Length..]);
    }

    public string RowText(int apptId) => TextOf($"schedule-row-{apptId}");
    public string Status(int apptId) => TextOf($"appt-status-{apptId}");

    public bool HasActions(int apptId) =>
        IsPresent($"appt-complete-{apptId}") || IsPresent($"appt-cancel-{apptId}") || IsPresent($"appt-noshow-{apptId}");

    public void Complete(int apptId) => ClickAndWaitReload($"appt-complete-{apptId}");
    public void Cancel(int apptId) => ClickAndWaitReload($"appt-cancel-{apptId}");
}

/// <summary>Dose calculator (/Dosage): medication, species and weight in, dose result and notes out.</summary>
public class DosagePage : PageBase
{
    public DosagePage(UiContext ctx) : base(ctx)
    {
    }

    public DosagePage OpenPage()
    {
        Open("/Dosage");
        WaitVisible("dose-submit");
        return this;
    }

    public void Calculate(int medicationId, string speciesLabel, string weight)
    {
        Select("dose-medication", medicationId.ToString());
        SelectText("dose-species", speciesLabel);
        Type("dose-weight", weight);
        ClickAndWaitReload("dose-submit");
    }

    public string Result => TextOf("dose-result");
    public string Raw => TextOf("dose-raw");
    public string AdjustNote => TextOf("dose-adjust-note");
}
