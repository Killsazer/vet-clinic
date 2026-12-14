using VetClinic.UITests.Infrastructure;
using VetClinic.UITests.Pages;

namespace VetClinic.UITests.Tests;

[Collection("UI")]
public class ScenarioTests : UiTestBase
{
    public ScenarioTests(WebAppFixture fixture) : base(fixture)
    {
    }

    /// <summary>
    /// UI-08. Наскрізний сценарій: новий власник → нова тварина з його картки → запис на прийом →
    /// запис видно в розкладі лікаря на обрану дату → у момент початку прийом завершується з розрахунком
    /// ціни → на картці власника з'являється 1 завершений візит.
    /// </summary>
    [Fact]
    public void FullFlow_NewOwnerPetBookingCompletion()
    {
        Begin();
        // owner
        new OwnerFormPage(Ctx).OpenCreate().FillAndSubmit("Дмитро Литвин", "+380631231231", "");
        WaitText("flash-success", "Власника «Дмитро Литвин» додано.");
        var ownerId = IdFromUrl("/Owners/Details/");
        var owner = new OwnerDetailsPage(Ctx);

        // pet from the owner card
        owner.AddPet();
        var petForm = new PetFormPage(Ctx);
        Assert.Equal("Дмитро Литвин", petForm.OwnerText);
        petForm.Fill("Тузик", "Dog", "10.10.2023", "12");
        petForm.Submit();
        WaitText("flash-success", "Тварину «Тузик» додано.");
        var petId = IdFromUrl("/Pets/Details/");
        WaitText("pet-active-count", "0 / 3");

        // booking
        new PetDetailsPage(Ctx).Book();
        WaitUrlContains($"petId={petId}");
        var form = new AppointmentFormPage(Ctx);
        Assert.Equal(petId.ToString(), SelectedValue("appt-pet"));
        form.Fill(1, "02.03.2027", "14:00", 30, "Consultation");
        form.Submit();

        var apptId = IdFromUrl("/Appointments/Details/");
        WaitText("flash-success", "Запис на прийом створено.");
        WaitText("appt-status", "Заплановано");
        WaitText("appt-estimated-price", "500,00 грн");
        WaitText("appt-info-time", "02.03.2027 14:00–14:30");
        Step("booked");

        // schedule for the chosen date
        var schedule = new SchedulePage(Ctx).OpenViaMenu(1);
        schedule.ShowDate("02.03.2027");
        Assert.Contains("02.03.2027", schedule.Title);
        var row = schedule.RowText(apptId);
        Assert.Contains("14:00–14:30", row);
        Assert.Contains("Тузик", row);
        Assert.Contains("Дмитро Литвин", row);
        WaitText($"appt-status-{apptId}", "Заплановано");

        // completion at the start time
        SetNow(new DateTime(2027, 3, 2, 14, 0, 0));
        schedule.Complete(apptId);
        WaitText("flash-success", "Прийом завершено. До сплати: 500,00 грн.");
        WaitText($"appt-status-{apptId}", "Завершено");
        Assert.False(schedule.HasActions(apptId), "Для завершеного запису не повинно бути кнопок дій");

        // owner card
        owner.OpenPage(ownerId);
        WaitText("owner-completed-visits", "Завершених візитів: 1");
        Assert.False(owner.HasLoyaltyBadge);
        WaitRowCount("owner-pets-table", 1);
        Pass();
    }

