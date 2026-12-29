using FluentValidation;
using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.Services.AccountProvisioningServices.Interfaces;
using GymManagementSystem.BLL.Services.AttachmentServices.Interfaces;
using GymManagementSystem.BLL.Services.TrainersServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;
using GymManagementSystem.BLL.ViewModels.TrainerViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using GymManagementSystem.DAL.Models;
using Microsoft.AspNetCore.Mvc;
using GymManagementSystem.MVC.Models;

namespace GymManagementSystem.PL.Controllers;

[Authorize]
public class TrainersController : Controller
{
    private readonly IValidator<CreateTrainerViewModel> _createTrainerValidator;
    private readonly IValidator<TrainerToUpdateViewModel> _updateTrainerValidator;
    private readonly ITrainersServices _trainerServices;
    private readonly IAccountProvisioningService _accountProvisioningService;
    private readonly IAttachmentServices _attachmentServices;
    private readonly UserManager<ApplicationUser> _userManager;
    private const string PhotoFolder = "TrainerPhotos";
    public TrainersController(ITrainersServices trainerServices, IAccountProvisioningService accountProvisioningService, IValidator<TrainerToUpdateViewModel> updateTrainerValidator, IValidator<CreateTrainerViewModel> createTrainerValidator, IAttachmentServices attachmentServices, UserManager<ApplicationUser> userManager)
    {
        _attachmentServices = attachmentServices;
        _userManager = userManager;
        _trainerServices = trainerServices;
        _accountProvisioningService = accountProvisioningService;
        _updateTrainerValidator = updateTrainerValidator;
        _createTrainerValidator = createTrainerValidator;
    }
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var result = await _trainerServices.GetTrainersPageAsync(q, page, 12);
        if (!result.Success)
        {
            if (result.Kind != ResultKind.NotFound)
                TempData["ErrorMessage"] = result.error;
            return View();
        }
        return View(result.Value);
    }
    public async Task<IActionResult> Details(int? id)
    {
        var result = await _trainerServices.GetTrainerDetailsAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public IActionResult Create()
    {
        return View();
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateTrainerViewModel model)
    {
        var validationResult = await _createTrainerValidator.ValidateAsync(model);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                if (error.ErrorCode == "DuplicateDeleted")
                    ViewData["RestoreHint"] = true;
            }
            return View(model);
        }
        var result = await _trainerServices.AddTrainerAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Trainer Created Successfully.";
            var login = await _accountProvisioningService.EnsureTrainerAccountAsync(result.Value);
            if (!login.Success || login.Value is null)
                TempData["ErrorMessage"] = "The record was saved, but no login was created: " + login.error;
            else
                SetLoginMessages(login.Value);
            return RedirectToAction(nameof(Index));
        }
        TempData["ErrorMessage"] = result.error;
        return View(model);
    }

    /// <summary>
    /// Creates (or links) the login account for an existing trainer that does not have one yet.
    /// </summary>
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> CreateLogin(int id)
    {
        var result = await _accountProvisioningService.EnsureTrainerAccountAsync(id);
        if (!result.Success || result.Value is null)
            TempData["ErrorMessage"] = result.error;
        else
            SetLoginMessages(result.Value);

        return RedirectToAction(nameof(Details), new { id });
    }

    private void SetLoginMessages(ProvisionedLoginViewModel login)
    {
        TempData["NewLoginEmail"] = login.Email;
        TempData["NewLoginRole"] = login.Role;
        TempData["NewLoginLinked"] = login.LinkedExistingAccount;
        if (!string.IsNullOrWhiteSpace(login.Password))
            TempData["NewLoginPassword"] = login.Password;
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        var result = await _trainerServices.GetTrainerToUpdateAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }

        var model = result.Value!;
        var userId = await _trainerServices.GetTrainerApplicationUserIdAsync(model.Id);
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var user = await _userManager.FindByIdAsync(userId);
            model.Photo = user?.Photo;
        }

        return View(model);
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> Edit(TrainerToUpdateViewModel model)
    {
        var validationResult = await _updateTrainerValidator.ValidateAsync(model);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                if (error.ErrorCode == "DuplicateDeleted")
                    ViewData["RestoreHint"] = true;
            }
            return View(model);
        }
        var photoError = ValidateTrainerPhoto(model.PhotoFile);
        if (photoError is not null)
        {
            ModelState.AddModelError(nameof(model.PhotoFile), photoError);
            return View(model);
        }

        var result = await _trainerServices.UpdateTrainerAsync(model);
        if (result.Success)
        {
            await ApplyTrainerPhotoAsync(model);
            TempData["SuccessMessage"] = "Trainer Updated Successfully.";
            var sync = await _accountProvisioningService.SyncTrainerAccountAsync(model.Id);
            if (!sync.Success)
                TempData["ErrorMessage"] = "Trainer updated, but the login was not updated: " + sync.error;
            return RedirectToAction(nameof(Index));
        }
        TempData["ErrorMessage"] = result.error;
        return View(model);
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null || id == 0)
            return RedirectToAction(nameof(Index));

        var result = await _trainerServices.GetTrainerDetailsAsync(id);
        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }

        return View(new DeleteConfirmationViewModel
        {
            Id = id.Value,
            Title = result.Value.Name,
            Subtitle = result.Value.Email
        });
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var result = await _trainerServices.DeleteTrainerAsync(id);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Trainer Delete Successfully.";
            return RedirectToAction(nameof(Index));
        }
        TempData["ErrorMessage"] = result.error;
        return RedirectToAction(nameof(Index));
    }

    private static string? ValidateTrainerPhoto(IFormFile? file)
    {
        if (file is null || file.Length == 0) { return null; }
        if (file.Length > 5 * 1024 * 1024) { return "The picture is larger than 5 MB. Choose a smaller one."; }
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".gif"))
        { return "Only JPG, PNG or GIF pictures can be used."; }
        return null;
    }

    /// <summary>The picture lives on the trainer's login account, which is what the navbar reads.</summary>
    private async Task ApplyTrainerPhotoAsync(TrainerToUpdateViewModel model)
    {
        if (model.PhotoFile is null && !model.RemovePhoto) { return; }

        var userId = await _trainerServices.GetTrainerApplicationUserIdAsync(model.Id);
        if (string.IsNullOrWhiteSpace(userId)) { return; }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) { return; }

        var previous = user.Photo;
        string? uploaded = null;
        if (model.PhotoFile is not null && model.PhotoFile.Length > 0)
        {
            uploaded = await _attachmentServices.UploadFile(
                model.PhotoFile.OpenReadStream(), model.PhotoFile.FileName, PhotoFolder);
        }

        user.Photo = uploaded;
        var saved = await _userManager.UpdateAsync(user);
        if (!saved.Succeeded && uploaded is not null)
        {
            await _attachmentServices.DeleteAsync(uploaded, PhotoFolder);
            return;
        }

        if (!string.IsNullOrWhiteSpace(previous))
            await _attachmentServices.DeleteAsync(previous, PhotoFolder);
    }

    /// <summary>Serves a trainer's picture, or the default avatar when there is none.</summary>
    public async Task<IActionResult> GetPicture(int? id)
    {
        var userId = await _trainerServices.GetTrainerApplicationUserIdAsync(id);
        var user = string.IsNullOrWhiteSpace(userId) ? null : await _userManager.FindByIdAsync(userId);
        var photo = user?.Photo;
        if (!string.IsNullOrWhiteSpace(photo))
        {
            var file = _attachmentServices.GetAsync(photo, "TrainerPhotos");
            if (file is not null)
                return File(file.Value.stream, file.Value.contentType);
        }

        var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "default-avatar.svg");
        if (!System.IO.File.Exists(path))
            return NotFound();
        return File(System.IO.File.ReadAllBytes(path), "image/svg+xml");
    }
}
