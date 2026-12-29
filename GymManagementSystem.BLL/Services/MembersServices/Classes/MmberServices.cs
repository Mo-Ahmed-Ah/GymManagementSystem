using AutoMapper;
using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.Services.AccountProvisioningServices.Interfaces;
using GymManagementSystem.BLL.Services.AttachmentServices.Interfaces;
using GymManagementSystem.BLL.Services.MembersServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;
using GymManagementSystem.DAl.Models;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GymManagementSystem.BLL.Services.MembersServices.Classes;

public class MemberServices : IMemberServices
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAttachmentServices _attachmentServices;
    private readonly IAccountProvisioningService _accountProvisioningService;

    public MemberServices(IUnitOfWork unitOfWork, IMapper mapper, IAttachmentServices attachmentServices,
        IAccountProvisioningService accountProvisioningService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _attachmentServices = attachmentServices;
        _accountProvisioningService = accountProvisioningService;
    }
    public async Task<Result<IEnumerable<MemberViewModel>>> GetMemoriesAsync()
    {
        var members = await _unitOfWork.MemberRepository.GetAllWithRelatedDateAsync();

        return Result<IEnumerable<MemberViewModel>>.Ok(_mapper.Map<IEnumerable<MemberViewModel>>(members));

    }

    public async Task<Result<PagedList<MemberViewModel>>> GetMembersPageAsync(string? search, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 12;

        var (items, total) = await _unitOfWork.MemberRepository.GetPageAsync(search, page, pageSize);

        return Result<PagedList<MemberViewModel>>.Ok(new PagedList<MemberViewModel>
        {
            Items = _mapper.Map<List<MemberViewModel>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            Search = search
        });
    }

    public async Task<Result<int>> AddMemberAsync(CreateMemberViewModel viewModel)
    {
        string? photoName = null;
        try
        {
            if (viewModel.PhotoFile is not null && viewModel.PhotoFile.Length > 0)
            {
                photoName = await _attachmentServices.UploadFile(
                    viewModel.PhotoFile.OpenReadStream(),
                    viewModel.PhotoFile.FileName,
                    "MemberPhotos"
                    );
            }

            viewModel.Photo = photoName;
            var model = _mapper.Map<Member>(viewModel);
            await _unitOfWork.GetRepository<Member>().AddAsync(model);
            var result = await _unitOfWork.SaveChangesAsync() > 0;
            if (result)
                return Result<int>.Ok(model.Id);
            if (photoName is not null)
                await _attachmentServices.DeleteAsync(photoName, "MemberPhotos");
            return Result<int>.Fail("Member Is Not Added");
        }
        catch
        {
            if (photoName is not null)
                await _attachmentServices.DeleteAsync(photoName, "MemberPhotos");
            return Result<int>.Fail("Internal Server Error");
        }
    }

    public async Task<Result<MemberDetailsViewModel?>> GetMemberDetailsAsync(int? id)
    {
        if (id == null || id == 0)
            return Result<MemberDetailsViewModel>.Fail("Id Not Found")!;

        var member = await _unitOfWork.GetRepository<Member>().GetByIdAsync(id.Value);

        if (member == null)
            return Result<MemberDetailsViewModel>.Fail("Member Not Found")!;
        //var model = new MemberDetailsViewModel()
        //{
        //    Id = member.Id,
        //    Name = member.Name,
        //    Email = member.Email,
        //    Gender = member.Gender.ToString(),
        //    Phone = member.Phone,
        //    Photo = member.Photo,
        //    Address = member.Address == null ? "No Address Attached" : $"{member.Address.BuildingNumber} - {member.Address.Street} - {member.Address.City}",
        //    DateOfBirth = member.DateOfBirth.ToString("yyyy-MM-dd"),
        //    //MembershipStartDate = member.MemberShips.Where(ms => ms.IsActive).Select(ms => ms.CreatedAt).FirstOrDefault().ToString("yyyy-MM-dd"),
        //    //MembershipEndDate = member.MemberShips.Where(ms => ms.IsActive).Select(ms => ms.EndDate).FirstOrDefault().ToString("yyyy-MM-dd"),
        //    //PlanName = member.MemberShips.Where(ms => ms.IsActive).Select(ms => ms.Plan.Name).FirstOrDefault()

        //};
        var model = _mapper.Map<MemberDetailsViewModel>(member);
        model.HasLogin = !string.IsNullOrWhiteSpace(member.ApplicationUserId);
        //var model = _mapper.Map<Member , MemberDetailsViewModel>(member);

        var memberShips = await _unitOfWork.GetRepository<MemberShip>().GetAllAsync();
        if (memberShips.Any())
        {
            // Show the running membership when there is one, and otherwise the most recent one
            // that has ended: the member's page used to show dashes after a membership ended,
            // as if the person had never been on a plan.
            var mine = memberShips.Where(ms => ms.MemberId == id).ToList();
            var membership = mine.Where(ms => ms.IsActive).OrderByDescending(ms => ms.EndDate).FirstOrDefault()
                             ?? mine.OrderByDescending(ms => ms.EndDate).FirstOrDefault();

            if (membership is not null)
            {
                model.MembershipStartDate = membership.CreatedAt.ToString("yyyy-MM-dd");
                model.MembershipEndDate = membership.EndDate.ToString("yyyy-MM-dd");
                model.MembershipIsActive = membership.IsActive;
                var plan = await _unitOfWork.GetRepository<Plan>().GetByIdAsync(membership.PlanId);
                if (plan != null)
                    model.PlanName = plan?.Name;
            }
        }


        return Result<MemberDetailsViewModel>.Ok(model)!;
    }

    public async Task<Result<HealthRecordViewModel?>> GetHealthRecordDetailsAsync(int? id)
    {
        if (id == null || id == 0)
            return Result<HealthRecordViewModel>.Fail("Id Not Found")!;
        var member = await _unitOfWork.MemberRepository.GetMemberWithRelatedData(id.Value)
            .AsNoTracking()
            .FirstOrDefaultAsync();
        if (member == null)
            return Result<HealthRecordViewModel>.NotFound("Member Not Found")!;
        if (member.HealthRecord == null)
            return Result<HealthRecordViewModel>.NotFound("This Member Has No Health Record")!;
        //return new HealthRecordViewModel()
        //{
        //    Height = healthRecord.Height,
        //    Weight = healthRecord.Weight,
        //    BloodType = healthRecord.BloodType,
        //    Note = healthRecord.Note
        //};
        var model = _mapper.Map<HealthRecordViewModel>(member.HealthRecord);
        model.MemberName = member.Name;
        return Result<HealthRecordViewModel>.Ok(model)!;
    }

    public async Task<Result<MemberToUpdateViewModel?>> GetMemberToUpdateAsync(int? id)
    {
        if (id == null || id == 0)
            return Result<MemberToUpdateViewModel>.Fail("Id Not Found")!;

        var member = await _unitOfWork.MemberRepository.GetMemberWithRelatedData(id.Value).FirstOrDefaultAsync();

        if (member == null)
            return Result<MemberToUpdateViewModel>.Fail("Member Not Found")!;

        return Result<MemberToUpdateViewModel>.Ok(_mapper.Map<MemberToUpdateViewModel>(member))!;
    }

    public async Task<Result> UpdateMemberAsync(MemberToUpdateViewModel model)
    {
        if (model == null)
            return Result.Fail("Model is null")!;

        var member = await _unitOfWork.MemberRepository.GetMemberWithRelatedData(model.Id).FirstOrDefaultAsync();
        if (member == null)
            return Result.Fail("Member Not Found")!;

        // The picture is validated here as well as in the browser, because the browser check can be skipped.
        var photoError = ValidatePhoto(model.PhotoFile);
        if (photoError is not null)
            return Result.Validation(photoError);

        string? uploadedPhoto = null;
        var previousPhoto = member.Photo;
        try
        {
            if (model.PhotoFile is not null && model.PhotoFile.Length > 0)
            {
                uploadedPhoto = await _attachmentServices.UploadFile(
                    model.PhotoFile.OpenReadStream(),
                    model.PhotoFile.FileName,
                    "MemberPhotos");
            }

            var mappedmember = _mapper.Map(model, member);
            if (!string.IsNullOrWhiteSpace(uploadedPhoto))
                mappedmember.Photo = uploadedPhoto;
            else if (model.RemovePhoto)
                mappedmember.Photo = null;

            await _unitOfWork.GetRepository<Member>().UpdateAsync(mappedmember);
            var saved = await _unitOfWork.SaveChangesAsync() > 0;
            if (!saved)
            {
                if (uploadedPhoto is not null)
                    await _attachmentServices.DeleteAsync(uploadedPhoto, "MemberPhotos");
                return Result.Fail("Member can not be updated");
            }

            if ((uploadedPhoto is not null || model.RemovePhoto) && !string.IsNullOrWhiteSpace(previousPhoto))
                await _attachmentServices.DeleteAsync(previousPhoto, "MemberPhotos");

            return Result.Ok();
        }
        catch (DbUpdateException)
        {
            if (uploadedPhoto is not null)
                await _attachmentServices.DeleteAsync(uploadedPhoto, "MemberPhotos");
            return Result.Validation("That email or phone number is already used by another record.");
        }
        catch
        {
            if (uploadedPhoto is not null)
                await _attachmentServices.DeleteAsync(uploadedPhoto, "MemberPhotos");
            return Result.Fail("Internal Server Error");
        }
    }

    /// <summary>
    /// Checks the picture before it is stored: a friendly message instead of a crash.
    /// </summary>
    private static string? ValidatePhoto(Microsoft.AspNetCore.Http.IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return null;

        if (file.Length > 5 * 1024 * 1024)
            return "The picture is larger than 5 MB. Choose a smaller one.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".gif"))
            return "Only JPG, PNG or GIF pictures can be used.";

        return null;
    }

    public async Task<Result> DeleteMemberAsync(int? id)
    {
        try
        {
            if (id == null || id == 0)
                return Result.Fail("Id Not Found")!;

            var member = await _unitOfWork.GetRepository<Member>().GetByIdAsync(id.Value);

            if (member == null)
                return Result.NotFound("Member Not Found")!;
            // Soft delete: the row and its photo are kept so the member can be restored.
            await _unitOfWork.GetRepository<Member>().DeleteAsync(member);
            var result = await _unitOfWork.SaveChangesAsync() > 0;
            if (result)
            {
                // The linked login must stop working too, otherwise a deleted member can still sign in.
                await _accountProvisioningService.DeactivateLinkedAccountAsync(member.ApplicationUserId);
                return Result.Ok();
            }
            else
                return Result.Fail("Member Can Not Be Deleted");
        }
        catch
        {
            return Result.Fail("Internal Server Error");
        }
    }

    public async Task<bool> IsMemberOwnedByUserAsync(int memberId, string userId)
    {
        var member = await _unitOfWork.GetRepository<Member>().GetByIdAsync(memberId);
        return member?.ApplicationUserId != null
               && string.Equals(member.ApplicationUserId, userId, StringComparison.Ordinal);
    }

    public async Task<int?> GetMemberIdForUserAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return null;
        var members = await _unitOfWork.GetRepository<Member>().GetAllAsync();
        return members.FirstOrDefault(m => string.Equals(m.ApplicationUserId, userId, StringComparison.Ordinal))?.Id;
    }

    public async Task<bool> HasPhotoAsync(int memberId)
    {
        var member = await _unitOfWork.GetRepository<Member>().GetByIdAsync(memberId);
        return !string.IsNullOrWhiteSpace(member?.Photo);
    }

    public async Task<Result> UpdateMemberPhotoAsync(int memberId, Microsoft.AspNetCore.Http.IFormFile? photo, bool remove)
    {
        var member = await _unitOfWork.GetRepository<Member>().GetByIdAsync(memberId);
        if (member is null)
            return Result.NotFound("Member Not Found");

        var photoError = ValidatePhoto(photo);
        if (photoError is not null)
            return Result.Validation(photoError);

        string? uploadedPhoto = null;
        var previousPhoto = member.Photo;
        try
        {
            if (photo is not null && photo.Length > 0)
            {
                uploadedPhoto = await _attachmentServices.UploadFile(photo.OpenReadStream(), photo.FileName, "MemberPhotos");
                if (string.IsNullOrWhiteSpace(uploadedPhoto))
                    return Result.Validation("Only JPG, PNG or GIF pictures up to 5 MB can be used.");
                member.Photo = uploadedPhoto;
            }
            else if (remove)
            {
                member.Photo = null;
            }
            else
            {
                return Result.Ok();
            }

            await _unitOfWork.GetRepository<Member>().UpdateAsync(member);
            var saved = await _unitOfWork.SaveChangesAsync() > 0;
            if (!saved)
            {
                if (uploadedPhoto is not null)
                    await _attachmentServices.DeleteAsync(uploadedPhoto, "MemberPhotos");
                return Result.Fail("The picture could not be saved.");
            }

            if (!string.IsNullOrWhiteSpace(previousPhoto) && previousPhoto != member.Photo)
                await _attachmentServices.DeleteAsync(previousPhoto, "MemberPhotos");

            return Result.Ok();
        }
        catch
        {
            if (uploadedPhoto is not null)
                await _attachmentServices.DeleteAsync(uploadedPhoto, "MemberPhotos");
            return Result.Fail("Internal Server Error");
        }
    }

    public async Task<IEnumerable<MemberForDropDownListViewModel>> GetMembersForDropDownListAsync()
           => _mapper.Map<IEnumerable<MemberForDropDownListViewModel>>(await _unitOfWork.GetRepository<Member>().GetAllAsync());
}