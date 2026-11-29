using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.SessionBookingViewModel;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.SessionBookingValidators;

public class CreateSessionBookingValidator : LocalizedAbstractValidator<CreateSessionBookingViewModel>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateSessionBookingValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;

        RuleFor(x => x.MemberId).GreaterThan(0).WithMessage(ValidationMessage("MemberIdRequired"));
        RuleFor(x => x.SessionId).GreaterThan(0).WithMessage(ValidationMessage("SessionIdRequired"));
        RuleFor(x => x).MustAsync(BookingIsAllowed)
            .WithName("SessionId").WithMessage(ValidationMessage("BookingNotAllowed"));
    }

    private async Task<bool> BookingIsAllowed(CreateSessionBookingViewModel model, CancellationToken ct)
    {
        if (model.MemberId <= 0 || model.SessionId <= 0) return true;

        var member = await _unitOfWork.MemberRepository.GetByIdAsync(model.MemberId);
        var session = await _unitOfWork.SessionRepository.GetByIdAsync(model.SessionId);
        if (member is null || session is null || session.StartDate <= DateTime.Now) return false;

        var hasActiveMembership = await _unitOfWork.MembershipRepository.AnyAsync(
            membership => membership.MemberId == model.MemberId
                          && membership.CreatedAt <= DateTime.Now
                          && membership.EndDate > DateTime.Now);
        if (!hasActiveMembership) return false;

        var alreadyBooked = await _unitOfWork.SessionMembersRepository.AnyAsync(
            booking => booking.SessionId == model.SessionId && booking.MemberId == model.MemberId);
        if (alreadyBooked) return false;

        var bookedCount = await _unitOfWork.SessionRepository.GetCountOfBookedSlotsAsync(model.SessionId);
        return bookedCount < session.Capacity;
    }
}