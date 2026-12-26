using FluentValidation;
using GymManagementSystem.BLL.Services.MembersSessionBookingServices.Interfaces;
using GymManagementSystem.BLL.Services.MembersServices.Interfaces;
using GymManagementSystem.BLL.Services.SessionsServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using GymManagementSystem.BLL.ViewModels.SessionBookingViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace GymManagementSystem.PL.Controllers;

[Authorize]
public class BookingController : Controller
{
    private readonly IValidator<CreateSessionBookingViewModel> _createSessionBookingValidator;
    private readonly IMembersSessionBookingServices _membersSessionBookingServices;
    private readonly ISessionsServices _sessionsServices;
    private readonly IMemberServices _memberServices;

    public BookingController(IMembersSessionBookingServices membersSessionBookingServices, ISessionsServices sessionsServices, IMemberServices memberServices, IValidator<CreateSessionBookingViewModel> createSessionBookingValidator)
    {
        _membersSessionBookingServices = membersSessionBookingServices;
        _sessionsServices = sessionsServices;
        _memberServices = memberServices;
        _createSessionBookingValidator = createSessionBookingValidator;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _sessionsServices.GetSessionsAsync();
        return View(result.Value);
    }

    public async Task<IActionResult> GetMembersForOngoingSessions(int? sessionId)
    {
        var result = await _membersSessionBookingServices.GetAllSessionBookingAsync(sessionId: sessionId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }
    public async Task<IActionResult> GetMembersForUpcomingSession(int? sessionId)
    {
        var result = await _membersSessionBookingServices.GetAllSessionBookingAsync(sessionId: sessionId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }
    public async Task<IActionResult> Create(int? sessionId)
    {
        if (sessionId is null || sessionId == 0)
        {
            TempData["ErrorMessage"] = "Choose a session from the list first, then book the member into it.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _membersSessionBookingServices.GetMembersForBookingSession(sessionId, CurrentMemberUserId());
        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error ?? "This session can not be booked right now.";
            return RedirectToAction(nameof(Index));
        }

        LoadBookingFormLists(result.Value, sessionId);
        return View();
    }
    [HttpPost]
    public async Task<IActionResult> Create(CreateSessionBookingViewModel model)
    {
        var validationResult = await _createSessionBookingValidator.ValidateAsync(model);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            await ReloadBookingFormListsAsync(model.SessionId);
            return View(model);
        }

        var currentUserId = CurrentMemberUserId();
        if (currentUserId is not null && !await _memberServices.IsMemberOwnedByUserAsync(model.MemberId, currentUserId))
        {
            TempData["ErrorMessage"] = "You can only book yourself into a session.";
            await ReloadBookingFormListsAsync(model.SessionId);
            return View(model);
        }
        var result = await _membersSessionBookingServices.CreateNewSessionBookingAsync(model);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            await ReloadBookingFormListsAsync(model.SessionId);
            return View(model);
        }
        TempData["SuccessMassage"] = "Booking Created Successflly";
        return RedirectToAction(nameof(GetMembersForUpcomingSession), new { sessionId = model.SessionId });
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> Cancel(int? memberId, int? sessionId)
    {
        var result = await _membersSessionBookingServices.CancelSessionBooking(memberId, sessionId);
        if (!result.Success)
            TempData["ErrorMessage"] = result.error;
        else
            TempData["SuccessMassage"] = "Booking Canceled Successflly";
        return RedirectToAction(nameof(GetMembersForUpcomingSession), new { id = sessionId });
    }
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> Attended(int? memberId, int? sessionId)
    {
        var result = await _membersSessionBookingServices.MarkAttend(memberId, sessionId);
        if (!result.Success)
            TempData["ErrorMessage"] = result.error;
        else
            TempData["SuccessMassage"] = "Attenddance Recorded";
        return RedirectToAction(nameof(GetMembersForOngoingSessions), new { sessionId = sessionId });
    }

    private string? CurrentMemberUserId()
        => User.IsInRole("Member") ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    private void LoadBookingFormLists(IEnumerable<MemberForDropDownListViewModel> members, int? sessionId)
    {
        ViewBag.Members = new SelectList(members, "Id", "Name");
        ViewBag.SessionId = sessionId;
    }

    private async Task ReloadBookingFormListsAsync(int? sessionId)
    {
        var result = await _membersSessionBookingServices.GetMembersForBookingSession(sessionId, CurrentMemberUserId());
        LoadBookingFormLists(result.Value ?? Enumerable.Empty<MemberForDropDownListViewModel>(), sessionId);
    }
}
