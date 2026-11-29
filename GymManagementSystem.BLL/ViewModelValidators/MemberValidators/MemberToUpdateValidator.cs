using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.MemberValidators;

public class MemberToUpdateValidator : LocalizedAbstractValidator<MemberToUpdateViewModel>
{
    private const string NamePattern =
        @"^[A-Za-z\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF]+(?:[ '\-\u2019][A-Za-z\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF]+)*$";
    private const string AddressPattern =
        @"^[A-Za-z\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF0-9\s,./#\-]+$";
    private readonly IUnitOfWork _unitOfWork;

    public MemberToUpdateValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;

        RuleFor(m => m.Id).GreaterThan(0).WithMessage(ValidationMessage("InvalidMemberId"));

        RuleFor(m => m.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("EmailRequired"))
            .EmailAddress().WithMessage(ValidationMessage("InvalidEmailFormat"))
            .MustAsync(EmailIsUniqueForOtherMembers).WithMessage(ValidationMessage("EmailAlreadyTaken"));

        RuleFor(m => m.Phone)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("PhoneRequired"))
            .Matches(@"^(010|011|012|015)\d{8}$").WithMessage(ValidationMessage("InvalidEgyptianPhone"))
            .MustAsync(PhoneIsUniqueForOtherMembers).WithMessage(ValidationMessage("PhoneAlreadyTaken"));

        RuleFor(m => m.BuildingNumber).GreaterThan(0).WithMessage(ValidationMessage("BuildingNumberPositive"));

        RuleFor(m => m.City)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("CityRequired"))
            .Matches(NamePattern).WithMessage(ValidationMessage("CityLettersSpaces"))
            .Length(2, 100).WithMessage(ValidationMessage("CityLength2To100"));

        RuleFor(m => m.Street)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("StreetRequired"))
            .Matches(AddressPattern).WithMessage(ValidationMessage("StreetLettersNumbersSpaces"))
            .Length(2, 100).WithMessage(ValidationMessage("StreetLength2To100"));
    }

    private async Task<bool> EmailIsUniqueForOtherMembers(MemberToUpdateViewModel model, string email, CancellationToken ct)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var existing = await _unitOfWork.MemberRepository.FristOrDefaultAsync(
            m => m.Id != model.Id && m.Email.Trim().ToLower() == normalizedEmail, ct);
        return existing is null;
    }

    private async Task<bool> PhoneIsUniqueForOtherMembers(MemberToUpdateViewModel model, string phone, CancellationToken ct)
    {
        var existing = await _unitOfWork.MemberRepository.FristOrDefaultAsync(
            m => m.Id != model.Id && m.Phone == phone, ct);
        return existing is null;
    }
}