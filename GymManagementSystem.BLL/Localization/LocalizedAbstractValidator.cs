using FluentValidation;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.Localization;

public abstract class LocalizedAbstractValidator<T> : AbstractValidator<T>
{
    private readonly IStringLocalizer _sharedLocalizer;
    private readonly IStringLocalizer _validatorLocalizer;

    protected LocalizedAbstractValidator(IStringLocalizerFactory localizerFactory)
    {
        _sharedLocalizer = localizerFactory.Create(typeof(ValidationSharedResource));
        _validatorLocalizer = localizerFactory.Create(GetType());
    }

    protected string ValidationMessage(string key)
    {
        var validatorMessage = _validatorLocalizer[key];
        return validatorMessage.ResourceNotFound
            ? _sharedLocalizer[key].Value
            : validatorMessage.Value;
    }
}
