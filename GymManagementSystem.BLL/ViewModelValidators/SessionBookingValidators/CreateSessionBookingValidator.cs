using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.SessionBookingViewModel;
using Microsoft.Extensions.Localization;
using GymManagementSystem.DAL.Repositories.Interfaces;

namespace GymManagementSystem.BLL.ViewModelValidators.SessionBookingValidators;

public class CreateSessionBookingValidator : LocalizedAbstractValidator<CreateSessionBookingViewModel>
{
    public CreateSessionBookingValidator(IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        RuleFor(sb => sb.MemberId)
            .NotEmpty().WithMessage(ValidationMessage("MemberIdRequired"));

        RuleFor(sb => sb.SessionId)
            .NotEmpty().WithMessage(ValidationMessage("SessionIdRequired"));
    }
}
