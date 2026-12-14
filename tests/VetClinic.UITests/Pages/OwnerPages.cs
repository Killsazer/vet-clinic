using VetClinic.UITests.Infrastructure;

namespace VetClinic.UITests.Pages;

/// <summary>Owner list (/Owners): search by name or phone and the link to the create form.</summary>
public class OwnersListPage : PageBase
{
    public const string Table = "owners-table";

    public OwnersListPage(UiContext ctx) : base(ctx)
    {
    }

    public OwnersListPage OpenPage()
    {
        Open("/Owners");
        WaitVisible("owner-search-input");
        return this;
    }

    public void Search(string term)
    {
        Type("owner-search-input", term);
        ClickAndWaitReload("owner-search-btn");
    }

    public string SearchValue => ValueOf("owner-search-input");

    /// <summary>Opens the card of the owner with this full name from the list.</summary>
    public OwnerDetailsPage OpenOwner(string fullName)
    {
        ClickAndWaitReload(WaitLink(Table, fullName));
        WaitText("owner-info-name", fullName);
        return new OwnerDetailsPage(Ctx);
    }

    public void StartCreate() => ClickAndWaitReload("owner-create-link");
}

/// <summary>Owner create/edit form: full name, phone and email.</summary>
public class OwnerFormPage : PageBase
{
    public OwnerFormPage(UiContext ctx) : base(ctx)
    {
    }

    public OwnerFormPage OpenCreate()
    {
        Open("/Owners/Create");
        WaitVisible("owner-fullname");
        return this;
    }

    public void Fill(string fullName, string phone, string email)
    {
        Type("owner-fullname", fullName);
        Type("owner-phone", phone);
        Type("owner-email", email);
    }

    public void Submit() => ClickAndWaitReload("owner-submit");

    public void FillAndSubmit(string fullName, string phone, string email)
    {
        Fill(fullName, phone, email);
        Submit();
    }
}

/// <summary>Owner card: contacts, loyalty info, pets table and the add-pet / open-pet / delete actions.</summary>
public class OwnerDetailsPage : PageBase
{
    public OwnerDetailsPage(UiContext ctx) : base(ctx)
    {
    }

    public OwnerDetailsPage OpenPage(int id)
    {
        Open($"/Owners/Details/{id}");
        WaitVisible("owner-info-name");
        return this;
    }

    public string Name => TextOf("owner-info-name");
    public string Phone => TextOf("owner-info-phone");
    public string CompletedVisits => TextOf("owner-completed-visits");
    public bool HasLoyaltyBadge => IsPresent("owner-loyalty-badge");

    public void AddPet() => ClickAndWaitReload("owner-add-pet-link");

    public void OpenPet(string name) => ClickAndWaitReload(WaitLink("owner-pets-table", name));

    public void Delete() => ClickConfirmAndWaitReload("owner-delete-btn");
}
