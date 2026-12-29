using GymManagementSystem.BLL.Services.RecycleBinServices.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using GymManagementSystem.PL;

namespace GymManagementSystem.MVC.Controllers;

[Authorize(Roles = "SuperAdmin , Admin")]
public class RecycleBinController : Controller
{
    private readonly IRecycleBinService _recycleBinService;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public RecycleBinController(IRecycleBinService recycleBinService, IStringLocalizer<SharedResource> localizer)
    {
        _recycleBinService = recycleBinService;
        _localizer = localizer;
    }

    /// <summary>Restore failures come back as English sentences; show them in the page language.</summary>
    private string LocalizedError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
            return string.Empty;
        var localized = _localizer[error];
        return localized.ResourceNotFound ? error : localized.Value;
    }

    public async Task<IActionResult> Index(string? q)
    {
        ViewData["Search"] = q;
        var model = await _recycleBinService.GetDeletedRecordsAsync(q);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Restore(string type, string id)
    {
        var result = await _recycleBinService.RestoreAsync(type, id);
        if (result.Success)
            TempData["SuccessMessage"] = "Record restored.";
        else
            TempData["ErrorMessage"] = LocalizedError(result.error);
        return RedirectToAction(nameof(Index));
    }
}
