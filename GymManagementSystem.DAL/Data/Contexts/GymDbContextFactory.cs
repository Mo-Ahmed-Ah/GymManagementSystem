using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GymManagementSystem.DAL.Data.Contexts;

/// <summary>
/// Used only by the EF Core tools (dotnet ef migrations / database update).
/// It lets migrations be created without starting the web app or needing a live database.
/// </summary>
public class GymDbContextFactory : IDesignTimeDbContextFactory<GymDbContext>
{
    public GymDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("GYM_DB_CONNECTION")
            ?? "Server=localhost;Database=GymDb;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<GymDbContext>();
        optionsBuilder.UseSqlServer(connectionString);
        return new GymDbContext(optionsBuilder.Options);
    }
}
