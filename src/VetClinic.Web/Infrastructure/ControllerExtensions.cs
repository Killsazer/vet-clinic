using Microsoft.AspNetCore.Mvc;

namespace VetClinic.Web.Infrastructure;

public static class ControllerExtensions
{
    public const string SuccessKey = "FlashSuccess";
    public const string ErrorKey = "FlashError";
    public const string FormErrorKey = "FormError";

    public static void FlashSuccess(this Controller controller, string message) =>
        controller.TempData[SuccessKey] = message;

    public static void FlashError(this Controller controller, string message) =>
        controller.TempData[ErrorKey] = message;

    public static void FormError(this Controller controller, string message) =>
        controller.ViewData[FormErrorKey] = message;

    public static IActionResult RedirectToLocal(this Controller controller, string? returnUrl, string fallback) =>
        !string.IsNullOrEmpty(returnUrl) && controller.Url.IsLocalUrl(returnUrl)
            ? controller.LocalRedirect(returnUrl)
            : controller.LocalRedirect(fallback);
}
