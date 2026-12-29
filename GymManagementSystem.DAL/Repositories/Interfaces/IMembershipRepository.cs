using GymManagementSystem.DAL.Models;
using System.Linq.Expressions;

namespace GymManagementSystem.DAL.Repositories.Interfaces;

public interface IMembershipRepository : IRepository<MemberShip>
{
    public Task<(IReadOnlyList<MemberShip> Items, int Total)> GetPageWithRelatedDataAsync(
        string? search, string? state, int page, int pageSize, CancellationToken cancellationToken = default);
    public Task<IEnumerable<MemberShip>> GetAllMembershipsWithRelatedDataAsync(Expression<Func<MemberShip, bool>>? expession, CancellationToken cancellationToken = default);
}
