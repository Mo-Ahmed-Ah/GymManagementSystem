using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.MemberValidators;

public class MemberToUpdateValidator : LocalizedAbstractValidator<MemberToUpdateViewModel>
{
    private const string NamePattern =
        @"^[A-Za-z\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF]+(?:[ '\-\u2019][A-Za-z\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF]+)*$";
    private const string AddressPattern =
        @"^[A-Za-z\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF0-9\s,./#\-]+$";
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRecycleBinRepository _allRows;

    public MemberToUpdateValidator(IUnitOfWork unitOfWork, IRecycleBinRepository allRows, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;
        _allRows = allRows;

        RuleFor(m => m.Id).GreaterThan(0).WithMessage(ValidationMessage("InvalidMemberId"));

        RuleFor(m => m.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("NameRequired"))
            .Matches(NamePattern).WithMessage(ValidationMessage("NameLettersSpaces"))
            .Length(2, 100).WithMessage("Name must be between 2 and 100 characters.");

        RuleFor(m => m.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("EmailRequired"))
            .EmailAddress().WithMessage(ValidationMessage("InvalidEmailFormat"))
            .MustAsync(EmailIsUniqueForOtherMembers).WithMessage(ValidationMessage("EmailAlreadyTaken"));

        // A soft-deleted row still occupies the unique index, so it has to be reported separately.
        RuleFor(m => m.Email)
            .MustAsync(EmailIsNotHeldByDeletedMember)
            .WithMessage(ValidationMessage("EmailTakenByDeleted"))
            .WithErrorCode("DuplicateDeleted");

        RuleFor(m => m.Phone)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("PhoneRequired"))
            .Matches(@"^(010|011|012|015)\d{8}$").WithMessage(ValidationMessage("InvalidEgyptianPhone"))
            .MustAsync(PhoneIsUniqueForOtherMembers).WithMessage(ValidationMessage("PhoneAlreadyTaken"));

        RuleFor(m => m.Phone)
            .MustAsync(PhoneIsNotHeldByDeletedMember)
            .WithMessage(ValidationMessage("PhoneTakenByDeleted"))
            .WithErrorCode("DuplicateDeleted");

        RuleFor(m => m.DateOfBirth)
            .Must(IsOlderThanNineAndNotFuture)
            .WithMessage(ValidationMessage("MemberAgeInvalid"));

        RuleFor(m => m.Gender)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("GenderRequired"))
            .Must(g => g == "Male" || g == "Female").WithMessage(ValidationMessage("InvalidGender"));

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

        RuleFor(m => m.Height)
            .InclusiveBetween(30m, 300m).WithMessage(ValidationMessage("HeightRange"))
            .When(m => m.Height.HasValue && m.Height > 0);

        RuleFor(m => m.Weight)
            .InclusiveBetween(20m, 500m).WithMessage(ValidationMessage("WeightRange"))
            .When(m => m.Weight.HasValue && m.Weight > 0);

        RuleFor(m => m.BloodType)
            .MaximumLength(5).WithMessage(ValidationMessage("BloodTypeLength"));

        RuleFor(m => m.Note)
            .MaximumLength(500).WithMessage(ValidationMessage("NoteLength"));
    }

    private static bool IsOlderThanNineAndNotFuture(DateOnly dateOfBirth)
    {
        if (dateOfBirth == default)
            return false;

        var today = DateOnly.FromDateTime(DateTime.Today);
        return dateOfBirth < today && dateOfBirth <= today.AddYears(-9);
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

    private async Task<bool> EmailIsNotHeldByDeletedMember(string email, CancellationToken ct)
    {
        var normalizedEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (normalizedEmail.Length == 0)
            return true;

        var active = await _unitOfWork.MemberRepository.FristOrDefaultAsync(
            m => m.Email.Trim().ToLower() == normalizedEmail, ct);
        if (active is not null)
            return true;

        return !await _allRows.All<Member>().AnyAsync(m => m.IsDeleted && m.Email.Trim().ToLower() == normalizedEmail, ct);
    }

    private async Task<bool> PhoneIsNotHeldByDeletedMember(string phone, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return true;

        var active = await _unitOfWork.MemberRepository.FristOrDefaultAsync(m => m.Phone == phone, ct);
        if (active is not null)
            return true;

        return !await _allRows.All<Member>().AnyAsync(m => m.IsDeleted && m.Phone == phone, ct);
    }
}
