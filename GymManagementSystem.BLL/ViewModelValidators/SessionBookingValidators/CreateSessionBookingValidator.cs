using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.SessionBookingViewModel;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.SessionBookingValidators;

/// <summary>
/// One rule per reason a booking can be refused, so the person booking is told which one
/// applies. A single rule covering five conditions produced one sentence that listed all of
/// them, which told nobody anything.
/// </summary>
public class CreateSessionBookingValidator : LocalizedAbstractValidator<CreateSessionBookingViewModel>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateSessionBookingValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;

        RuleFor(x => x.MemberId).GreaterThan(0).WithMessage(ValidationMessage("MemberIdRequired"));
        RuleFor(x => x.SessionId).GreaterThan(0).WithMessage(ValidationMessage("SessionIdRequired"));

        RuleFor(x => x.MemberId)
            .MustAsync(MemberExistsAsync).WithMessage(ValidationMessage("MemberNotFound"))
            .When(x => x.MemberId > 0);

        RuleFor(x => x.SessionId)
            .MustAsync(SessionExistsAsync).WithMessage(ValidationMessage("SessionNotFound"))
            .When(x => x.SessionId > 0);

        RuleFor(x => x.SessionId)
            .MustAsync(SessionNotStartedAsync).WithMessage(ValidationMessage("SessionAlreadyStarted"))
            .When(x => x.SessionId > 0);

        RuleFor(x => x.MemberId)
            .MustAsync(MemberHasActiveMembershipAsync).WithMessage(ValidationMessage("MemberHasNoActiveMembership"))
            .When(x => x.MemberId > 0);

        RuleFor(x => x)
            .MustAsync(NotAlreadyBookedAsync).WithName("SessionId")
            .WithMessage(ValidationMessage("AlreadyBookedForThisSession"))
            .When(x => x.MemberId > 0 && x.SessionId > 0);

        RuleFor(x => x.SessionId)
            .MustAsync(SessionHasSpaceAsync).WithMessage(ValidationMessage("SessionIsFull"))
            .When(x => x.MemberId > 0 && x.SessionId > 0);
    }

    private async Task<bool> MemberExistsAsync(int memberId, CancellationToken ct)
        => await _unitOfWork.MemberRepository.GetByIdAsync(memberId) is not null;

    private async Task<bool> SessionExistsAsync(int sessionId, CancellationToken ct)
        => await _unitOfWork.SessionRepository.GetByIdAsync(sessionId) is not null;

    private async Task<bool> SessionNotStartedAsync(int sessionId, CancellationToken ct)
    {
        var session = await _unitOfWork.SessionRepository.GetByIdAsync(sessionId);
        return session is not null && session.StartDate > DateTime.Now;
    }

    private async Task<bool> MemberHasActiveMembershipAsync(int memberId, CancellationToken ct)
        => await _unitOfWork.MembershipRepository.AnyAsync(
            membership => membership.MemberId == memberId
                          && membership.CreatedAt <= DateTime.Now
                          && membership.EndDate > DateTime.Now);

    private async Task<bool> NotAlreadyBookedAsync(CreateSessionBookingViewModel model, CancellationToken ct)
        => !await _unitOfWork.SessionMembersRepository.AnyAsync(
            booking => booking.SessionId == model.SessionId && booking.MemberId == model.MemberId);

    private async Task<bool> SessionHasSpaceAsync(int sessionId, CancellationToken ct)
    {
        var session = await _unitOfWork.SessionRepository.GetByIdAsync(sessionId);
        if (session is null) return true;
        var booked = await _unitOfWork.SessionRepository.GetCountOfBookedSlotsAsync(sessionId);
        return booked < session.Capacity;
    }
}
