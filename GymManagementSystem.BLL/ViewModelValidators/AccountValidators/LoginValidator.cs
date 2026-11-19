using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.AccountValidators;

public class LoginValidator : LocalizedAbstractValidator<LoginViewModel>
{
    public LoginValidator(IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        RuleFor(a => a.Email)
            .NotEmpty().WithMessage(ValidationMessage("EmailRequired"))
            .EmailAddress().WithMessage(ValidationMessage("InvalidEmailFormat"));

        RuleFor(a => a.Password)
            .NotEmpty().WithMessage(ValidationMessage("PasswordRequired"))
            .MinimumLength(6).WithMessage(ValidationMessage("PasswordMinimumLength6"));
    }
}
