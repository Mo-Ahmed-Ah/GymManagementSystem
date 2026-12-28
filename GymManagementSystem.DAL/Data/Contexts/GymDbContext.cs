using GymManagementSystem.DAl.Models;
using GymManagementSystem.DAL.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using System.Linq.Expressions;

namespace GymManagementSystem.DAL.Data.Contexts;

public class GymDbContext : IdentityDbContext<ApplicationUser>
{
    public GymDbContext(DbContextOptions<GymDbContext> options) : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        modelBuilder.Entity<ApplicationUser>(
            au =>
            {
                au.Property(a => a.FristName).HasColumnType("varchar").HasMaxLength(50);
                au.Property(a => a.LastName).HasColumnType("varchar").HasMaxLength(50);
                au.Property(a => a.Photo).HasColumnType("varchar").HasMaxLength(300);
                au.HasQueryFilter(u => !u.IsDeleted);
            }
            );

        // Soft delete: every entity that derives from BaseEntity is hidden once IsDeleted is set.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var body = Expression.Not(Expression.Property(parameter, nameof(BaseEntity.IsDeleted)));
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, parameter));
        }
    }

    public DbSet<Plan> Plans { get; set; }
    public DbSet<Trainer> Trainers { get; set; }
    public DbSet<Member> Members { get; set; }
    public DbSet<Session> Sessions { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<HealthRecord> HealthRecords { get; set; }
    public DbSet<MemberSession> MemberSessions { get; set; }
    public DbSet<MemberShip> MemberShips { get; set; }

}
