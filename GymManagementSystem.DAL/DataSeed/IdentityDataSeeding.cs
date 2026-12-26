using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GymManagementSystem.DAL.DataSeed;

/// <summary>
/// Creates the four roles the app authorises against. The accounts that go with
/// them are created by <see cref="DefaultAccountDataSeeding"/>.
/// </summary>
public static class IdentityDataSeeding
{
    public static async Task SeedIdentityDataAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
        if (await roleManager.Roles.AnyAsync())
        {
            logger.LogInformation("The roles are already in the database");
            return;
        }

        var roles = new List<IdentityRole>
        {
            new("SuperAdmin"),
            new("Admin"),
            new("Trainer"),
            new("Member")
        };

        foreach (var role in roles)
        {
            if (await roleManager.RoleExistsAsync(role.Name!))
                continue;

            var result = await roleManager.CreateAsync(role);
            if (result.Succeeded)
                logger.LogInformation("Created the role {Role}", role.Name);
            else
                logger.LogError("Could not create the role {Role}: {Errors}", role.Name,
                    string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
