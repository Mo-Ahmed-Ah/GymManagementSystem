using GymManagementSystem.DAL.Models;
using System.Linq.Expressions;

namespace GymManagementSystem.DAL.Repositories.Interfaces;

public interface ISessionRepository : IRepository<Session>
{
    public Task<(IReadOnlyList<Session> Items, int Total)> GetPageWithTrainerAndCategoryAsync(string? search, int page, int pageSize, bool includeDeletedTrainers = false, int? trainerId = null);
    public Task<IEnumerable<Session>> GetAllSessiosWithTrainerAndCategoryAsync(Expression<Func<Session, bool>> expression = null!, bool includeDeletedTrainers = false);
    public Task<bool> IsTrainerDeletedAsync(int sessionId);
    public Task<int> GetCountOfBookedSlotsAsync(int sessionId);
    public Task<Session> GetSessionByIdWithTrainerAndCategoryAsync(int sessionId);
}
