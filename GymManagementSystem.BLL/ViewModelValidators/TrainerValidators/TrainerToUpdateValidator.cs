using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.TrainerViewModels;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.TrainerValidators;

public class TrainerToUpdateValidator : LocalizedAbstractValidator<TrainerToUpdateViewModel>
{
    private const string NamePattern = @"^[\p{L}\p{M}]+(?:[ '\-\u2019][\p{L}\p{M}]+)*$";
    private const string AddressPattern = @"^[\p{L}\p{M}\p{N}\s,./#\-]+$";
    private readonly IUnitOfWork _unitOfWork;

    public TrainerToUpdateValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;

        RuleFor(t => t.Id).GreaterThan(0).WithMessage(ValidationMessage("InvalidTrainerId"));
        RuleFor(t => t.Name)
            .Cascade(CascadeMode.Stop).NotEmpty().WithMessage(ValidationMessage("NameRequired"))
            .Matches(NamePattern).WithMessage(ValidationMessage("NameLettersSpaces"));

        RuleFor(t => t.Email)
            .Cascade(CascadeMode.Stop).NotEmpty().WithMessage(ValidationMessage("EmailRequired"))
            .EmailAddress().WithMessage(ValidationMessage("InvalidEmailFormat"))
            .MustAsync(EmailIsUniqueForOtherTrainers).WithMessage(ValidationMessage("EmailMustBeUnique"));

        RuleFor(t => t.Phone)
            .Cascade(CascadeMode.Stop).NotEmpty().WithMessage(ValidationMessage("PhoneRequired"))
            .Matches(@"^(010|011|012|015)\d{8}$").WithMessage(ValidationMessage("InvalidEgyptianPhone"))
            .MustAsync(PhoneIsUniqueForOtherTrainers).WithMessage(ValidationMessage("PhoneMustBeUnique"));

        RuleFor(t => t.DateOfBirth)
            .Must(d => d != default && d < DateOnly.FromDateTime(DateTime.Today))
            .WithMessage(ValidationMessage("DateOfBirthPast"));
        RuleFor(t => t.Gender).IsInEnum().WithMessage(ValidationMessage("InvalidGenderValue"));
        RuleFor(t => t.BuildingNumber).GreaterThan(0).WithMessage(ValidationMessage("BuildingNumberPositive"));

        RuleFor(t => t.City)
            .Cascade(CascadeMode.Stop).NotEmpty().WithMessage(ValidationMessage("CityRequired"))
            .Length(2, 100).WithMessage(ValidationMessage("CityLength2To100"))
            .Matches(NamePattern).WithMessage(ValidationMessage("CityLettersSpaces"));

        RuleFor(t => t.Street)
            .Cascade(CascadeMode.Stop).NotEmpty().WithMessage(ValidationMessage("StreetRequired"))
            .Length(2, 150).WithMessage(ValidationMessage("StreetLength2To150"))
            .Matches(AddressPattern).WithMessage(ValidationMessage("StreetLettersNumbersSpaces"));

        RuleFor(t => t.Specialties).IsInEnum().WithMessage(ValidationMessage("SpecialtyInvalid"));
    }

    private async Task<bool> EmailIsUniqueForOtherTrainers(TrainerToUpdateViewModel model, string email, CancellationToken ct)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var trainer = await _unitOfWork.GetRepository<Trainer>().FristOrDefaultAsync(
            t => t.Id != model.Id && t.Email.Trim().ToLower() == normalized, ct);
        return trainer is null;
    }

    private async Task<bool> PhoneIsUniqueForOtherTrainers(TrainerToUpdateViewModel model, string phone, CancellationToken ct)
    {
        var trainer = await _unitOfWork.GetRepository<Trainer>().FristOrDefaultAsync(
            t => t.Id != model.Id && t.Phone == phone, ct);
        return trainer is null;
    }
}