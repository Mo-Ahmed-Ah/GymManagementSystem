using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.ViewModels.MemberViewModels;

namespace GymManagementSystem.BLL.Services.MembersServices.Interfaces;

public interface IMemberServices
{
    public Task<Result<IEnumerable<MemberViewModel>>> GetMemoriesAsync();
    public Task<Result<PagedList<MemberViewModel>>> GetMembersPageAsync(string? search, int page, int pageSize);
    public Task<Result<int>> AddMemberAsync(CreateMemberViewModel model);
    public Task<Result<MemberDetailsViewModel>> GetMemberDetailsAsync(int? id);
    public Task<Result<HealthRecordViewModel?>> GetHealthRecordDetailsAsync(int? id);
    public Task<Result<MemberToUpdateViewModel?>> GetMemberToUpdateAsync(int? id);
    public Task<Result> UpdateMemberAsync(MemberToUpdateViewModel member);
    public Task<Result> DeleteMemberAsync(int? id);
    public Task<bool> IsMemberOwnedByUserAsync(int memberId, string userId);
    public Task<int?> GetMemberIdForUserAsync(string userId);
    public Task<bool> HasPhotoAsync(int memberId);
    public Task<Result> UpdateMemberPhotoAsync(int memberId, Microsoft.AspNetCore.Http.IFormFile? photo, bool remove);
    public Task<IEnumerable<MemberForDropDownListViewModel>> GetMembersForDropDownListAsync();
}
