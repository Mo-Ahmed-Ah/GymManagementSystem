using AutoMapper;
using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.Services.MembersSessionBookingServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.MemberSessionViewModel;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using GymManagementSystem.BLL.ViewModels.SessionBookingViewModel;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;


namespace GymManagementSystem.BLL.Services.MembersSessionBookingServices.Classes;

public class MembersSessionBookingServices : IMembersSessionBookingServices
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public MembersSessionBookingServices(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }
    public async Task<Result<IEnumerable<MemberSessionViewModel>>> GetAllSessionBookingAsync(int? sessionId)
    {
        if (sessionId == null)
            return Result<IEnumerable<MemberSessionViewModel>>.Fail("The Session Id Is Null", ResultKind.ValidationFailed);
        var sessionBokkings = await _unitOfWork.SessionMembersRepository.GetSessionMemberBySessionId(sessionId.Value);
        return Result<IEnumerable<MemberSessionViewModel>>.Ok(_mapper.Map<IEnumerable<MemberSessionViewModel>>(sessionBokkings));
    }
    public async Task<Result> CreateNewSessionBookingAsync(CreateSessionBookingViewModel model)
    {
        if (model is null)
            return Result.Validation("The Model Is Null");

        var member = await _unitOfWork.MemberRepository.GetByIdAsync(model.MemberId);
        if (member is null)
            return Result.NotFound($"Member {model.MemberId} was not found.");

        var session = await _unitOfWork.SessionRepository.GetByIdAsync(model.SessionId);
        if (session is null)
            return Result.NotFound($"Session {model.SessionId} was not found.");

        if (session.StartDate <= DateTime.Now)
            return Result.Validation("A session that has started or ended cannot be booked.");

        var hasActiveMembership = await _unitOfWork.MembershipRepository.AnyAsync(
            m => m.MemberId == model.MemberId && m.CreatedAt <= DateTime.Now && m.EndDate > DateTime.Now);
        if (!hasActiveMembership)
            return Result.Validation("Member does not have an active membership.");

        var isAlreadyBooked = await _unitOfWork.SessionMembersRepository.AnyAsync(
            b => b.SessionId == model.SessionId && b.MemberId == model.MemberId);
        if (isAlreadyBooked)
            return Result.Validation("Session is already booked by this member.");

        var bookedSlots = await _unitOfWork.SessionRepository.GetCountOfBookedSlotsAsync(model.SessionId);
        if (bookedSlots >= session.Capacity)
            return Result.Validation("Session is full.");

        await _unitOfWork.SessionMembersRepository.AddAsync(_mapper.Map<MemberSession>(model));
        var result = await _unitOfWork.SaveChangesAsync();
        return result > 0 ? Result.Ok() : Result.Fail("Internal Server Error");
    }
    public async Task<Result> CancelSessionBooking(int? memberId, int? sessionId)
    {
        if (memberId == null)
            return Result.Validation("The Member Id Is Null");
        if (sessionId == null)
            return Result.Validation("The Session Id Is Null");
        var session = await _unitOfWork.SessionRepository.GetByIdAsync(sessionId.Value);
        if (session == null)
            return Result.NotFound($"Can Not Found Session With Id {sessionId}");
        if (session.StartDate <= DateTime.Now)
            return Result.Fail($"You Can Not Canel a Booking For A Session That Already {(session.EndDate > DateTime.Now ? "Started" : "Ended")}");
        var booking = await _unitOfWork.SessionMembersRepository.FristOrDefaultAsync(b => b.SessionId == sessionId && b.MemberId == memberId, tracking: true);
        if (booking == null)
            return Result.NotFound($"Can Not Found Bookin Belongs To Member With Id {memberId} And Session With Id {sessionId}");
        await _unitOfWork.SessionMembersRepository.DeleteAsync(booking);
        var result = await _unitOfWork.SaveChangesAsync() > 0;
        return result ? Result.Ok() : Result.Fail("Internal Server Error");
    }
    /// <summary>The sessions this member is already booked into, so the booking list can show
    /// Cancel instead of Book on those cards.</summary>
    public async Task<IReadOnlyCollection<int>> GetBookedSessionIdsAsync(int? memberId)
    {
        if (memberId is null)
            return Array.Empty<int>();

        var bookings = await _unitOfWork.SessionMembersRepository
            .GetAllAsync(b => b.MemberId == memberId.Value && !b.IsDeleted);

        return bookings.Select(b => b.SessionId).Distinct().ToList();
    }

    public async Task<Result> BookForMemberAsync(int? memberId, int? sessionId)
    {
        if (memberId is null)
            return Result.Validation("The Member Id Is Null");
        if (sessionId is null || sessionId == 0)
            return Result.Validation("Choose a session from the list first, then book the member into it.");

        var session = await _unitOfWork.SessionRepository.GetByIdAsync(sessionId.Value);
        if (session is null || session.IsDeleted)
            return Result.NotFound($"Session {sessionId} was not found.");

        if (session.StartDate <= DateTime.Now)
            return Result.Validation("A session that has started or ended cannot be booked.");

        var hasActiveMembership = await _unitOfWork.MembershipRepository.AnyAsync(
            m => m.MemberId == memberId.Value && m.CreatedAt <= DateTime.Now && m.EndDate > DateTime.Now);
        if (!hasActiveMembership)
            return Result.Validation("Member does not have an active membership.");

        var isAlreadyBooked = await _unitOfWork.SessionMembersRepository.AnyAsync(
            b => b.SessionId == session.Id && b.MemberId == memberId.Value);
        if (isAlreadyBooked)
            return Result.Validation("Session is already booked by this member.");

        var bookedSlots = await _unitOfWork.SessionRepository.GetCountOfBookedSlotsAsync(session.Id);
        if (bookedSlots >= session.Capacity)
            return Result.Validation("Session is full.");

        // Two bookings whose times overlap cannot both stand, whatever their start times are.
        var myBookings = await _unitOfWork.SessionMembersRepository
            .GetAllAsync(b => b.MemberId == memberId.Value && b.SessionId != session.Id && !b.IsDeleted);
        var otherIds = myBookings.Select(b => b.SessionId).Distinct().ToList();
        if (otherIds.Count > 0)
        {
            var others = await _unitOfWork.SessionRepository
                .GetAllAsync(s => otherIds.Contains(s.Id) && !s.IsDeleted);
            var clash = others.FirstOrDefault(s => s.StartDate < session.EndDate && s.EndDate > session.StartDate);
            if (clash is not null)
                return Result.Validation($"Clash|{clash.Description}|{clash.StartDate:dd/MM/yyyy hh:mm tt}|{clash.EndDate:hh:mm tt}");
        }

        await _unitOfWork.SessionMembersRepository.AddAsync(new MemberSession
        {
            MemberId = memberId.Value,
            SessionId = session.Id,
            BookingDays = 0,
            CreatedAt = DateTime.Now
        });
        return await _unitOfWork.SaveChangesAsync() > 0 ? Result.Ok() : Result.Fail("Internal Server Error");
    }

    public async Task<Result<IEnumerable<GymManagementSystem.BLL.ViewModels.SessionViewModels.SessionViewModel>>> GetMemberBookingsAsync(int? memberId)
    {
        if (memberId is null)
            return Result<IEnumerable<GymManagementSystem.BLL.ViewModels.SessionViewModels.SessionViewModel>>.Fail("The Member Id Is Null", ResultKind.ValidationFailed);

        var bookings = await _unitOfWork.SessionMembersRepository
            .GetAllAsync(b => b.MemberId == memberId.Value && !b.IsDeleted);
        var ids = bookings.Select(b => b.SessionId).Distinct().ToList();
        if (ids.Count == 0)
            return Result<IEnumerable<GymManagementSystem.BLL.ViewModels.SessionViewModels.SessionViewModel>>.Ok(Enumerable.Empty<GymManagementSystem.BLL.ViewModels.SessionViewModels.SessionViewModel>());

        var sessions = await _unitOfWork.SessionRepository
            .GetAllAsync(s => ids.Contains(s.Id) && !s.IsDeleted);
        var mapped = _mapper.Map<List<GymManagementSystem.BLL.ViewModels.SessionViewModels.SessionViewModel>>(sessions);
        // The mapper has no loaded category or trainer here, so the card would show nothing useful.
        var categories = await _unitOfWork.GetRepository<Category>().GetAllAsync();
        var trainers = await _unitOfWork.GetRepository<Trainer>().GetAllAsync();
        foreach (var card in mapped)
        {
            var session = sessions.First(s => s.Id == card.Id);
            card.CategoryName = categories.FirstOrDefault(c => c.Id == session.CategoryId)?.CategoryName ?? string.Empty;
            card.TrainerName = trainers.FirstOrDefault(t => t.Id == session.TrainerId)?.Name ?? string.Empty;
        }
        return Result<IEnumerable<GymManagementSystem.BLL.ViewModels.SessionViewModels.SessionViewModel>>.Ok(mapped);
    }

    public async Task<Result> MarkAttend(int? memberId, int? sessionId)
    {
        if (memberId == null)
            return Result.Validation("The Member Id Is Null");
        if (sessionId == null)
            return Result.Validation("The Session Id Is Null");
        var booking = await _unitOfWork.SessionMembersRepository.FristOrDefaultAsync(s => s.SessionId == sessionId && s.MemberId == memberId, tracking: true);
        if (booking == null)
            return Result.NotFound($"Can Not Found Bookin Belongs To Member With Id {memberId} And Session With Id {sessionId}");
        booking.IsAttned = !booking.IsAttned;
        booking.UpdateAt = DateTime.Now;
        await _unitOfWork.SessionMembersRepository.UpdateAsync(booking);
        if (await _unitOfWork.SaveChangesAsync() > 0)
            return Result.Ok();
        return Result.Fail("Internal Server Error");
    }
    public async Task<Result<IEnumerable<MemberForDropDownListViewModel>>> GetMembersForBookingSession(int? sessionId, string? restrictToUserId = null)
    {
        if (sessionId == null || sessionId == 0)
            return Result<IEnumerable<MemberForDropDownListViewModel>>.Fail("Choose a session first, then pick the member to book into it.", ResultKind.ValidationFailed);
        var bookedSessionMembers = await _unitOfWork.SessionMembersRepository.GetAllAsync(s => s.SessionId == sessionId);
        var bookedMemberIds = bookedSessionMembers.Select(s => s.MemberId).ToList();

        var availableMembers = await _unitOfWork.GetRepository<Member>().GetAllAsync(m => !bookedMemberIds.Contains(m.Id));
        if (!string.IsNullOrWhiteSpace(restrictToUserId))
            availableMembers = availableMembers.Where(m => string.Equals(m.ApplicationUserId, restrictToUserId, StringComparison.Ordinal));
        return Result<IEnumerable<MemberForDropDownListViewModel>>.Ok(_mapper.Map<IEnumerable<MemberForDropDownListViewModel>>(availableMembers));
    }
}