    /// <summary>
    /// UI-09. Постійний клієнт (4 завершені візити) записує тварину на терміновий прийом: попередня ціна
    /// враховує надбавку 25 % і знижку 10 %; після завершення показується розбивка ціни, сума до сплати,
    /// а лічильник візитів власника зростає до 5 і бейдж лишається.
    /// </summary>
    [Fact]
    public void LoyalOwner_FifthVisitUrgent_GetsDiscount()
    {
        Begin();
        var owner = new OwnersListPage(Ctx).OpenPage().OpenOwner("Ірина Коваленко");
        var ownerId = IdFromUrl("/Owners/Details/");
        WaitText("owner-completed-visits", "Завершених візитів: 4");
        WaitText("owner-loyalty-badge", "Постійний клієнт −10 %");

        owner.OpenPet("Барсик");
        WaitText("pet-info-name", "Барсик");
        new PetDetailsPage(Ctx).Book();

        var form = new AppointmentFormPage(Ctx);
        form.Fill(1, "02.03.2027", "15:00", 30, "Consultation", urgent: true);
        form.Submit();
        var apptId = IdFromUrl("/Appointments/Details/");
        WaitText("flash-success", "Запис на прийом створено.");
        WaitText("appt-estimated-price", "562,50 грн");
        var details = new AppointmentDetailsPage(Ctx);
        Assert.False(IsPresent("price-total"), "Розбивка ціни показується лише після завершення");
        Step("booked");

        SetNow(new DateTime(2027, 3, 2, 15, 0, 0));
        details.Refresh();
        details.Complete();
        WaitUrlContains($"/Appointments/Details/{apptId}");
        WaitText("flash-success", "Прийом завершено. До сплати: 562,50 грн.");
        WaitText("appt-status", "Завершено");
        WaitText("price-base", "500,00 грн");
        WaitText("price-extra", "0,00 грн");
        WaitText("price-surcharge", "125,00 грн");
        WaitText("price-discount", "62,50 грн");
        WaitText("price-total", "562,50 грн");
        Assert.False(details.HasActionButtons);
        Step("completed");

        owner.OpenPage(ownerId);
        WaitText("owner-completed-visits", "Завершених візитів: 5");
        Assert.True(owner.HasLoyaltyBadge);
        Pass();
    }

    /// <summary>
    /// UI-10. Правила бронювання: накладання на запис лікаря відхиляється зі збереженням введених значень,
    /// запис «впритул» після іншого дозволений і видно в розкладі; тварина з 3 активними записами не може
    /// записатися вчетверте; запис на неробочий день лікаря відхиляється.
    /// </summary>
    [Fact]
    public void DoubleBookingAndActiveLimit_AreRejected()
    {
        Begin();
        // 1) overlaps Рекс 11:00–11:30
        var barsikCard = new PetsListPage(Ctx).OpenPage().OpenPet("Барсик");
        var barsikId = IdFromUrl("/Pets/Details/");
        barsikCard.Book();
        var form = new AppointmentFormPage(Ctx);
        form.Fill(1, "02.03.2027", "11:15", 30);
        form.Submit();
        WaitText("form-error", "Лікар уже має запис на цей час.");
        Assert.Equal(barsikId.ToString(), SelectedValue("appt-pet"));
        Assert.Equal("1", SelectedValue("appt-vet"));
        Assert.Equal("02.03.2027", ValueOf("appt-date"));
        Assert.Equal("11:15", SelectedValue("appt-time"));
        Assert.Equal("30", SelectedValue("appt-duration"));

        // 2) touching end = start is allowed
        Select("appt-time", "11:30");
        form.Submit();
        var newId = IdFromUrl("/Appointments/Details/");
        WaitText("flash-success", "Запис на прийом створено.");
        WaitText("appt-info-time", "02.03.2027 11:30–12:00");

        // 3) schedule of vet 1 for 02.03
        var schedule = new SchedulePage(Ctx).OpenViaMenu(1);
        schedule.NextDay();
        Assert.Contains("02.03.2027", schedule.Title);
        var rexId = schedule.RowId("11:00", "Рекс");
        WaitText($"appt-status-{rexId}", "Заплановано");
        var barsik = schedule.RowText(newId);
        Assert.Contains("11:30", barsik);
        Assert.Contains("Барсик", barsik);
        var cancelledId = schedule.RowId("12:00", "Барсик");
        WaitText($"appt-status-{cancelledId}", "Скасовано");
        WaitText("schedule-load", "Зайнято: 60 хв із 480 хв");
        Step("schedule");

        // 4) Бім already has 3 active appointments
        var bim = new PetsListPage(Ctx).OpenPage().OpenPet("Бім");
        WaitText("pet-active-count", "3 / 3");
        bim.Book();
        form.Fill(1, "03.03.2027", "10:00", 30);
        form.Submit();
        WaitText("form-error", "Тварина вже має 3 активні записи — це максимум.");
        WaitUrlContains("/Appointments/Create");

        // 5) Saturday — vet 1 works Mon–Fri
        form.OpenForPet(barsikId);
        form.Fill(1, "06.03.2027", "10:00", 30);
        form.Submit();
        WaitText("form-error", "Лікар не працює в обраний день.");
        Pass();
    }

