using GymManagementSystem.DAL.Data.Contexts;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GymManagementSystem.DAL.Repositories.Classes;

public class RecycleBinRepository : IRecycleBinRepository
{
    private readonly GymDbContext _context;

    public RecycleBinRepository(GymDbContext context)
    {
        _context = context;
    }

    public IQueryable<TEntity> All<TEntity>() where TEntity : class
        => _context.Set<TEntity>().IgnoreQueryFilters();

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
}
