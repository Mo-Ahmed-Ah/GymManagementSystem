using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.PlanViewModels;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.PlanValidators;

public class PlanToUpdateValidator : LocalizedAbstractValidator<PlanToUpdateViewModel>
{
    public PlanToUpdateValidator(IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Invalid plan ID.");

        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("PlanNameRequired"))
            .Length(3, 50).WithMessage(ValidationMessage("PlanNameLength3To50"));

        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("DescriptionRequired"))
            .MaximumLength(200).WithMessage("Description must be 200 characters or fewer.");

        RuleFor(x => x.NameAr)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("PlanNameArRequired"))
            .Length(3, 50).WithMessage(ValidationMessage("PlanNameArLength3To50"));

        RuleFor(x => x.DescriptionAr)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("PlanDescriptionArRequired"))
            .MaximumLength(200).WithMessage(ValidationMessage("PlanDescriptionArMaxLength"));

        RuleFor(x => x.DurationDays)
            .InclusiveBetween(1, 365).WithMessage(ValidationMessage("DurationDaysRange"));

        RuleFor(x => x.Price)
            .Cascade(CascadeMode.Stop)
            .InclusiveBetween(0.01m, 99999999.99m).WithMessage(ValidationMessage("PriceRange"))
            .PrecisionScale(10, 2, true).WithMessage(ValidationMessage("PricePrecision"));
    }
}