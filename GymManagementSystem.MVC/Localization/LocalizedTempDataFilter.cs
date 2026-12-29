using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.PL.Localization;

/// <summary>
/// Controllers set their confirmation and error messages as English sentences in TempData.
/// Rather than change every controller, each message is looked up in the shared resource file
/// on the way out: when a translation exists the page shows it in the reader's language, and
/// when it does not the original text is left untouched.
/// </summary>
public sealed class LocalizedTempDataFilter : IActionFilter
{
    private static readonly string[] Keys = { "SuccessMessage", "SuccessMassage", "ErrorMessage" };

    private readonly IStringLocalizer<SharedResource> _localizer;

    public LocalizedTempDataFilter(IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
    }

    public void OnActionExecuting(ActionExecutingContext context) => Localize(context);

    public void OnActionExecuted(ActionExecutedContext context) => Localize(context);

    private void Localize(FilterContext context)
    {
        var tempData = context.HttpContext.Items["__LocalizedTempDataDone"];
        if (tempData is true)
            return;

        ITempDataDictionary? data = context switch
        {
            ActionExecutingContext executing => executing.Controller is Controller controller ? controller.TempData : null,
            ActionExecutedContext executed => executed.Controller is Controller done ? done.TempData : null,
            _ => null
        };

        if (data is null)
            return;

        foreach (var key in Keys)
        {
            if (data[key] is not string message || string.IsNullOrWhiteSpace(message))
                continue;

            var localized = _localizer[message];
            if (!localized.ResourceNotFound)
                data[key] = localized.Value;
        }

        context.HttpContext.Items["__LocalizedTempDataDone"] = true;
    }
}
