using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinic.Web.Models;

namespace VetClinic.Web.Infrastructure;

public static class HtmlHelperExtensions
{
    /// <summary>Renders the first validation error of a field, or nothing when the field is valid.</summary>
    public static IHtmlContent FieldError(this IHtmlHelper html, string key, string testId)
    {
        var entry = html.ViewData.ModelState[key];
        var error = entry?.Errors.FirstOrDefault();
        if (error is null)
        {
            return HtmlString.Empty;
        }

        var tag = new TagBuilder("div");
        tag.AddCssClass("field-error");
        tag.Attributes["id"] = testId;
        tag.Attributes["data-testid"] = testId;
        tag.InnerHtml.Append(string.IsNullOrEmpty(error.ErrorMessage) ? "Некоректне значення." : error.ErrorMessage);
        return tag;
    }

    /// <summary>CSS class for an input that has a validation error.</summary>
    public static string InvalidClass(this IHtmlHelper html, string key) =>
        html.ViewData.ModelState[key]?.Errors.Count > 0 ? "is-invalid" : string.Empty;

    public static IHtmlContent StatusBadge(this IHtmlHelper html, AppointmentStatus status, string testId)
    {
        var tag = new TagBuilder("span");
        tag.AddCssClass("status-badge");
        tag.AddCssClass(status switch
        {
            AppointmentStatus.Scheduled => "badge-scheduled",
            AppointmentStatus.Completed => "badge-completed",
            AppointmentStatus.Cancelled => "badge-cancelled",
            _ => "badge-noshow"
        });
        tag.Attributes["data-testid"] = testId;
        tag.InnerHtml.Append(UkLabels.Of(status));
        return tag;
    }
}
