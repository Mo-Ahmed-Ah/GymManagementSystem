using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.ViewModels.SessionViewModels;

namespace GymManagementSystem.BLL.Services.SessionsServices.Interfaces;

public interface ISessionsServices
{
    public Task<int?> GetSessionTrainerIdAsync(int? sessionId);
    public Task<Result<IEnumerable<SessionViewModel>?>> GetSessionsAsync(bool includeDeletedTrainerSessions = false);
    public Task<Result<PagedList<SessionViewModel>>> GetSessionsPageAsync(bool includeDeletedTrainerSessions, string? search, int page, int pageSize, int? trainerId = null);
    public Task<Result> CreateSeassionAsync(CreateSessionViewModel model);
    public Task<Result<SessionViewModel>> GetSessionDetailsAsync(int? sessionId);
    public Task<Result<UpdateSessionViewModel>> GetSessionToUpdateAsync(int? sessionId);
    public Task<Result> UpdateSessionAsync(UpdateSessionViewModel? model);
    public Task<Result> DeleteSessionAsync(int? sessionId);
}
