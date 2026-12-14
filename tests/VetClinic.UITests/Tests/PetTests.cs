using VetClinic.UITests.Infrastructure;
using VetClinic.UITests.Pages;

namespace VetClinic.UITests.Tests;

[Collection("UI")]
public class PetTests : UiTestBase
{
    public PetTests(WebAppFixture fixture) : base(fixture)
    {
    }

    /// <summary>
    /// UI-03. Додавання тварини з картки власника: межові значення ваги (0 і 100,1) відхиляються
    /// повідомленням під полем, дата народження в майбутньому — помилкою над формою; після виправлення
    /// тварина створюється, картка показує вагу, 0 активних записів, відсутні щеплення,
    /// а тварина з'являється в таблиці власника.
    /// </summary>
    [Fact]
    public void CreatePet_ValidationThenSuccess_ShowsOnOwnerCard()
    {
        Begin();
        var owner = new OwnersListPage(Ctx).OpenPage().OpenOwner("Оксана Ткаченко");
        var ownerId = IdFromUrl("/Owners/Details/");
        owner.AddPet();
        WaitUrlContains("/Pets/Create");

        var form = new PetFormPage(Ctx);
        Assert.Equal("Оксана Ткаченко", form.OwnerText);

        // 1) weight 0 — below the lower bound
        form.Fill("Мурчик", "Cat", "02.03.2027", "0");
        form.Submit();
        WaitText("pet-weight-error", "Вага має бути від 0,1 до 100 кг.");
        AssertNoOtherPetErrors();

        // 1a) weight 100,1 — above the upper bound
        form.Fill("Мурчик", "Cat", "02.03.2027", "100,1");
        form.Submit();
        WaitText("pet-weight-error", "Вага має бути від 0,1 до 100 кг.");
        AssertNoOtherPetErrors();

        // 2) valid weight, birth date in the future
        form.Fill("Мурчик", "Cat", "02.03.2027", "4,5");
        form.Submit();
        WaitText("form-error", "Дата народження не може бути в майбутньому.");
        Assert.False(IsPresent("pet-weight-error"));

        // 3) success
        form.Fill("Мурчик", "Cat", "15.04.2024", "4,5");
        form.Submit();
        WaitUrlContains("/Pets/Details/");
        var pet = new PetDetailsPage(Ctx);
        WaitText("flash-success", "Тварину «Мурчик» додано.");
        WaitText("pet-info-weight", "4,50 кг");
        WaitText("pet-active-count", "0 / 3");
        WaitText("vacc-status-Rabies", "Відсутнє");
        WaitText("vacc-status-Complex", "Відсутнє");

        // 4) visible on the owner card
        pet.OpenOwner();
        WaitUrlContains($"/Owners/Details/{ownerId}");
        WaitRowCount("owner-pets-table", 1);
        Assert.Contains("Мурчик", RowTexts("owner-pets-table")[0]);
        Pass();
    }

    private void AssertNoOtherPetErrors()
    {
        Assert.False(IsPresent("form-error"), "Помилка бізнес-правила не повинна показуватись, поки є помилки полів");
        Assert.False(IsPresent("pet-name-error"));
        Assert.False(IsPresent("pet-species-error"));
        Assert.False(IsPresent("pet-birthdate-error"));
        Assert.False(IsPresent("pet-owner-error"));
    }

    /// <summary>
    /// UI-05. Фільтрація списку тварин за видом, за простроченими щепленнями і пошук за ПІБ власника:
    /// у кожному випадку таблиця містить саме очікувані рядки.
    /// </summary>
    [Fact]
    public void FilterPets_BySpeciesAndOverdue_ShowsExpectedRows()
    {
        Begin();
        var pets = new PetsListPage(Ctx).OpenPage();
        WaitRowCount(PetsListPage.Table, 5);

        pets.Filter("", "Rabbit", false);
        WaitRowCount(PetsListPage.Table, 1);
        Assert.Contains("Пухнастик", pets.RowTexts(PetsListPage.Table)[0]);

        pets.Filter("", "Dog", false);
        WaitRowCount(PetsListPage.Table, 3);
        var dogs = string.Join("|", pets.RowTexts(PetsListPage.Table));
        Assert.Contains("Рекс", dogs);
        Assert.Contains("Бім", dogs);
        Assert.Contains("Лайка", dogs);

        pets.Filter("", "", true);
        WaitRowCount(PetsListPage.Table, 2);
        var overdue = string.Join("|", pets.RowTexts(PetsListPage.Table));
        Assert.Contains("Барсик", overdue);
        Assert.Contains("Пухнастик", overdue);

        pets.Filter("Коваленко", "", false);
        WaitRowCount(PetsListPage.Table, 1);
        Assert.Contains("Барсик", pets.RowTexts(PetsListPage.Table)[0]);
        Pass();
    }
}
