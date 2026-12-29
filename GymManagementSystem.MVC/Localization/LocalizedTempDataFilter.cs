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
public sealed class LocalizedTempDataFilter : IActionFilter, IResultFilter
{
    private static readonly string[] Keys = { "SuccessMessage", "SuccessMassage", "ErrorMessage" };

    private readonly IStringLocalizer<SharedResource> _localizer;

    public LocalizedTempDataFilter(IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
    }

    // A message can be set before the action runs (it came from the previous request through a
    // redirect) or by the action itself (it returns its view in the same request), so both
    // passes localize, each once per request.
    public void OnActionExecuting(ActionExecutingContext context) => Localize(context, "executing");

    public void OnActionExecuted(ActionExecutedContext context) => Localize(context, "executed");

    // The result pass is the last chance: whatever the action put in TempData is there now.
    public void OnResultExecuting(ResultExecutingContext context) => Localize(context, "result");

    public void OnResultExecuted(ResultExecutedContext context) { }

    private void Localize(FilterContext context, string pass)
    {
        var flag = "__LocalizedTempData_" + pass;
        if (context.HttpContext.Items[flag] is true)
            return;

        ITempDataDictionary? data = context switch
        {
            ActionExecutingContext executing => executing.Controller is Controller controller ? controller.TempData : null,
            ActionExecutedContext executed => executed.Controller is Controller done ? done.TempData : null,
            ResultExecutingContext resulting => resulting.Controller is Controller result ? result.TempData : null,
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

        context.HttpContext.Items[flag] = true;
    }
}
