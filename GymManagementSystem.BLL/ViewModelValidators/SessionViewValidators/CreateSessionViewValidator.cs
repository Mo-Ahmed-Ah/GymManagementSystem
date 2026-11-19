using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.SessionViewModels;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.SessionViewValidators;

public class CreateSessionViewValidator : LocalizedAbstractValidator<CreateSessionViewModel>
{
    public CreateSessionViewValidator(IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        RuleFor(s => s.Description)
            .NotEmpty().WithMessage(ValidationMessage("DescriptionRequired"))
            .Length(10, 500).WithMessage(ValidationMessage("DescriptionLength10To500"));

        RuleFor(s => s.Capacity)
            .NotEmpty().WithMessage(ValidationMessage("CapacityRequired"))
            .InclusiveBetween(0, 25).WithMessage(ValidationMessage("CapacityRange0To25"));

        RuleFor(s => s.StartDate)
            .NotEmpty().WithMessage(ValidationMessage("StartDateRequired"))
            .GreaterThan(DateTime.Now).WithMessage(ValidationMessage("StartDateFuture"))
            .LessThan(x => x.EndDate).WithMessage(ValidationMessage("StartDateBeforeEnd"));

        RuleFor(s => s.EndDate)
            .NotEmpty().WithMessage(ValidationMessage("EndDateRequired"))
            .GreaterThan(DateTime.Now).WithMessage(ValidationMessage("EndDateFuture"))
            .GreaterThan(x => x.StartDate).WithMessage(ValidationMessage("EndDateAfterStart"));

        RuleFor(s => s.TrainerId)
            .NotEmpty().WithMessage(ValidationMessage("TrainerRequired"));

        RuleFor(s => s.CategoryId)
            .NotEmpty().WithMessage(ValidationMessage("CategoryRequired"));
    }
}
