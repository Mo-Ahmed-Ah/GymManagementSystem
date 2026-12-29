using GymManagementSystem.DAL.Data.Contexts;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GymManagementSystem.DAL.Repositories.Classes;

public class MemberRepository : Repository<Member>, IMemberRepository
{

    public MemberRepository(GymDbContext context) : base(context)
    {

    }

    public async Task<IEnumerable<Member>> GetAllWithRelatedDateAsync(bool tracking = false)
    {
        if (tracking)
            return await _context.Members.AsTracking().Include(m => m.HealthRecord).Include(m => m.MemberShips).Include(m => m.MemberSessions).ToListAsync();
        return await _context.Members.Include(m => m.HealthRecord).Include(m => m.MemberShips).Include(m => m.MemberSessions).ToListAsync();
    }

    public async Task<(IReadOnlyList<Member> Items, int Total)> GetPageAsync(string? search, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 12;

        var query = _context.Members.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(m => m.Name.Contains(term)
                                  || m.Email.Contains(term)
                                  || m.Phone.Contains(term));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(m => m.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(m => m.HealthRecord)
            .Include(m => m.MemberShips)
            .Include(m => m.MemberSessions)
            .ToListAsync();

        return (items, total);
    }

    public IQueryable<Member> GetMemberWithRelatedData(int id)
    {
        return _context.Members
            .Where(m => m.Id == id)
            .Include(m => m.HealthRecord)
            .Include(m => m.MemberShips)
            .Include(m => m.MemberSessions);
    }
}
