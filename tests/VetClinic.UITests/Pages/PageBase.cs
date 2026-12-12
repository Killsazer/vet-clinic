using VetClinic.UITests.Infrastructure;

namespace VetClinic.UITests.Pages;

/// <summary>Base page object: flash messages, form-level error and side-menu navigation shared by all pages.</summary>
public abstract class PageBase : WebHelpers
{
    protected PageBase(UiContext ctx) : base(ctx)
    {
    }

    public string FlashSuccess => TextOf("flash-success");
    public string FlashError => TextOf("flash-error");
    public string FormError => TextOf("form-error");

    public void GoTo(string navTestId) => ClickAndWaitReload(navTestId);
}
