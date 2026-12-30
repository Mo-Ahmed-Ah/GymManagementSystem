using FluentValidation;
using GymManagementSystem.BLL.Services.MembersSessionBookingServices.Interfaces;
using GymManagementSystem.BLL.Services.MembersServices.Interfaces;
using GymManagementSystem.BLL.Services.SessionsServices.Interfaces;
using GymManagementSystem.BLL.Services.TrainersServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using GymManagementSystem.BLL.ViewModels.SessionBookingViewModel;
using GymManagementSystem.BLL.ViewModels.SessionViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using GymManagementSystem.PL;
using System.Security.Claims;

namespace GymManagementSystem.PL.Controllers;

[Authorize]
public class BookingController : Controller
{
    private readonly IValidator<CreateSessionBookingViewModel> _createSessionBookingValidator;
    private readonly IMembersSessionBookingServices _membersSessionBookingServices;
    private readonly ISessionsServices _sessionsServices;
    private readonly IMemberServices _memberServices;
    private readonly ITrainersServices _trainersServices;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public BookingController(
        IMembersSessionBookingServices membersSessionBookingServices,
        ISessionsServices sessionsServices,
        IMemberServices memberServices,
        ITrainersServices trainersServices,
        IValidator<CreateSessionBookingViewModel> createSessionBookingValidator,
        IStringLocalizer<SharedResource> localizer)
    {
        _localizer = localizer;
        _membersSessionBookingServices = membersSessionBookingServices;
        _sessionsServices = sessionsServices;
        _memberServices = memberServices;
        _trainersServices = trainersServices;
        _createSessionBookingValidator = createSessionBookingValidator;
    }

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        int? trainerId = null;
        if (User.IsInRole("Trainer"))
        {
            trainerId = await CurrentTrainerIdAsync();
            if (trainerId is null)
                return Forbid();
        }

        var result = await _sessionsServices.GetSessionsPageAsync(
            includeDeletedTrainerSessions: false, q, page, 12, trainerId);

