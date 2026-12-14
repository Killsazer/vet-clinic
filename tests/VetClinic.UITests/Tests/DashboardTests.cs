using VetClinic.UITests.Infrastructure;
using VetClinic.UITests.Pages;

namespace VetClinic.UITests.Tests;

[Collection("UI")]
public class DashboardTests : UiTestBase
{
    public DashboardTests(WebAppFixture fixture) : base(fixture)
    {
    }

    /// <summary>
    /// UI-06. Дашборд на seed-даних: лічильники, годинник клініки і найближчий прийом; посилання
    /// «прострочені щеплення» відкриває відфільтрований список, а через меню «Лікарі» відкривається
    /// розклад лікаря на сьогодні із завантаженістю.
    /// </summary>
    [Fact]
    public void Dashboard_ShowsSeedCounters_AndNavigates()
    {
        Begin();
        var dashboard = new DashboardPage(Ctx).OpenPage();
        WaitText("stat-today-appointments", "2");
        WaitText("stat-owners", "4");
        WaitText("stat-pets", "5");
        WaitText("stat-overdue-vaccinations", "2");
        WaitText("clinic-now", "01.03.2027 08:00");

        var upcoming = dashboard.UpcomingRows;
        Assert.NotEmpty(upcoming);
        Assert.Contains("09:30", upcoming[0]);
        Assert.Contains("Рекс", upcoming[0]);

        dashboard.OpenOverdueLink();
        WaitUrlContains("overdue=true");
        WaitRowCount(PetsListPage.Table, 2);

        dashboard.Back();
        WaitText("stat-owners", "4");

        var schedule = new SchedulePage(Ctx).OpenViaMenu(1);
        Assert.Contains("01.03.2027", schedule.Title);
        WaitRowCount(SchedulePage.Table, 2);
        var rows = RowTexts(SchedulePage.Table);
        Assert.StartsWith("09:30", rows[0]);
        Assert.Contains("Рекс", rows[0]);
        Assert.StartsWith("10:00", rows[1]);
        Assert.Contains("Пухнастик", rows[1]);
        WaitText("schedule-load", "Зайнято: 60 хв із 480 хв");
        Pass();
    }
}