    /// <summary>
    /// UI-11. Часові правила статусів: скасування менше ніж за 2 год відхиляється, рівно за 2 год — дозволене
    /// (і зменшує лічильник прийомів на дашборді); неявку через 14 хв після початку позначити не можна,
    /// через 15 хв — можна, після чого кнопки дій зникають.
    /// </summary>
    [Fact]
    public void CancellationWindowAndNoShow_FollowTimeRules()
    {
        Begin();
        new DashboardPage(Ctx).OpenPage();
        var schedule = new SchedulePage(Ctx).OpenViaMenu(1);
        Assert.Contains("01.03.2027", schedule.Title);
        var rexVisit = schedule.RowId("09:30", "Рекс");
        var fluffyVisit = schedule.RowId("10:00", "Пухнастик");

        // 1) 09:30 appointment at 08:00 — 1.5 h before start
        var details = new AppointmentDetailsPage(Ctx).OpenPage(rexVisit);
        details.Cancel();
        WaitText("flash-error", "Скасувати запис можна не пізніше ніж за 2 години до початку.");
        WaitText("appt-status", "Заплановано");

        // 2) 10:00 appointment — exactly 2 h before start
        schedule.OpenViaMenu(1);
        schedule.Cancel(fluffyVisit);
        WaitText("flash-success", "Запис скасовано.");
        WaitText($"appt-status-{fluffyVisit}", "Скасовано");
        Assert.False(IsPresent($"appt-cancel-{fluffyVisit}"));
        Step("cancelled");

        // 3) dashboard counts only scheduled ones for today
        new DashboardPage(Ctx).OpenPage();
        WaitText("stat-today-appointments", "1");

        // 4) 14 minutes after start — too early for no-show
        SetNow(new DateTime(2027, 3, 1, 9, 44, 0));
        details.OpenPage(rexVisit);
        details.MarkNoShow();
        WaitText("flash-error", "Позначити неявку можна не раніше ніж через 15 хвилин після початку.");
        WaitText("appt-status", "Заплановано");

        // 5) exactly 15 minutes
        SetNow(new DateTime(2027, 3, 1, 9, 45, 0));
        details.Refresh();
        details.MarkNoShow();
        WaitText("flash-success", "Позначено неявку.");
        WaitText("appt-status", "Неявка");
        Assert.False(details.HasActionButtons);
        Pass();
    }

