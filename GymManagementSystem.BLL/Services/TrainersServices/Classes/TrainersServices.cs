using AutoMapper;
using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.Services.AccountProvisioningServices.Interfaces;
using GymManagementSystem.BLL.Services.AttachmentServices.Interfaces;
using GymManagementSystem.BLL.Services.TrainersServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.TrainerViewModels;
using GymManagementSystem.DAL.Models;
using Microsoft.AspNetCore.Http;
using GymManagementSystem.DAL.Repositories.Interfaces;

namespace GymManagementSystem.BLL.Services.TrainersServices.Classes;

public class TrainersServices : ITrainersServices
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAccountProvisioningService _accountProvisioningService;
    private readonly IAttachmentServices _attachmentServices;
    public TrainersServices(IUnitOfWork unitOfWork, IMapper mapper, IAccountProvisioningService accountProvisioningService, IAttachmentServices attachmentServices)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _accountProvisioningService = accountProvisioningService;
        _attachmentServices = attachmentServices;
    }

    public async Task<Result<int>> AddTrainerAsync(CreateTrainerViewModel model)
    {
        try
        {
            //await _unitOfWork.GetRepository<Trainer>().AddAsync(new()
            //{
            //    Name = model.Name,
            //    Email = model.Email,
            //    Gender = model.Gender,
            //    DateOfBirth = model.DateOfBirth,
            //    Phone = model.Phone,
            //    Address = new() { BuildingNumber = model.BuildingNumber, City = model.City, Street = model.Street },
            //});
            var trainer = _mapper.Map<Trainer>(model);
            await _unitOfWork.GetRepository<Trainer>().AddAsync(trainer);
            return await _unitOfWork.SaveChangesAsync() > 0
                ? Result<int>.Ok(trainer.Id)
                : Result<int>.Fail("Trainer Is Not Added");
        }
        catch
        {
            return Result<int>.Fail("Internal Server Error");
        }
    }
    public async Task<Result> DeleteTrainerAsync(int? id)
    {
        try
        {
            if (id == null)
                return Result.Validation("Id Is Null");
            var trainer = await _unitOfWork.GetRepository<Trainer>().GetByIdAsync(id.Value);
            if (trainer == null)
                return Result.NotFound($"Can Not Found Trainer With Id : {id}");
            var Sessions = await _unitOfWork.GetRepository<Session>().GetAllAsync();
            if (Sessions.Any(s => s.TrainerId == id && s.EndDate > DateTime.Now))
                return Result.Validation($"The {trainer.Name} Trainer Can Not Deleted Becouse It Has Got Active Session");
            await _unitOfWork.GetRepository<Trainer>().DeleteAsync(trainer);
            var saved = await _unitOfWork.SaveChangesAsync() > 0;
            if (!saved)
                return Result.Fail($"The {trainer.Name} Trainer Is Not Updated");
            // The linked login must stop working too, otherwise a deleted trainer can still sign in.
            await _accountProvisioningService.DeactivateLinkedAccountAsync(trainer.ApplicationUserId);
            return Result.Ok();
        }
        catch
        {
            return Result.Fail("Internal Server Error");
        }
    }
    public async Task<Result<TrainerDetailsViewModel?>> GetTrainerDetailsAsync(int? id)
    {
        if (id == null)
            return Result<TrainerDetailsViewModel?>.Fail("Id Is Null", ResultKind.ValidationFailed);
        var trainer = await _unitOfWork.GetRepository<Trainer>().GetByIdAsync(id.Value);
        if (trainer == null)
            return Result<TrainerDetailsViewModel?>.NotFound($"Can Not Found Trainer With Id : {id}");
        var model = _mapper.Map<TrainerDetailsViewModel>(trainer);
        model.Id = trainer.Id;
        model.HasLogin = !string.IsNullOrWhiteSpace(trainer.ApplicationUserId);
        return Result<TrainerDetailsViewModel>.Ok(model)!;
    }
    public async Task<Result<IEnumerable<TrainerViewModel>>> GetTrainersAsync()
    {
        var trainers = await _unitOfWork.GetRepository<Trainer>().GetAllAsync();
        if (trainers.Any())
            return Result<IEnumerable<TrainerViewModel>>.Ok(_mapper.Map<IEnumerable<TrainerViewModel>>(trainers));
        return Result<IEnumerable<TrainerViewModel>>.NotFound("Not Found Any Trainers");
    }
    public async Task<Result<PagedList<TrainerViewModel>>> GetTrainersPageAsync(string? search, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 12;

        var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        var (items, total) = await _unitOfWork.GetRepository<Trainer>().GetPagedAsync(
            term is null
                ? null
                : t => t.Name.Contains(term) || t.Email.Contains(term) || t.Phone.Contains(term),
            q => q.OrderBy(t => t.Name),
            page,
            pageSize);

        return Result<PagedList<TrainerViewModel>>.Ok(new PagedList<TrainerViewModel>
        {
            Items = _mapper.Map<List<TrainerViewModel>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            Search = search
        });
    }

    public async Task<Result<IEnumerable<TrainerSelectedViewModel>>> GetTrainersForDropDownListAsync()
    {
        var result = _unitOfWork.GetRepository<Trainer>().GetAll();
        return Result<IEnumerable<TrainerSelectedViewModel>>.Ok(_mapper.Map<IEnumerable<TrainerSelectedViewModel>>(result));
    }
    public async Task<Result<TrainerToUpdateViewModel?>> GetTrainerToUpdateAsync(int? id)
    {
        if (id == null)
            return Result<TrainerToUpdateViewModel?>.Fail("Id Is Null", ResultKind.ValidationFailed);
        var trainer = await _unitOfWork.GetRepository<Trainer>().GetByIdAsync(id.Value);
        if (trainer == null)
            return Result<TrainerToUpdateViewModel?>.NotFound($"Can Not Founf Trainer With Id {id}");

        var model = _mapper.Map<TrainerToUpdateViewModel>(trainer);
        return Result<TrainerToUpdateViewModel>.Ok(model)!;
    }
    public async Task<Result> UpdateTrainerAsync(TrainerToUpdateViewModel model)
    {
        try
        {
            if (model == null)
                return Result.Validation("The Model Is Null");

            var trainer = await _unitOfWork.GetRepository<Trainer>().GetByIdAsync(model.Id);
            if (trainer == null)
                return Result.NotFound("We Can Not Found Any Trainer Like This Trainer");

            trainer.Name = model.Name;
            trainer.Email = model.Email;
            trainer.Phone = model.Phone;
            trainer.DateOfBirth = model.DateOfBirth;
            trainer.Gender = model.Gender;
            trainer.Address.BuildingNumber = model.BuildingNumber;
            trainer.Address.Street = model.Street;
            trainer.Address.City = model.City;
            trainer.Specialty = model.Specialties;

            await _unitOfWork.GetRepository<Trainer>().UpdateAsync(trainer);
            return await _unitOfWork.SaveChangesAsync() > 0
                ? Result.Ok()
                : Result.Fail("Trainer Is Not Updated");
        }
        catch
        {
            return Result.Fail("Internal Server Error");
        }
    }

    public async Task<int?> GetTrainerIdByUserIdAsync(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return null;

        var trainer = await _unitOfWork.GetRepository<Trainer>()
            .FristOrDefaultAsync(t => t.ApplicationUserId == userId);
        return trainer?.Id;
    }

    public async Task<string?> GetTrainerApplicationUserIdAsync(int? id)
    {
        if (id == null) { return null; }
        var trainer = await _unitOfWork.GetRepository<Trainer>().GetByIdAsync(id.Value);
        return trainer?.ApplicationUserId;
    }
}
