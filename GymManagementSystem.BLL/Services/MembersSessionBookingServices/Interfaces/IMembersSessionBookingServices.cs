using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.ViewModels.MemberSessionViewModel;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using GymManagementSystem.BLL.ViewModels.SessionBookingViewModel;

namespace GymManagementSystem.BLL.Services.MembersSessionBookingServices.Interfaces;

public interface IMembersSessionBookingServices
{
    public Task<Result<IEnumerable<MemberSessionViewModel>>> GetAllSessionBookingAsync(int? sessionId);
    public Task<Result> CreateNewSessionBookingAsync(CreateSessionBookingViewModel model);
    public Task<Result> CancelSessionBooking(int? memberId, int? sessionId);
    public Task<IReadOnlyCollection<int>> GetBookedSessionIdsAsync(int? memberId);
    /// <summary>Books the signed-in member straight into a session, with the schedule conflict
    /// rule applied: a member cannot hold two bookings whose times overlap.</summary>
    public Task<Result> BookForMemberAsync(int? memberId, int? sessionId);
    /// <summary>The sessions this member is booked into, for his own bookings page.</summary>
    public Task<Result<IEnumerable<GymManagementSystem.BLL.ViewModels.SessionViewModels.SessionViewModel>>> GetMemberBookingsAsync(int? memberId);
    public Task<Result> MarkAttend(int? memberId, int? sessionId);
    public Task<Result<IEnumerable<MemberForDropDownListViewModel>>> GetMembersForBookingSession(int? sessionId, string? restrictToUserId = null);
}
