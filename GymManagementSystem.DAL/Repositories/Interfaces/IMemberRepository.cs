using GymManagementSystem.DAL.Models;

namespace GymManagementSystem.DAL.Repositories.Interfaces;

public interface IMemberRepository : IRepository<Member>
{
    public IQueryable<Member> GetMemberWithRelatedData(int id);
    public Task<IEnumerable<Member>> GetAllWithRelatedDateAsync(bool tracking = false);
    public Task<(IReadOnlyList<Member> Items, int Total)> GetPageAsync(string? search, int page, int pageSize);
}
