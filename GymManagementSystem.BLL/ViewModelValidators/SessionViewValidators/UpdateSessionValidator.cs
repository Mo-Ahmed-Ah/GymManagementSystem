using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.SessionViewModels;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.SessionViewValidators;

public class UpdateSessionValidator : LocalizedAbstractValidator<UpdateSessionViewModel>
{
    public UpdateSessionValidator(IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        RuleFor(s => s.Description)
            .NotEmpty().WithMessage(ValidationMessage("DescriptionRequired"))
            .Length(10, 500).WithMessage(ValidationMessage("DescriptionLength10To500"));

        RuleFor(s => s.StartDate)
            .NotEmpty().WithMessage(ValidationMessage("StartDateRequired"))
            .GreaterThan(DateTime.Now).WithMessage(ValidationMessage("StartDateFuture"))
            .LessThan(s => s.EndDate).WithMessage(ValidationMessage("StartDateBeforeEnd"));

        RuleFor(s => s.EndDate)
            .NotEmpty().WithMessage(ValidationMessage("EndDateRequired"))
            .GreaterThan(DateTime.Now).WithMessage(ValidationMessage("EndDateFuture"))
            .GreaterThan(s => s.StartDate).WithMessage(ValidationMessage("EndDateAfterStart"));

        RuleFor(s => s.TrainerId)
            .NotEmpty().WithMessage(ValidationMessage("TrainerRequired"));
    }
}
