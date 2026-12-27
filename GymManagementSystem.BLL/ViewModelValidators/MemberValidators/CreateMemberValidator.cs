using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModelValidators.HealthRecordValidators;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.MemberValidators;

public class CreateMemberValidator : LocalizedAbstractValidator<CreateMemberViewModel>
{
    private const string NamePattern =
        @"^[A-Za-z\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF]+(?:[ '\-\u2019][A-Za-z\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF]+)*$";
    private const string AddressPattern =
        @"^[A-Za-z\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF\uFB50-\uFDFF\uFE70-\uFEFF0-9\s,./#\-]+$";
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRecycleBinRepository _allRows;

    public CreateMemberValidator(IUnitOfWork unitOfWork, IRecycleBinRepository allRows, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;
        _allRows = allRows;

        RuleFor(m => m.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("NameRequired"))
            .Matches(NamePattern).WithMessage(ValidationMessage("NameLettersSpaces"));

        RuleFor(m => m.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("EmailRequired"))
            .EmailAddress().WithMessage(ValidationMessage("InvalidEmailFormat"))
            .MustAsync(EmailIsUnique).WithMessage(ValidationMessage("EmailAlreadyTaken"));

        RuleFor(m => m.Phone)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("PhoneRequired"))
            .Matches(@"^(010|011|012|015)\d{8}$").WithMessage(ValidationMessage("InvalidEgyptianPhone"))
            .MustAsync(PhoneIsUnique).WithMessage(ValidationMessage("PhoneAlreadyTaken"));

        // A soft-deleted member still occupies the unique index, so report it separately
        // and point the person at the recycle bin instead of a bare crash.
        RuleFor(m => m.Email)
            .MustAsync(EmailIsNotHeldByDeletedMember)
            .WithMessage(ValidationMessage("EmailTakenByDeleted"))
            .WithErrorCode("DuplicateDeleted");

        RuleFor(m => m.Phone)
            .MustAsync(PhoneIsNotHeldByDeletedMember)
            .WithMessage(ValidationMessage("PhoneTakenByDeleted"))
            .WithErrorCode("DuplicateDeleted");

        RuleFor(m => m.DateOfBirth)
            .Must(IsOlderThanNineAndNotFuture)
            .WithMessage(ValidationMessage("MemberAgeInvalid"));

        RuleFor(m => m.Gender)
            .IsInEnum().WithMessage(ValidationMessage("InvalidGender"));

        RuleFor(m => m.BuildingNumber)
            .GreaterThan(0).WithMessage(ValidationMessage("BuildingNumberPositive"));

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

        RuleFor(m => m.HealthRecordViewModel)
            .NotNull().WithMessage(ValidationMessage("HealthRecordRequired"))
            .SetValidator(new HealthRecordValidator(localizerFactory));

        When(m => m.PhotoFile is not null, () =>
        {
            RuleFor(m => m.PhotoFile!)
                .Must(f => f!.Length > 0).WithMessage("The profile photo file is empty.")
                .Must(f => f!.Length <= 5 * 1024 * 1024).WithMessage("The profile photo must be 5 MB or smaller.");
        });
    }

    private async Task<bool> EmailIsUnique(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var existing = await _unitOfWork.MemberRepository.FristOrDefaultAsync(
            m => m.Email.Trim().ToLower() == normalizedEmail, cancellationToken);
        return existing is null;
    }

    private async Task<bool> PhoneIsUnique(string phone, CancellationToken cancellationToken)
    {
        var existing = await _unitOfWork.MemberRepository.FristOrDefaultAsync(
            m => m.Phone == phone, cancellationToken);
        return existing is null;
    }

    private static bool IsOlderThanNineAndNotFuture(DateOnly dateOfBirth)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return dateOfBirth != default && dateOfBirth < today.AddYears(-9);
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