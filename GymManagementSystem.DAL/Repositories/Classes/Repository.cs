using GymManagementSystem.DAL.Data.Contexts;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace GymManagementSystem.DAL.Repositories.Classes;

public class Repository<TEntity> : IRepository<TEntity> where TEntity : BaseEntity, new()
{
    protected readonly GymDbContext _context;
    private readonly DbSet<TEntity> _set;
    public Repository(GymDbContext context)
    {
        _context = context;
        _set = context.Set<TEntity>();
    }
    public async Task AddAsync(TEntity plan)
    {
        await _set.AddAsync(plan);
    }

    public async Task<bool> AnyAsync(Expression<Func<TEntity, bool>>? condition = null)
                => condition == null ? await _set.AsNoTracking().AnyAsync() : await _set.AsNoTracking().AnyAsync(condition);

    public async Task<int> CountAsync(Expression<Func<TEntity, bool>>? condition = null)
        => condition == null ? await _set.AsNoTracking().CountAsync() : await _set.AsNoTracking().CountAsync(condition);

    public Task DeleteAsync(TEntity entity)
    {
        // Soft delete: keep the row, mark it, and let the global query filter hide it.
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.Now;
        _set.Update(entity);
        return Task.CompletedTask;
    }

    public Task HardDeleteAsync(TEntity entity)
    {
        _set.Remove(entity);
        return Task.CompletedTask;
    }

    public async Task<(IReadOnlyList<TEntity> Items, int Total)> GetPagedAsync(
        Expression<Func<TEntity, bool>>? condition,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy,
        int page,
        int pageSize,
        params Expression<Func<TEntity, object>>[] includes)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 12;

        IQueryable<TEntity> query = _set.AsNoTracking();
        if (condition is not null)
            query = query.Where(condition);
        foreach (var include in includes)
            query = query.Include(include);

        var total = await query.CountAsync();
        var items = await orderBy(query)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<TEntity?> FristOrDefaultAsync(Expression<Func<TEntity, bool>>? condition = null, CancellationToken cancellationToken = default, bool tracking = false)
    {
        if (condition == null)
            return tracking ? await _set.FirstOrDefaultAsync(cancellationToken) : await _set.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        else
            return tracking ? await _set.FirstOrDefaultAsync(condition, cancellationToken) : await _set.AsNoTracking().FirstOrDefaultAsync(condition, cancellationToken);
    }

    public IEnumerable<TEntity> GetAll(Expression<Func<TEntity, bool>>? condition = null, bool tracking = false)
    {
        if (condition == null)
            return tracking ? _set.ToList() : _set.AsNoTracking().ToList();
        else
            return tracking ? _set.Where(condition).ToList() : _set.AsNoTracking().Where(condition).ToList();
    }

    public async Task<IEnumerable<TEntity>> GetAllAsync(Expression<Func<TEntity, bool>>? condition = null, bool tracking = false)
    {
        if (condition == null)
            return tracking ? await _set.ToListAsync() : await _set.AsNoTracking().ToListAsync();
        else
            return tracking ? await _set.Where(condition).ToListAsync() : await _set.AsNoTracking().Where(condition).ToListAsync();
    }

    public async Task<TEntity?> GetByIdAsync(int id)
    {
        return await _set.FindAsync(id);
    }

    public async Task UpdateAsync(TEntity plan)
    {
        _set.Update(plan);
    }


}
