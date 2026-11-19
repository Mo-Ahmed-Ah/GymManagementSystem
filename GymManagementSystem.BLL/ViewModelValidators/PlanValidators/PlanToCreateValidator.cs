using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.PlanViewModels;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.PlanValidators;

public class PlanToCreateValidator : LocalizedAbstractValidator<PlanToCreateViewModel>
{
    public PlanToCreateValidator(IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ValidationMessage("PlanNameRequired"))
            .Length(3, 50).WithMessage(ValidationMessage("PlanNameLength3To50"));

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage(ValidationMessage("DescriptionRequired"))
            .Length(10, 200).WithMessage(ValidationMessage("DescriptionLength10To200"));

        RuleFor(x => x.DurationDays)
            .NotEmpty().WithMessage(ValidationMessage("DurationDaysRequired"))
            .InclusiveBetween(1, 365).WithMessage(ValidationMessage("DurationDaysRange"));

        RuleFor(x => x.Price)
            .NotEmpty().WithMessage(ValidationMessage("PriceRequired"))
            .InclusiveBetween(0.01m, 99999999.99m).WithMessage(ValidationMessage("PriceRange"))
            .PrecisionScale(10, 2, true).WithMessage(ValidationMessage("PricePrecision"));

    }
}
