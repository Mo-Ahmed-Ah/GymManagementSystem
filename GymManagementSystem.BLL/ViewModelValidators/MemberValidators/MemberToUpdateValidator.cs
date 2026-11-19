using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using Microsoft.Extensions.Localization;
using GymManagementSystem.DAL.Repositories.Interfaces;

namespace GymManagementSystem.BLL.ViewModelValidators.MemberValidators;

public class MemberToUpdateValidator : LocalizedAbstractValidator<MemberToUpdateViewModel>
{
    private readonly IUnitOfWork _unitOfWork;
    public MemberToUpdateValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;
        RuleFor(m => m.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ValidationMessage("EmailRequired"))
            .EmailAddress()
            .WithMessage(ValidationMessage("InvalidEmailFormat"))
            .MustAsync(async (model, email, cancellation) =>
            {
                return await _unitOfWork.MemberRepository.FristOrDefaultAsync(m => m.Email == email && m.Id != model.Id, cancellation) != null;
            })
            .WithMessage(ValidationMessage("EmailAlreadyTaken"));

        RuleFor(m => m.Phone)
           .Cascade(CascadeMode.Stop)
           .NotEmpty()
           .WithMessage(ValidationMessage("PhoneRequired"))
           .Matches(@"^(010|011|012|015)\d{8}$")
           .WithMessage(ValidationMessage("InvalidEgyptianPhone"))
           .MustAsync(async (model, phone, cancellation) =>
           {
               return await _unitOfWork.MemberRepository.FristOrDefaultAsync(m => m.Phone == phone && m.Id != model.Id, cancellation) != null;
               })
               .WithMessage(ValidationMessage("PhoneAlreadyTaken"));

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
            .Length(2, 150)
            .WithMessage(ValidationMessage("StreetLength2To150"));
    }
}