        // A member books themselves, so the list needs to know which cards are already theirs:
        // those show Cancel, the rest show Book.
        if (User.IsInRole("Member") && CurrentUserId is not null)
        {
            var myMemberId = await _memberServices.GetMemberIdForUserAsync(CurrentUserId);
            ViewBag.MyMemberId = myMemberId;
            ViewBag.MySessionIds = await _membersSessionBookingServices.GetBookedSessionIdsAsync(myMemberId);

            var mineResult = await _membersSessionBookingServices.GetMemberBookingsAsync(myMemberId);
            ViewBag.MyBookings = mineResult.Success && mineResult.Value is not null
                ? mineResult.Value
                : Enumerable.Empty<GymManagementSystem.BLL.ViewModels.SessionViewModels.SessionViewModel>();
        }

        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error ?? _localizer["Sessions could not be loaded."].Value;
            return View(new GymManagementSystem.BLL.Common.PagedList<SessionViewModel>());
        }

        return View(result.Value);
    }

    /// <summary>The member's own sessions page: what he can still book, with one click on the card.
    /// Sessions that are full or already started say so instead of offering a button that fails.</summary>
    [Authorize(Roles = "Member")]
    public async Task<IActionResult> Bookable(string? q, int page = 1)
    {
        var result = await _sessionsServices.GetSessionsPageAsync(false, q, page, 12);

        if (CurrentUserId is not null)
        {
            var myMemberId = await _memberServices.GetMemberIdForUserAsync(CurrentUserId);
            ViewBag.MyMemberId = myMemberId;
            ViewBag.MySessionIds = await _membersSessionBookingServices.GetBookedSessionIdsAsync(myMemberId);
        }

        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error ?? _localizer["Sessions could not be loaded."].Value;
            return View(new GymManagementSystem.BLL.Common.PagedList<GymManagementSystem.BLL.ViewModels.SessionViewModels.SessionViewModel>());
        }

        return View(result.Value);
    }

    [Authorize(Roles = "SuperAdmin , Admin , Trainer")]
    public async Task<IActionResult> GetMembersForOngoingSessions(int? sessionId)
    {
        if (!await CanSeeSessionMembersAsync(sessionId))
            return Forbid();

        var result = await _membersSessionBookingServices.GetAllSessionBookingAsync(sessionId: sessionId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }

    [Authorize(Roles = "SuperAdmin , Admin , Trainer")]
    public async Task<IActionResult> GetMembersForUpcomingSession(int? sessionId)
    {
        if (!await CanSeeSessionMembersAsync(sessionId))
            return Forbid();

        var result = await _membersSessionBookingServices.GetAllSessionBookingAsync(sessionId: sessionId);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.error;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Value);
    }

    [Authorize(Roles = "SuperAdmin , Admin , Member")]
    public async Task<IActionResult> Create(int? sessionId)
    {
        if (sessionId is null || sessionId == 0)
        {
            TempData["ErrorMessage"] = _localizer["Choose a session from the list first, then book the member into it."].Value;
            return RedirectToAction(nameof(Index));
        }

        // A member who is already booked is told plainly instead of being shown a form with no
        // member left to choose.
        if (User.IsInRole("Member") && CurrentUserId is not null)
        {
            var myMemberId = await _memberServices.GetMemberIdForUserAsync(CurrentUserId);
            var mine = await _membersSessionBookingServices.GetBookedSessionIdsAsync(myMemberId);
            if (mine.Contains(sessionId.Value))
            {
                TempData["ErrorMessage"] = _localizer["You are already booked into this session."].Value;
                return RedirectToAction(nameof(Index));
            }
        }

        var result = await _membersSessionBookingServices.GetMembersForBookingSession(sessionId, CurrentMemberUserId());
        if (!result.Success || result.Value is null)
        {
            TempData["ErrorMessage"] = result.error ?? _localizer["This session can not be booked right now."].Value;
            return RedirectToAction(nameof(Index));
        }

        LoadBookingFormLists(result.Value, sessionId);
        return View();
    }

    /// <summary>A member books himself with one click from the session card: no form, no picker.
    /// Every refusal (no membership, full, started, already booked, clashing booking) comes back
    /// on the bookings page as the answer to that click.</summary>
    [Authorize(Roles = "Member")]
    [HttpPost]
    public async Task<IActionResult> Book(int sessionId)
    {
        if (CurrentUserId is null)
            return Forbid();

        var myMemberId = await _memberServices.GetMemberIdForUserAsync(CurrentUserId);
        if (myMemberId is null)
        {
            TempData["ErrorMessage"] = _localizer["Your member profile was not found."].Value;
            return RedirectToAction(nameof(Index));
        }

        var result = await _membersSessionBookingServices.BookForMemberAsync(myMemberId, sessionId);
        if (result.Success)
        {
            TempData["SuccessMassage"] = _localizer["Booking created successfully."].Value;
            return RedirectToAction(nameof(Index));
        }

        var error = result.error ?? string.Empty;
        if (error.StartsWith("Clash|", StringComparison.Ordinal))
        {
            var parts = error.Split('|');
            TempData["ErrorMessage"] = string.Format(
                _localizer["You already have a booking on {0} from {1} to {2}, and the two overlap."].Value,
                parts.Length > 1 ? parts[1] : string.Empty,
                parts.Length > 2 ? parts[2] : string.Empty,
                parts.Length > 3 ? parts[3] : string.Empty);
        }
        else
        {
            TempData["ErrorMessage"] = error;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "SuperAdmin , Admin , Member")]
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

        // A member may only book themselves; staff may book anyone.
        if (User.IsInRole("Member") && !await MemberIsCurrentUserAsync(model.MemberId))
        {
            TempData["ErrorMessage"] = _localizer["You can only book yourself into a session."].Value;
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
        TempData["SuccessMassage"] = _localizer["Booking created successfully."].Value;

        // The per-session attendee list is staff-only, so sending a member there right after
        // a successful booking dropped them on an Access Denied page. Members go back to
        // their own bookings list; staff keep the attendee list they came from.
        if (User.IsInRole("Member"))
            return RedirectToAction(nameof(Index));

        return RedirectToAction(nameof(GetMembersForUpcomingSession), new { sessionId = model.SessionId });
    }

    [Authorize(Roles = "SuperAdmin , Admin , Member")]
    [HttpPost]
    public async Task<IActionResult> Cancel(int? memberId, int? sessionId)
    {
        // A member may only cancel their own booking.
        if (User.IsInRole("Member") && !await MemberIsCurrentUserAsync(memberId))
            return Forbid();

        var result = await _membersSessionBookingServices.CancelSessionBooking(memberId, sessionId);
        if (!result.Success)
            TempData["ErrorMessage"] = result.error;
        else
            TempData["SuccessMassage"] = _localizer["Booking cancelled successfully."].Value;

        if (User.IsInRole("Member"))
            return RedirectToAction(nameof(Index));

        return RedirectToAction(nameof(GetMembersForUpcomingSession), new { sessionId = sessionId });
    }

    [Authorize(Roles = "SuperAdmin , Admin , Trainer")]
    [HttpPost]
    public async Task<IActionResult> Attended(int? memberId, int? sessionId)
    {
        // A trainer may only mark attendance on their own sessions.
        if (!await CanSeeSessionMembersAsync(sessionId))
            return Forbid();

        var result = await _membersSessionBookingServices.MarkAttend(memberId, sessionId);
        if (!result.Success)
            TempData["ErrorMessage"] = result.error;
        else
            TempData["SuccessMassage"] = _localizer["Attendance recorded."].Value;
        return RedirectToAction(nameof(GetMembersForOngoingSessions), new { sessionId = sessionId });
    }

    /// <summary>
    /// Admin and SuperAdmin only: take back an attendance mark that was made by mistake.
    /// Trainers can mark attendance on their own sessions but cannot undo it.
    /// </summary>
    [Authorize(Roles = "SuperAdmin , Admin")]
    [HttpPost]
    public async Task<IActionResult> UndoAttendance(int? memberId, int? sessionId)
    {
        var result = await _membersSessionBookingServices.MarkAttend(memberId, sessionId);
        if (!result.Success)
            TempData["ErrorMessage"] = result.error;
        else
            TempData["SuccessMassage"] = _localizer["Attendance undone."].Value;
        return RedirectToAction(nameof(GetMembersForOngoingSessions), new { sessionId = sessionId });
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private string? CurrentMemberUserId()
        => User.IsInRole("Member") ? CurrentUserId : null;

    private async Task<int?> CurrentTrainerIdAsync()
        => User.IsInRole("Trainer") ? await _trainersServices.GetTrainerIdByUserIdAsync(CurrentUserId) : null;

    private async Task<bool> MemberIsCurrentUserAsync(int? memberId)
    {
        if (memberId is null || CurrentUserId is null)
            return false;
        return await _memberServices.IsMemberOwnedByUserAsync(memberId.Value, CurrentUserId);
    }

    /// <summary>
    /// Staff may see any session's member list; a trainer only their own session.
    /// </summary>
    private async Task<bool> CanSeeSessionMembersAsync(int? sessionId)
    {
        if (User.IsInRole("SuperAdmin") || User.IsInRole("Admin"))
            return true;

        if (!User.IsInRole("Trainer"))
            return false;

        var trainerId = await CurrentTrainerIdAsync();
        if (trainerId is null)
            return false;

        return await _sessionsServices.GetSessionTrainerIdAsync(sessionId) == trainerId;
    }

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
