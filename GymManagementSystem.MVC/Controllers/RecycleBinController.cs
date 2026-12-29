using GymManagementSystem.BLL.Services.RecycleBinServices.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagementSystem.MVC.Controllers;

[Authorize(Roles = "SuperAdmin , Admin")]
public class RecycleBinController : Controller
{
    private readonly IRecycleBinService _recycleBinService;

    public RecycleBinController(IRecycleBinService recycleBinService)
    {
        _recycleBinService = recycleBinService;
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
            TempData["ErrorMessage"] = result.error;
        return RedirectToAction(nameof(Index));
    }
}
