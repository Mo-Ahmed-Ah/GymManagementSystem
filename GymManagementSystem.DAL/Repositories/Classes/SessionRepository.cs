using GymManagementSystem.DAL.Data.Contexts;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace GymManagementSystem.DAL.Repositories.Classes;

public class SessionRepository : Repository<Session>, ISessionRepository
{
    public SessionRepository(GymDbContext dbContext) : base(dbContext) { }
    public async Task<(IReadOnlyList<Session> Items, int Total)> GetPageWithTrainerAndCategoryAsync(
        string? search, int page, int pageSize, bool includeDeletedTrainers = false, int? trainerId = null)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 12;

        IQueryable<Session> query = _context.Sessions
            .AsNoTracking()
            .Include(x => x.Trainer)
            .Include(x => x.Category);

        if (includeDeletedTrainers)
            query = query.IgnoreQueryFilters().Where(s => !s.IsDeleted);

        if (trainerId is not null)
            query = query.Where(s => s.TrainerId == trainerId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => s.Description.Contains(term)
                                  || s.Category.CategoryName.Contains(term)
                                  || s.Trainer.Name.Contains(term));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(s => s.StartDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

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
