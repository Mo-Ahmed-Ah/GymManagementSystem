using GymManagementSystem.DAL.Data.Contexts;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace GymManagementSystem.DAL.Repositories.Classes;

public class MembershipRepository : Repository<MemberShip>, IMembershipRepository
{
    public MembershipRepository(GymDbContext gymDbContext) : base(gymDbContext)
    {

    }


    public async Task<(IReadOnlyList<MemberShip> Items, int Total)> GetPageWithRelatedDataAsync(
        string? search, string? state, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 12;

        var now = DateTime.Now;
        IQueryable<MemberShip> query = _context.MemberShips.AsNoTracking()
            .Include(ms => ms.Plan)
            .Include(ms => ms.Member);

        query = state?.ToLowerInvariant() switch
        {
            "active" => query.Where(ms => ms.EndDate > now),
            "expired" => query.Where(ms => ms.EndDate <= now),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(ms => ms.Member.Name.Contains(term)
                                   || ms.Member.Email.Contains(term)
                                   || ms.Plan.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(ms => ms.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<IEnumerable<MemberShip>> GetAllMembershipsWithRelatedDataAsync(Expression<Func<MemberShip, bool>>? expession, CancellationToken cancellationToken = default)
    {
        IQueryable<MemberShip> memberShips = _context.MemberShips.AsNoTracking()
                                             .Include(ms => ms.Plan)
                                             .Include(ms => ms.Member);
        if (expession is not null)
            memberShips = memberShips.Where(expession);
        return await memberShips.ToListAsync(cancellationToken);

    }
}