    /// <summary>
    /// UI-12. Графік щеплень: для надто молодої тварини щеплення відхиляється, коректне записується з
    /// обчисленою наступною датою і статусом; дата в майбутньому і неправильний формат дати відхиляються;
    /// статуси seed-тварин і лічильник прострочених на дашборді відповідають правилам.
    /// </summary>
    [Fact]
    public void VaccinationSchedule_RecordsAndStatuses()
    {
        Begin();
        var laika = new PetsListPage(Ctx).OpenPage().OpenPet("Лайка");
        WaitText("vacc-status-Rabies", "Відсутнє");
        WaitText("vacc-status-Complex", "Відсутнє");

        // 1) 62 days old on 01.02.2027 — rabies needs 84
        laika.RecordVaccination("Rabies", "01.02.2027");
        WaitText("form-error", "Тварина надто молода для цього щеплення (мінімальний вік — 84 дн.).");
        WaitText("vacc-status-Rabies", "Відсутнє");

        // 2) complex today, age 90 days → +28 days
        laika.RecordVaccination("Complex", "01.03.2027");
        WaitText("flash-success", "Щеплення «Комплексна» записано. Наступне — 29.03.2027.");
        WaitText("vacc-status-Complex", "Незабаром");
        WaitText("vacc-next-Complex", "29.03.2027");
        WaitText("vacc-last-Complex", "01.03.2027");
        WaitText("vacc-status-Rabies", "Відсутнє");
        Step("recorded");

        // 3) future date
        laika.RecordVaccination("Complex", "02.03.2027");
        WaitText("form-error", "Дата щеплення не може бути в майбутньому.");

        // 4) wrong format
        laika.RecordVaccination("Complex", "31-12-2026");
        WaitText("vacc-date-error", "Вкажіть дату у форматі дд.мм.рррр.");
        Assert.False(IsPresent("form-error"));
        WaitText("vacc-next-Complex", "29.03.2027");

        // 5) Бім: rabies due in exactly 30 days
        new PetsListPage(Ctx).OpenPage().OpenPet("Бім");
        WaitText("vacc-status-Rabies", "Незабаром");
        WaitText("vacc-next-Rabies", "31.03.2027");
        WaitText("vacc-status-Complex", "Актуально");

        // 6) Барсик
        new PetsListPage(Ctx).OpenPage().OpenPet("Барсик");
        WaitText("vacc-status-Rabies", "Протерміновано");
        WaitText("vacc-status-Complex", "Незабаром");

        // 7) dashboard: Лайка's new record does not change the overdue count
        new DashboardPage(Ctx).OpenPage();
        WaitText("stat-overdue-vaccinations", "2");
        Pass();
    }

    /// <summary>
    /// UI-14. Зміна виду тварини: Барсика (кіт із протермінованим щепленням від сказу) змінено на кролика.
    /// Картка показує лише застосовне до кролика щеплення ГХВК, а старі щеплення кота більше не вважаються
    /// простроченими: лічильник на дашборді зменшується з 2 до 1, фільтр прострочених показує лише Пухнастика.
    /// </summary>
    [Fact]
    public void ChangedSpecies_OldVaccinationsStopCountingAsOverdue()
    {
        Begin();
        var dashboard = new DashboardPage(Ctx).OpenPage();
        WaitText("stat-overdue-vaccinations", "2");

        // 1) Барсик is a cat with overdue rabies
        var barsik = new PetsListPage(Ctx).OpenPage().OpenPet("Барсик");
        var barsikId = IdFromUrl("/Pets/Details/");
        WaitText("pet-info-species", "Кіт");
        WaitText("vacc-status-Rabies", "Протерміновано");

        // 2) change the species to rabbit
        barsik.Edit();
        WaitUrlContains($"/Pets/Edit/{barsikId}");
        var form = new PetFormPage(Ctx);
        form.ChangeSpecies("Rabbit");
        form.Submit();
        WaitUrlContains($"/Pets/Details/{barsikId}");
        WaitText("flash-success", "Дані тварини оновлено.");
        WaitText("pet-info-species", "Кролик");
        WaitText("vacc-status-Rhd", "Відсутнє");
        Assert.False(IsPresent("vacc-row-Rabies"), "Щеплення від сказу не застосовується до кролика");
        Assert.False(IsPresent("vacc-row-Complex"), "Комплексне щеплення не застосовується до кролика");
        Step("species-changed");

        // 3) only Пухнастик's RHD is overdue now
        dashboard.OpenPage();
        WaitText("stat-overdue-vaccinations", "1");

        // 4) the overdue filter agrees with the counter
        dashboard.OpenOverdueLink();
        WaitUrlContains("overdue=true");
        WaitRowCount(PetsListPage.Table, 1);
        Assert.Contains("Пухнастик", RowTexts(PetsListPage.Table)[0]);
        Pass();
    }
}
