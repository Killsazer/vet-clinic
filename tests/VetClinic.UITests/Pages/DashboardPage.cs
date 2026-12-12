using VetClinic.UITests.Infrastructure;

namespace VetClinic.UITests.Pages;

/// <summary>Dashboard (/): counter cards, clinic time, upcoming appointments and the overdue-vaccinations link.</summary>
public class DashboardPage : PageBase
{
    public DashboardPage(UiContext ctx) : base(ctx)
    {
    }

    public DashboardPage OpenPage()
    {
        Open("/");
        WaitVisible("stat-owners");
        return this;
    }

    public string TodayAppointments => TextOf("stat-today-appointments");
    public string Owners => TextOf("stat-owners");
    public string Pets => TextOf("stat-pets");
    public string OverdueVaccinations => TextOf("stat-overdue-vaccinations");
    public string ClinicNow => TextOf("clinic-now");

    public IReadOnlyList<string> UpcomingRows => RowTexts("upcoming-table");

    public void OpenOverdueLink() => ClickAndWaitReload("stat-overdue-link");
}
