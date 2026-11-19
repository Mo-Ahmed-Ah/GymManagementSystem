using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.TrainerViewModels;
using Microsoft.Extensions.Localization;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Models.Enums;
using GymManagementSystem.DAL.Repositories.Interfaces;

namespace GymManagementSystem.BLL.ViewModelValidators.TrainerValidators;

public class CreateTrainerValidator : LocalizedAbstractValidator<CreateTrainerViewModel>
{
    private readonly IUnitOfWork _unitOfWork;
    public CreateTrainerValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;

        RuleFor(trainer => trainer.Name)
            .NotEmpty().WithMessage(ValidationMessage("NameRequired"))
            .Matches(@"^[a-zA-Z\s]+$").WithMessage(ValidationMessage("NameLettersSpaces"));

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

        RuleFor(t => t.DateOfBirth)
            .NotEmpty().WithMessage(ValidationMessage("DateOfBirthRequired"))
            .LessThan(DateOnly.FromDateTime(DateTime.Now)).WithMessage(ValidationMessage("DateOfBirthPast"));

        RuleFor(t => t.Gender)
            .NotEmpty().WithMessage(ValidationMessage("GenderRequired"))
            .Must(gender => Enum.IsDefined(typeof(Gender), gender)).WithMessage(ValidationMessage("InvalidGenderValue"));

        RuleFor(t => t.BuildingNumber)
            .NotEmpty().WithMessage(ValidationMessage("BuildingNumberRequired"))
            .GreaterThan(0).WithMessage(ValidationMessage("BuildingNumberPositive"));

        RuleFor(t => t.City)
            .NotEmpty().WithMessage(ValidationMessage("CityRequired"))
            .Length(2, 100).WithMessage(ValidationMessage("CityLength2To100"))
            .Matches(@"^[a-zA-Z\s]+$").WithMessage(ValidationMessage("CityLettersSpaces"));

        RuleFor(t => t.Street)
            .NotEmpty().WithMessage(ValidationMessage("StreetRequired"))
            .Length(2, 100).WithMessage(ValidationMessage("StreetLength2To100"))
            .Matches(@"^[a-zA-Z\s]+$").WithMessage(ValidationMessage("StreetLettersSpaces"));

        RuleFor(t => t.Specialties)
            .NotEmpty().WithMessage(ValidationMessage("SpecialtiesRequired"))
            .IsInEnum().WithMessage(ValidationMessage("SpecialtyInvalid"))
            .Must(specialty => Enum.IsDefined(typeof(Specialty), specialty)).WithMessage(ValidationMessage("SpecialtyInvalid"));

    }
}
