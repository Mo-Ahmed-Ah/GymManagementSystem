using FluentValidation;
using GymManagementSystem.BLL.Localization;
using GymManagementSystem.BLL.ViewModels.SessionViewModels;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Models.Enums;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.Extensions.Localization;

namespace GymManagementSystem.BLL.ViewModelValidators.SessionViewValidators;

public class UpdateSessionValidator : LocalizedAbstractValidator<UpdateSessionViewModel>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateSessionValidator(IUnitOfWork unitOfWork, IStringLocalizerFactory localizerFactory)
        : base(localizerFactory)
    {
        _unitOfWork = unitOfWork;

        RuleFor(s => s.Id).GreaterThan(0).WithMessage(ValidationMessage("InvalidSessionId"));
        RuleFor(s => s.Description).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage("DescriptionRequired"))
            .Length(10, 500).WithMessage(ValidationMessage("DescriptionLength10To500"));
        RuleFor(s => s.StartDate).Must(d => d > DateTime.Now).WithMessage(ValidationMessage("StartDateFuture"));
        RuleFor(s => s.EndDate)
            .Must((model, end) => end > DateTime.Now && end > model.StartDate)
            .WithMessage(ValidationMessage("EndDateAfterStart"));
        RuleFor(s => s.TrainerId).GreaterThan(0).WithMessage(ValidationMessage("TrainerRequired"));
        RuleFor(s => s.CategoryId).GreaterThan(0).WithMessage(ValidationMessage("CategoryRequired"));
        RuleFor(s => s.Capacity).GreaterThan(0).WithMessage(ValidationMessage("CapacityRequired"));
        RuleFor(s => s).MustAsync(SessionAndTrainerAreValid)
            .WithName("TrainerId").WithMessage(ValidationMessage("SessionTrainerInvalid"));
    }

    private async Task<bool> SessionAndTrainerAreValid(UpdateSessionViewModel model, CancellationToken ct)
    {
        if (model.Id <= 0 || model.TrainerId <= 0) return true;
        var session = await _unitOfWork.SessionRepository.FristOrDefaultAsync(s => s.Id == model.Id, tracking: false);
        var trainer = await _unitOfWork.GetRepository<Trainer>().GetByIdAsync(model.TrainerId);
        if (session is null || trainer is null) return false;
        var category = await _unitOfWork.GetRepository<Category>().GetByIdAsync(model.CategoryId > 0 ? model.CategoryId : session.CategoryId);
        return category is not null
               && Enum.TryParse<Specialty>(category.CategoryName, true, out var specialty)
               && trainer.Specialty == specialty;
    }
}