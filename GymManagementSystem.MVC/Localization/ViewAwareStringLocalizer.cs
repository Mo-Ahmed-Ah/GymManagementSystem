using System.Globalization;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;
using GymManagementSystem.PL;

namespace GymManagementSystem.MVC;

public sealed class ViewAwareStringLocalizer : IStringLocalizer, IViewContextAware
{
    private readonly IStringLocalizer _sharedLocalizer;
    private readonly IStringLocalizerFactory _localizerFactory;
    private readonly string _applicationName;
    private IStringLocalizer? _viewLocalizer;

    public ViewAwareStringLocalizer(IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _applicationName = typeof(Program).Assembly.GetName().Name!;
        _sharedLocalizer = localizerFactory.Create(typeof(SharedResource));
    }

    public LocalizedString this[string name] => FindString(name);

    public LocalizedString this[string name, params object[] arguments] => FindString(name, arguments);

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
    {
        var sharedStrings = _sharedLocalizer.GetAllStrings(includeParentCultures);
        var viewStrings = _viewLocalizer?.GetAllStrings(includeParentCultures) ?? [];

        return viewStrings.Concat(sharedStrings)
            .GroupBy(resource => resource.Name, StringComparer.Ordinal)
            .Select(group => group.First());
    }

    public IStringLocalizer WithCulture(CultureInfo culture) =>
        _localizerFactory.Create(typeof(SharedResource));

    public void Contextualize(ViewContext viewContext)
    {
        var viewPath = viewContext.View.Path.Replace('\\', '/');
        const string viewDirectory = "/Views/";
        var viewDirectoryIndex = viewPath.LastIndexOf(viewDirectory, StringComparison.OrdinalIgnoreCase);
        if (viewDirectoryIndex < 0 || !viewPath.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase))
        {
            _viewLocalizer = null;
            return;
        }

        var viewNameStart = viewDirectoryIndex + viewDirectory.Length;
        var viewNameLength = viewPath.Length - viewNameStart - ".cshtml".Length;
        var viewName = viewPath.Substring(viewNameStart, viewNameLength);
        var resourceName = $"Views.{viewName.Replace('/', '.')}";
        _viewLocalizer = _localizerFactory.Create(resourceName, _applicationName);
    }

    private LocalizedString FindString(string name, params object[]? arguments)
    {
        if (_viewLocalizer is not null)
        {
            var viewString = arguments is null
                ? _viewLocalizer[name]
                : _viewLocalizer[name, arguments];
            if (!viewString.ResourceNotFound)
            {
                return viewString;
            }
        }

        return arguments is null
            ? _sharedLocalizer[name]
            : _sharedLocalizer[name, arguments];
    }
}
