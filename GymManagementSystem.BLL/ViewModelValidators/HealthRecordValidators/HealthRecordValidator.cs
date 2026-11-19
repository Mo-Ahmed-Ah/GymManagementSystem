using FluentValidation;
using GymManagementSystem.BLL.Localization;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.HealthRecordValidators;

public class HealthRecordValidator : LocalizedAbstractValidator<HealthRecordViewModel>
{
    public HealthRecordValidator(IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        RuleFor(hr => hr.Height)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("HeightRequired"))
            .GreaterThan(0).WithMessage(ValidationMessage("HeightPositive"))
            .LessThanOrEqualTo(300).WithMessage(ValidationMessage("HeightMaximum300"));

        RuleFor(hr => hr.Weight)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("WeightRequired"))
            .GreaterThan(0).WithMessage(ValidationMessage("WeightPositive"))
            .LessThanOrEqualTo(500).WithMessage(ValidationMessage("WeightMaximum500"));

        RuleFor(hr => hr.BloodType)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("BloodTypeRequired"))
            .Length(1, 3).WithMessage(ValidationMessage("BloodTypeLength1To3"));
    }
}
