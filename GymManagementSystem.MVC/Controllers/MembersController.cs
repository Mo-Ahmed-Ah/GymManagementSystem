using FluentValidation;
using GymManagementSystem.BLL.Services.AccountProvisioningServices.Interfaces;
using GymManagementSystem.BLL.Services.AttachmentServices.Interfaces;
using GymManagementSystem.BLL.Services.MembersServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using GymManagementSystem.MVC.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GymManagementSystem.MVC.Models;

namespace GymManagementSystem.PL.Controllers;

[Authorize]
public class MembersController : Controller
{
    private readonly IValidator<CreateMemberViewModel> validationResult;
    private readonly IValidator<MemberToUpdateViewModel> validationResultUpdate;
    private readonly IAttachmentServices _attachmentServices;
    private readonly IMemberServices _memberServices;
    private readonly IAccountProvisioningService _accountProvisioningService;
    public MembersController(IMemberServices memberServices, IAttachmentServices attachmentServices, IAccountProvisioningService accountProvisioningService, IValidator<CreateMemberViewModel> validationResult, IValidator<MemberToUpdateViewModel> validationResultUpdate)
    {
        _memberServices = memberServices;
        _attachmentServices = attachmentServices;
        _accountProvisioningService = accountProvisioningService;
        this.validationResult = validationResult;
        this.validationResultUpdate = validationResultUpdate;
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var result = await _memberServices.GetMembersPageAsync(q, page, 12);
        if (result.Success)
            return View(result.Value);
        return RedirectToAction(nameof(Index), nameof(HomeController));
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public IActionResult Create()
    {
        return View();
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateMemberViewModel model)
    {
        var validationResult = await this.validationResult.ValidateAsync(model);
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
        var result = await _memberServices.AddMemberAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Member created successfully.";
            var login = await _accountProvisioningService.EnsureMemberAccountAsync(result.Value);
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
    /// Creates (or links) the login account for an existing member that does not have one yet.
    /// </summary>
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> CreateLogin(int id)
    {
        var result = await _accountProvisioningService.EnsureMemberAccountAsync(id);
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
    [Authorize(Roles = "SuperAdmin , Admin , Member , Trainer")]
    public async Task<IActionResult> Details(int? id)
    {
        if (!await CanManageMemberAsync(id))
            return Forbid();

        var result = await _memberServices.GetMemberDetailsAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }
    [Authorize(Roles = "SuperAdmin , Admin , Member , Trainer")]
    public async Task<IActionResult> GetPicture(int? id)
    {
        var result = await _memberServices.GetMemberDetailsAsync(id);
        if (result.Success && result.Value is not null && !string.IsNullOrWhiteSpace(result.Value.Photo))
        {
            var file = _attachmentServices.GetAsync(result.Value.Photo, "MemberPhotos");
            if (file != null)
                return File(file.Value.stream, file.Value.contentType);
        }

        return DefaultAvatar();
    }

    private IActionResult DefaultAvatar()
    {
        var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "default-avatar.svg");
        if (!System.IO.File.Exists(path))
            return NotFound();
        return File(System.IO.File.ReadAllBytes(path), "image/svg+xml");
    }
    [Authorize(Roles = "SuperAdmin , Admin , Member , Trainer")]
    public async Task<IActionResult> HealthRecordDetails(int? id)
    {
        if (!await CanManageMemberAsync(id))
            return Forbid();

        var result = await _memberServices.GetHealthRecordDetailsAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }
    [Authorize(Roles = "SuperAdmin , Admin , Member")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (!await CanManageMemberAsync(id))
            return Forbid();

        var result = await _memberServices.GetMemberToUpdateAsync(id);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }
    [Authorize(Roles = "SuperAdmin , Admin , Member")]
    [HttpPost]
    public async Task<IActionResult> Edit(MemberToUpdateViewModel model)
    {
        if (!await CanManageMemberAsync(model.Id))
            return Forbid();

        var validationResult = await this.validationResultUpdate.ValidateAsync(model);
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

        var result = await _memberServices.UpdateMemberAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Member Updated successfully.";
            var sync = await _accountProvisioningService.SyncMemberAccountAsync(model.Id);
            if (!sync.Success)
                TempData["ErrorMessage"] = "Member updated, but the login was not updated: " + sync.error;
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

        var result = await _memberServices.GetMemberDetailsAsync(id);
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

        var result = await _memberServices.DeleteMemberAsync(id);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Member delete successfully.";
            return RedirectToAction(nameof(Index));
        }
        TempData["ErrorMessage"] = result.error;
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> CanManageMemberAsync(int? memberId)
    {
        if (User.IsInRole("SuperAdmin") || User.IsInRole("Admin"))
            return true;
        if (memberId == null || memberId == 0 || !User.IsInRole("Member"))
            return false;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId != null && await _memberServices.IsMemberOwnedByUserAsync(memberId.Value, userId);
    }

}
