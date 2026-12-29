using FluentValidation;
using GymManagementSystem.BLL.Services.PlansServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.PlanViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GymManagementSystem.MVC.Models;

namespace GymManagementSystem.MVC.Controllers;

[Authorize]
public class PlansController : Controller
{
    private readonly IValidator<PlanToCreateViewModel> _planToCreateValidator;
    private readonly IValidator<PlanToUpdateViewModel> _planToUpdateValidator;
    private readonly IPlanServices _planServices;
    public PlansController(IPlanServices planServices, IValidator<PlanToCreateViewModel> planToCreateValidator, IValidator<PlanToUpdateViewModel> planToUpdateValidator)
    {
        _planServices = planServices;
        _planToCreateValidator = planToCreateValidator;
        _planToUpdateValidator = planToUpdateValidator;
    }
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var result = await _planServices.GetPlansPageAsync(q, page, 12);
        if (result.Success)
            return View(result.Value);
        return RedirectToAction(nameof(Index), nameof(HomeController));
    }
    public async Task<IActionResult> Details(int? id)
    {
        var result = await _planServices.GetPlanDetailsAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public IActionResult Create() => View();
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(PlanToCreateViewModel model)
    {
        var validationResult = await _planToCreateValidator.ValidateAsync(model);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return View(model);
        }
        var result = await _planServices.CreatePlanAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Plan Created successfully.";
            return RedirectToAction(nameof(Index));
        }

        TempData["ErrorMessage"] = result.error;
        return View(model);
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        var result = await _planServices.GetPlanToUpdateAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> Edit(PlanToUpdateViewModel model)
    {
        var validationResult = await _planToUpdateValidator.ValidateAsync(model);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return View(model);
        }
        var result = await _planServices.UpdatePlanAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Plan Updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        TempData["ErrorMessage"] = result.error;
        return View(model);
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        var result = await _planServices.GetPlanDetailsAsync(id);
        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }

        return View(new DeleteConfirmationViewModel
        {
            Id = id!.Value,
            Title = result.Value.Name,
            Subtitle = result.Value.Description
        });
    }

    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var result = await _planServices.DeletePlanAsync(id);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Plan deleted. You can restore it from the Recycle Bin.";
            return RedirectToAction(nameof(Index));
        }

        TempData["ErrorMessage"] = result.error;
        return RedirectToAction(nameof(Delete), new { id });
    }

    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int? id)
    {
        var result = await _planServices.UpdatePlanSatus(id);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Plan Status Updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        TempData["ErrorMessage"] = result.error;
        return RedirectToAction(nameof(Index));
    }

}
