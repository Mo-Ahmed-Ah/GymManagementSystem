using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.SessionViewModels;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Models.Enums;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.SessionViewValidators;

public class CreateSessionViewValidator : LocalizedAbstractValidator<CreateSessionViewModel>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateSessionViewValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;

        RuleFor(s => s.Description).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("DescriptionRequired"))
            .Length(10, 500).WithMessage(ValidationMessage("DescriptionLength10To500"));
        RuleFor(s => s.Capacity).InclusiveBetween(1, 25).WithMessage(ValidationMessage("CapacityRange1To25"));
        RuleFor(s => s.StartDate).Must(d => d > DateTime.Now).WithMessage(ValidationMessage("StartDateFuture"));
        RuleFor(s => s.EndDate)
            .Must((model, end) => end > DateTime.Now && end > model.StartDate)
            .WithMessage(ValidationMessage("EndDateAfterStart"));
        RuleFor(s => s.TrainerId).GreaterThan(0).WithMessage(ValidationMessage("TrainerRequired"));
        RuleFor(s => s.CategoryId).GreaterThan(0).WithMessage(ValidationMessage("CategoryRequired"));

        RuleFor(s => s).MustAsync(TrainerAndCategoryAreValid)
            .WithName("TrainerId").WithMessage(ValidationMessage("TrainerCategoryInvalid"));
    }

    private async Task<bool> TrainerAndCategoryAreValid(CreateSessionViewModel model, CancellationToken ct)
    {
        if (model.TrainerId <= 0 || model.CategoryId <= 0) return true; // يظهر خطأ الحقول أعلاه
        var trainer = await _unitOfWork.GetRepository<Trainer>().GetByIdAsync(model.TrainerId);
        var category = await _unitOfWork.GetRepository<Category>().GetByIdAsync(model.CategoryId);
        if (trainer is null || category is null) return false;
        return Enum.TryParse<Specialty>(category.CategoryName, true, out var categorySpecialty)
               && trainer.Specialty == categorySpecialty;
    }
}