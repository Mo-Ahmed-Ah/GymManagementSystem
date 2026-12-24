using FluentValidation;
using GymManagementSystem.BLL.Services.AttachmentServices.Interfaces;
using GymManagementSystem.BLL.Services.MembersServices.Interfaces;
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
    public MembersController(IMemberServices memberServices, IAttachmentServices attachmentServices, IValidator<CreateMemberViewModel> validationResult, IValidator<MemberToUpdateViewModel> validationResultUpdate)
    {
        _memberServices = memberServices;
        _attachmentServices = attachmentServices;
        this.validationResult = validationResult;
        this.validationResultUpdate = validationResultUpdate;
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    public async Task<IActionResult> Index()
    {
        var result = await _memberServices.GetMemoriesAsync();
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
            }
            return View(model);
        }
        var result = await _memberServices.AddMemberAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Member created successfully.";
            return RedirectToAction(nameof(Index));
        }
        TempData["ErrorMessage"] = result.error;
        return View(model);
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
        if (!result.Success)
            return NotFound();

        var file = _attachmentServices.GetAsync(result.Value!.Photo!, "MemberPhotos");
        if (file == null)
            return NotFound();
        return File(file.Value.stream, file.Value.contentType);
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
            }
            return View(model);
        }

        var result = await _memberServices.UpdateMemberAsync(model);
        if (result.Success)
        {
            TempData["SuccessMessage"] = "Member Updated successfully.";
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
