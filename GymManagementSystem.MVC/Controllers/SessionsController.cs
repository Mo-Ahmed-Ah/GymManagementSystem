using FluentValidation;
using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.Services.CategoriesServices.Interfaces;
using GymManagementSystem.BLL.Services.SessionsServices.Interfaces;
using GymManagementSystem.BLL.Services.TrainersServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.SessionViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using GymManagementSystem.MVC.Models;

namespace GymManagementSystem.PL.Controllers;

[Authorize]
public class SessionsController : Controller
{
    private readonly ISessionsServices _sessionServices;
    private readonly ITrainersServices _trainerServices;
    private readonly ICategoryServices _categoryServices;
    private readonly IValidator<CreateSessionViewModel> _createSessionValidator;
    private readonly IValidator<UpdateSessionViewModel> _updateSessionValidator;
    public SessionsController(ISessionsServices sessionServices, ITrainersServices trainerServices, ICategoryServices categoryServices, IValidator<UpdateSessionViewModel> updateSessionValidator, IValidator<CreateSessionViewModel> createSessionValidator)
    {
        _sessionServices = sessionServices;
        _trainerServices = trainerServices;
        _categoryServices = categoryServices;
        _updateSessionValidator = updateSessionValidator;
        _createSessionValidator = createSessionValidator;
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public async Task<IActionResult> Edit(int? sessionId)
    {
        var result = await _sessionServices.GetSessionToUpdateAsync(sessionId);
        if (result.Success)
        {
            await LodaingTrainersAndCategoriesForSelectedListAsync(result.Value.TrainerId, result.Value.CategoryId);
            return View(result.Value);
        }
        TempData["ErrorMessage"] = result.error;
        return RedirectToAction(nameof(Index));
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> Edit(UpdateSessionViewModel model)
    {
        var validationResult = await _updateSessionValidator.ValidateAsync(model);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return View(model);
        }
        var result = await _sessionServices.UpdateSessionAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Session Updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        if (result.Kind == ResultKind.Conflict)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        TempData["ErrorMessage"] = result.error;
        return View(model);
    }
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var includeDeletedTrainerSessions = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
        var result = await _sessionServices.GetSessionsPageAsync(includeDeletedTrainerSessions, q, page, 12);
        return View(result.Value);
    }
    public async Task<IActionResult> Details(int? sessionId)
    {
        var result = await _sessionServices.GetSessionDetailsAsync(sessionId);
        if (result.Success)
        {
            return View(result.Value);
        }
        TempData["ErrorMessage"] = result.error;
        return RedirectToAction(nameof(Index));
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public async Task<IActionResult> Create()
    {
        await LodaingTrainersAndCategoriesForSelectedListAsync();
        return View();
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateSessionViewModel model)
    {
        var validationResult = await _createSessionValidator.ValidateAsync(model);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return View(model);
        }
        var result = await _sessionServices.CreateSeassionAsync(model);

        if (result.Success)
        {
            TempData["SuccessMessage"] = "Session Created successfully.";
            return RedirectToAction(nameof(Index));
        }
        await LodaingTrainersAndCategoriesForSelectedListAsync();
        TempData["ErrorMessage"] = result.error;
        return View(model);
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public async Task<IActionResult> Delete(int? sessionId)
    {
        if (sessionId == null || sessionId == 0)
        {
            TempData["ErrorMessage"] = "No session was selected. Open a session from the list and use its delete button.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _sessionServices.GetSessionDetailsAsync(sessionId);
        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }

        return View(new DeleteConfirmationViewModel
        {
            Id = sessionId.Value,
            Title = result.Value.Description,
            Subtitle = $"{result.Value.CategoryName} - {result.Value.TrainerName}"
        });
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> DeleteConfirmed(int? sessionId)
    {
        var result = await _sessionServices.DeleteSessionAsync(sessionId);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Session deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
        if (result.Kind == ResultKind.Conflict)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        await LodaingTrainersAndCategoriesForSelectedListAsync();
        TempData["ErrorMessage"] = result.error;
        return RedirectToAction(nameof(Index));
    }
    #region Helper Methods
    [Authorize(Roles = "SuperAdmin , Admin")]
    private async Task LodaingTrainersAndCategoriesForSelectedListAsync(int? trainerId = null, int? categoryId = null)
    {
        ViewBag.Trainers = new SelectList((await _trainerServices.GetTrainersForDropDownListAsync()).Value, "Id", "Name", trainerId);
        ViewBag.Categories = new SelectList((await _categoryServices.GetCategoriesForDropDownListAsync()).Value, "Id", "CategoryName", categoryId);
    }
    #endregion
}
