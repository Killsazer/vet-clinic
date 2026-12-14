using VetClinic.UITests.Infrastructure;
using VetClinic.UITests.Pages;

namespace VetClinic.UITests.Tests;

[Collection("UI")]
public class OwnerTests : UiTestBase
{
    public OwnerTests(WebAppFixture fixture) : base(fixture)
    {
    }

    /// <summary>
    /// UI-01. Створення власника з коректними даними через форму: після збереження відкривається картка
    /// з повідомленням про успіх, телефоном, 0 завершених візитів і без бейджа постійного клієнта;
    /// новий власник знаходиться пошуком у списку.
    /// </summary>
    [Fact]
    public void CreateOwner_ValidData_ShowsDetailsAndAppearsInList()
    {
        Begin();
        var list = new OwnersListPage(Ctx).OpenPage();
        list.StartCreate();
        WaitUrlContains("/Owners/Create");

        new OwnerFormPage(Ctx).FillAndSubmit("Тарас Мороз", "+380991234567", "taras@example.com");

        var details = new OwnerDetailsPage(Ctx);
        WaitUrlContains("/Owners/Details/");
        WaitText("flash-success", "Власника «Тарас Мороз» додано.");
        WaitText("owner-info-name", "Тарас Мороз");
        WaitText("owner-info-phone", "+380991234567");
        WaitText("owner-completed-visits", "Завершених візитів: 0");
        Assert.False(details.HasLoyaltyBadge, "Новий власник не повинен мати бейдж постійного клієнта");

        details.GoTo("nav-owners");
        list.Search("Мороз");
        WaitRowCount(OwnersListPage.Table, 1);
        Assert.Contains("Тарас Мороз", list.RowTexts(OwnersListPage.Table)[0]);
        Assert.Contains("+380991234567", list.RowTexts(OwnersListPage.Table)[0]);
        Pass();
    }

    /// <summary>
    /// UI-02. Валідація форми власника і правила видалення: порожнє ПІБ, неправильні телефон і email дають
    /// повідомлення під полями; дубль телефону — помилку над формою без переходу; власника з тваринами
    /// видалити не можна, власника без тварин — можна, після чого він зникає зі списку.
    /// </summary>
    [Fact]
    public void OwnerForm_InvalidAndDuplicate_ShowsErrors_DeleteRules()
    {
        Begin();
        var form = new OwnerFormPage(Ctx).OpenCreate();

        // 1) field validation
        form.FillAndSubmit("", "0501234567", "abc");
        WaitText("owner-fullname-error", "Вкажіть ПІБ власника.");
        WaitText("owner-phone-error", "Телефон має бути у форматі +380XXXXXXXXX.");
        WaitText("owner-email-error", "Некоректна електронна адреса.");
        Assert.False(IsPresent("form-error"));
        Assert.Equal("0501234567", ValueOf("owner-phone"));

        // 2) duplicate phone (belongs to seed owner Ірина Коваленко)
        form.FillAndSubmit("Іван Іваненко", "+380501112233", "");
        WaitText("form-error", "Власник з таким номером телефону вже існує.");
        WaitUrlContains("/Owners/Create");
        Assert.False(IsPresent("owner-fullname-error"));
        Assert.Equal("Іван Іваненко", ValueOf("owner-fullname"));

        // 3) owner with pets cannot be deleted
        var details = new OwnersListPage(Ctx).OpenPage().OpenOwner("Ірина Коваленко");
        details.Delete();
        WaitText("flash-error", "Неможливо видалити власника, за яким закріплені тварини.");

        // 4) owner without pets is deleted
        details = new OwnersListPage(Ctx).OpenPage().OpenOwner("Оксана Ткаченко");
        details.Delete();
        WaitText("flash-success", "Власника видалено.");

        var list = new OwnersListPage(Ctx);
        list.GoTo("nav-owners");
        WaitRowCount(OwnersListPage.Table, 3);
        Assert.DoesNotContain(list.RowTexts(OwnersListPage.Table), r => r.Contains("Оксана Ткаченко"));
        Pass();
    }

    /// <summary>
    /// UI-04. Пошук власників без урахування регістру за ПІБ і за частиною телефону, порожній результат
    /// і скидання фільтра; введене значення пошуку зберігається після запиту.
    /// </summary>
    [Fact]
    public void SearchOwners_ByNameAndPhone_FiltersTable()
    {
        Begin();
        var list = new OwnersListPage(Ctx).OpenPage();
        WaitRowCount(OwnersListPage.Table, 4);

        list.Search("мельник");
        WaitRowCount(OwnersListPage.Table, 1);
        Assert.Contains("Сергій Мельник", list.RowTexts(OwnersListPage.Table)[0]);
        Assert.Equal("мельник", list.SearchValue);

        list.Search("+38093");
        WaitRowCount(OwnersListPage.Table, 1);
        Assert.Contains("Оксана Ткаченко", list.RowTexts(OwnersListPage.Table)[0]);
        Assert.Equal("+38093", list.SearchValue);

        list.Search("Неіснуючий");
        WaitText("owners-table-empty", "Нічого не знайдено");
        Assert.Equal(0, list.RowCount(OwnersListPage.Table));

        list.Search("");
        WaitRowCount(OwnersListPage.Table, 4);
        Assert.False(IsPresent("owners-table-empty"));
        Pass();
    }

    /// <summary>
    /// UI-13. Довжина ПІБ перевіряється після обрізання пробілів: « Я » (1 символ) відхиляється повідомленням
    /// під полем, власник не створюється; «  Ян  » (рівно 2 символи) приймається і зберігається без пробілів,
    /// у списку з'являється рівно один новий власник.
    /// </summary>
    [Fact]
    public void OwnerForm_NameWithSurroundingSpaces_ValidatedAfterTrim()
    {
        Begin();
        var form = new OwnerFormPage(Ctx).OpenCreate();

        // 1) one letter surrounded by spaces
        form.FillAndSubmit(" Я ", "+380991112200", "");
        WaitText("owner-fullname-error", "ПІБ має містити від 2 до 100 символів.");
        WaitUrlContains("/Owners/Create");
        Assert.False(IsPresent("flash-success"), "Власник з ПІБ з одного символу не повинен зберігатися");
        Assert.False(IsPresent("owner-phone-error"));
        Assert.Equal("+380991112200", ValueOf("owner-phone"));

        // 2) exactly two letters once trimmed
        form.FillAndSubmit("  Ян  ", "+380991112200", "");
        WaitUrlContains("/Owners/Details/");
        WaitText("flash-success", "Власника «Ян» додано.");
        WaitText("owner-info-name", "Ян");
        WaitText("owner-info-phone", "+380991112200");

        // 3) only one owner with this phone was saved
        var list = new OwnersListPage(Ctx);
        list.GoTo("nav-owners");
        WaitRowCount(OwnersListPage.Table, 5);
        list.Search("+380991112200");
        WaitRowCount(OwnersListPage.Table, 1);
        Assert.StartsWith("Ян +380991112200", list.RowTexts(OwnersListPage.Table)[0]);
        Pass();
    }
}
