using VetClinic.UITests.Infrastructure;

namespace VetClinic.UITests.Pages;

/// <summary>Pet list (/Pets): search, species filter and the overdue-vaccinations checkbox.</summary>
public class PetsListPage : PageBase
{
    public const string Table = "pets-table";

    public PetsListPage(UiContext ctx) : base(ctx)
    {
    }

    public PetsListPage OpenPage()
    {
        Open("/Pets");
        WaitVisible("pet-filter-btn");
        return this;
    }

    /// <summary>Opens the card of the pet with this name from the list.</summary>
    public PetDetailsPage OpenPet(string name)
    {
        ClickAndWaitReload(WaitLink(Table, name));
        WaitText("pet-info-name", name);
        return new PetDetailsPage(Ctx);
    }

    public void Filter(string search, string species, bool overdueOnly)
    {
        Type("pet-search-input", search);
        Select("pet-species-filter", species);
        SetChecked("pet-overdue-only", overdueOnly);
        ClickAndWaitReload("pet-filter-btn");
    }
}

/// <summary>Pet create/edit form: name, species, birth date, weight and owner.</summary>
public class PetFormPage : PageBase
{
    public PetFormPage(UiContext ctx) : base(ctx)
    {
    }

    public void Fill(string name, string species, string birthDate, string weight)
    {
        Type("pet-name", name);
        Select("pet-species", species);
        Type("pet-birthdate", birthDate);
        Type("pet-weight", weight);
    }

    public string OwnerText => SelectedText("pet-owner");

    public void ChangeSpecies(string species) => Select("pet-species", species);

    public void Submit() => ClickAndWaitReload("pet-submit");
}

/// <summary>Pet card: info, active appointment count, vaccination schedule with the record form, edit and booking links.</summary>
public class PetDetailsPage : PageBase
{
    public PetDetailsPage(UiContext ctx) : base(ctx)
    {
    }

    public PetDetailsPage OpenPage(int id)
    {
        Open($"/Pets/Details/{id}");
        WaitVisible("pet-info-name");
        return this;
    }

    public string Name => TextOf("pet-info-name");
    public string Weight => TextOf("pet-info-weight");
    public string ActiveCount => TextOf("pet-active-count");

    public string VaccStatus(string type) => TextOf($"vacc-status-{type}");
    public string VaccNext(string type) => TextOf($"vacc-next-{type}");
    public string VaccLast(string type) => TextOf($"vacc-last-{type}");

    public void RecordVaccination(string type, string date)
    {
        Select("vacc-type", type);
        Type("vacc-date", date);
        ClickAndWaitReload("vacc-submit");
    }

    public void Book() => ClickAndWaitReload("pet-book-link");

    public void Edit() => ClickAndWaitReload("pet-edit-link");

    public void OpenOwner() => ClickAndWaitReload("pet-info-owner");
}
