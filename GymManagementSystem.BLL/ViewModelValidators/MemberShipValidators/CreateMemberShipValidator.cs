using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.MembershipViewModels;
using GymManagementSystem.DAl.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.MemberShipValidators;

public class CreateMemberShipValidator : LocalizedAbstractValidator<CreateMemberShipViewModel>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateMemberShipValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;

        RuleFor(x => x.PlanId).GreaterThan(0).WithMessage(ValidationMessage("PlanIdRequired"));
        RuleFor(x => x.MemberId).GreaterThan(0).WithMessage(ValidationMessage("MemberIdRequired"));
        RuleFor(x => x.StartDate)
            .Must(start => start is null || start.Value.Date >= DateTime.Today)
            .WithMessage(ValidationMessage("MembershipStartDatePast"));
        RuleFor(x => x).MustAsync(MembershipCanBeCreated)
            .WithName("PlanId").WithMessage(ValidationMessage("MembershipNotAllowed"));
    }

    private async Task<bool> MembershipCanBeCreated(CreateMemberShipViewModel model, CancellationToken ct)
    {
        if (model.PlanId <= 0 || model.MemberId <= 0) return true;

        var member = await _unitOfWork.MemberRepository.GetByIdAsync(model.MemberId);
        var plan = await _unitOfWork.GetRepository<Plan>().GetByIdAsync(model.PlanId);
        if (member is null || plan is null || !plan.IsActive) return false;

        var alreadyHasActiveMembership = await _unitOfWork.MembershipRepository.AnyAsync(
            membership => membership.MemberId == model.MemberId
                          && membership.CreatedAt <= DateTime.Now
                          && membership.EndDate > DateTime.Now);
        return !alreadyHasActiveMembership;
    }
}