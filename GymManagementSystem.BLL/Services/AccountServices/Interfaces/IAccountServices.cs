using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.ViewModels.AccountViwModels;
using GymManagementSystem.DAL.Models;

namespace GymManagementSystem.BLL.Services.AccountServices.Interfaces;

public interface IAccountServices
{
    public Task<Result<ApplicationUser>> Login(LoginViewModel model);
    public Task<Result<ApplicationUser>> GetUserAsync(string userId);
    public Task<IEnumerable<string>> GetRolesAsync(ApplicationUser user);
    public Task<Result> UpdateProfileAsync(string userId, EditProfileViewModel model);
    public Task<Result> DeleteAccountAsync(string userId);
    public Task<Result> ChangePasswordAsync(string userId, ChangePasswordViewModel model);
    public Task LogoutAsync();
    public Task<Result> UpdatePhotoAsync(string userId, Microsoft.AspNetCore.Http.IFormFile? photo, bool remove);
    public (Stream stream, string contentType)? GetPhotoFile(ApplicationUser user);
}
