using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.ViewModels.RecycleBinViewModels;

namespace GymManagementSystem.BLL.Services.RecycleBinServices.Interfaces;

public interface IRecycleBinService
{
    Task<RecycleBinViewModel> GetDeletedRecordsAsync(string? search = null);
    Task<Result> RestoreAsync(string type, string id);
}
