using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.MembershipViewModels;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.MemberShipValidators;

public class CreateMemberShipValidator : LocalizedAbstractValidator<CreateMemberShipViewModel>
{
    public CreateMemberShipValidator(IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        RuleFor(x => x.PlanId)
            .NotEmpty().WithMessage(ValidationMessage("PlanIdRequired"));
        RuleFor(x => x.MemberId)
            .NotEmpty().WithMessage(ValidationMessage("MemberIdRequired"));
    }
}
