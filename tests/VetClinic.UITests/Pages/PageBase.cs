using VetClinic.UITests.Infrastructure;

namespace VetClinic.UITests.Pages;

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
