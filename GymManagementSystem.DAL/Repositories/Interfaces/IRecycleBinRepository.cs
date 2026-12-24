namespace GymManagementSystem.DAL.Repositories.Interfaces;

/// <summary>
/// Unfiltered access for the recycle bin: reads and restores rows that the global
/// soft-delete query filters normally hide.
/// </summary>
public interface IRecycleBinRepository
{
    IQueryable<TEntity> All<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync();
}
