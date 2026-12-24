using GymManagementSystem.DAL.Data.Contexts;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace GymManagementSystem.DAL.Repositories.Classes;

public class SessionRepository : Repository<Session>, ISessionRepository
{
    public SessionRepository(GymDbContext dbContext) : base(dbContext) { }
    public async Task<IEnumerable<Session>> GetAllSessiosWithTrainerAndCategoryAsync(Expression<Func<Session, bool>> expression = null!, bool includeDeletedTrainers = false)
    {
        IQueryable<Session> query = _context.Sessions
            .AsNoTracking()
            .Include(x => x.Trainer)
            .Include(x => x.Category);

        if (includeDeletedTrainers)
        {
            // Staff view: keep sessions whose trainer was soft-deleted, but still hide deleted sessions.
            query = query.IgnoreQueryFilters().Where(s => !s.IsDeleted);
        }

        if (expression != null)
            query = query.Where(expression);

        return await query.ToListAsync();
    }

    public async Task<bool> IsTrainerDeletedAsync(int sessionId)
        => await _context.Sessions
            .IgnoreQueryFilters()
            .Where(s => s.Id == sessionId)
            .Select(s => s.Trainer.IsDeleted)
            .FirstOrDefaultAsync();

    public async Task<int> GetCountOfBookedSlotsAsync(int sessionId)
    {
        return await _context.MemberSessions.AsNoTracking().Where(x => x.SessionId == sessionId).CountAsync();
    }

    public async Task<Session> GetSessionByIdWithTrainerAndCategoryAsync(int sessionId)
            => await _context.Sessions
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(s => !s.IsDeleted && s.Id == sessionId)
                .Include(x => x.Trainer)
                .Include(x => x.Category)
                .FirstOrDefaultAsync();


}
