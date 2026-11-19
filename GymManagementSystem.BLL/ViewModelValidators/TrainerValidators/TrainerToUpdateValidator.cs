using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.TrainerViewModels;
using Microsoft.Extensions.Localization;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Models.Enums;
using GymManagementSystem.DAL.Repositories.Interfaces;

namespace GymManagementSystem.BLL.ViewModelValidators.TrainerValidators;

public class TrainerToUpdateValidator : LocalizedAbstractValidator<TrainerToUpdateViewModel>
{
    private readonly IUnitOfWork _unitOfWork;
    public TrainerToUpdateValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;
        RuleFor(t => t.Email)
            .NotEmpty().WithMessage(ValidationMessage("EmailRequired"))
            .EmailAddress().WithMessage(ValidationMessage("InvalidEmailFormat"))
            .MustAsync(async (email, cancellationToken) => await _unitOfWork.GetRepository<Trainer>().FristOrDefaultAsync(t => t.Email == email, cancellationToken) != null)
            .WithMessage(ValidationMessage("EmailMustBeUnique"));

        RuleFor(t => t.Phone)
            .NotEmpty().WithMessage(ValidationMessage("PhoneRequired"))
            .Matches(@"^(010|011|012|015)\d{8}$").WithMessage(ValidationMessage("InvalidEgyptianPhone"))
            .MustAsync(async (phone, cancellationToken) => await _unitOfWork.GetRepository<Trainer>().FristOrDefaultAsync(t => t.Phone == phone, cancellationToken) != null)
            .WithMessage(ValidationMessage("PhoneMustBeUnique"));

        RuleFor(trainer => trainer.BuildingNumber)
            .NotEmpty().WithMessage(ValidationMessage("BuildingNumberRequired"))
            .GreaterThan(0).WithMessage(ValidationMessage("BuildingNumberPositive"));

        RuleFor(trainer => trainer.City)
            .NotEmpty().WithMessage(ValidationMessage("CityRequired"))
            .Length(2, 100).WithMessage(ValidationMessage("CityLength2To100"))
            .Matches(@"^[a-zA-Z\s]+$").WithMessage(ValidationMessage("CityLettersSpaces"));

        RuleFor(trainer => trainer.Street)
            .NotEmpty().WithMessage(ValidationMessage("StreetRequired"))
            .Length(2, 150).WithMessage(ValidationMessage("StreetLength2To150"))
            .Matches(@"^[a-zA-Z0-9\s]+$").WithMessage(ValidationMessage("StreetLettersNumbersSpaces"));

        RuleFor(trainer => trainer.Specialties)
            .IsInEnum().WithMessage(ValidationMessage("SpecialtyInvalid"))
            .Must(s => Enum.IsDefined(typeof(Specialty), s)).WithMessage(ValidationMessage("SpecialtyInvalid"));

    }
}
