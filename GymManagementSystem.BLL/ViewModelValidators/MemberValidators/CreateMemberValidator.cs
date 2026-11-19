using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModelValidators.HealthRecordValidators;
using Microsoft.Extensions.Localization;
using GymManagementSystem.DAL.Repositories.Interfaces;

namespace GymManagementSystem.BLL.ViewModelValidators.MemberValidators;

public class CreateMemberValidator : LocalizedAbstractValidator<CreateMemberViewModel>
{
    private readonly IUnitOfWork _unitOfWork;
    public CreateMemberValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;

        RuleFor(m => m.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("NameRequired"))
            .Matches(@"^[a-zA-Z\s]+$")
            .WithMessage(ValidationMessage("NameLettersSpaces"));

        RuleFor(m => m.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("EmailRequired"))
            .EmailAddress()
            .WithMessage(ValidationMessage("InvalidEmailFormat"))
            .MustAsync(async (email, cancellation) =>
            {
                return await _unitOfWork.MemberRepository.FristOrDefaultAsync(m => m.Email == email, cancellation) != null;
            })
            .WithMessage(ValidationMessage("EmailAlreadyTaken"));

        RuleFor(m => m.Phone)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("PhoneRequired"))
            .Matches(@"^(010|011|012|015)\d{8}$")
            .WithMessage(ValidationMessage("InvalidEgyptianPhone"))
            .MustAsync(IsPhoneNumberUnique)
            .WithMessage(ValidationMessage("PhoneAlreadyTaken"));

        RuleFor(m => m.DateOfBirth)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("DateOfBirthRequired"));

        RuleFor(m => m.Gender)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("GenderRequired"))
            .IsInEnum()
            .WithMessage(ValidationMessage("InvalidGender"));

        RuleFor(m => m.BuildingNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("BuildingNumberRequired"))
            .GreaterThan(0)
            .WithMessage(ValidationMessage("BuildingNumberPositive"));

        RuleFor(m => m.City)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("CityRequired"))
            .Matches(@"^[a-zA-Z\s]+$")
            .WithMessage(ValidationMessage("CityLettersSpaces"))
            .Length(2, 100)
            .WithMessage(ValidationMessage("CityLength2To100"));

        RuleFor(m => m.Street)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("StreetRequired"))
            .Matches(@"^[a-zA-Z0-9\s]+$")
            .WithMessage(ValidationMessage("StreetLettersNumbersSpaces"))
            .Length(2, 100)
            .WithMessage(ValidationMessage("StreetLength2To100"));

        RuleFor(m => m.HealthRecordViewModel)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("HealthRecordRequired"))
            .SetValidator(new HealthRecordValidator(localizerFactory));


        RuleFor(m => m.PhotoFile)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("PhotoRequired"))
            .WithName(ValidationMessage("ProfilePhoto"));

    }
    public async Task<bool> IsPhoneNumberUnique(string phoneNumber, CancellationToken cancellationToken)
    {
        var existingMember = await _unitOfWork.MemberRepository.FristOrDefaultAsync(m => m.Phone == phoneNumber, cancellationToken);
        return existingMember == null;
    }
}
