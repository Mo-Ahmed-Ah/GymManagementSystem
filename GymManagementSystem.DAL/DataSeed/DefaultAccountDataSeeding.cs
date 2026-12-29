using GymManagementSystem.DAl.Models;
using GymManagementSystem.DAL.Data.Contexts;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GymManagementSystem.DAL.DataSeed;

/// <summary>
/// Gives the demo one working sign-in for every role, and links the Trainer and
/// Member ones to a real record so those roles land on a page with something on it.
/// Runs on every start and only creates what is missing, so an existing database
/// picks the accounts up without losing its data and without resetting passwords
/// that someone already changed.
/// </summary>
public static class DefaultAccountDataSeeding
{
    /// <summary>The password every default account is created with.</summary>
    public const string DefaultPassword = "P@ssw0rd";

    private sealed record DefaultAccount(
        string Role,
        string Email,
        string FirstName,
        string LastName,
        string Phone,
        DateOnly DateOfBirth,
        Gender Gender,
        Specialty Specialty = Specialty.GeneralFitness);

    private static readonly DefaultAccount[] Accounts =
    [
        new("SuperAdmin", "superadmin@gym.demo", "System", "SuperAdmin", "01000000001",
            new DateOnly(1990, 1, 1), Gender.Male),
        new("Admin", "admin@gym.demo", "Gym", "Admin", "01000000002",
            new DateOnly(1992, 3, 15), Gender.Female),
        new("Trainer", "trainer@gym.demo", "Demo", "Trainer", "01000000003",
            new DateOnly(1995, 6, 20), Gender.Male, Specialty.Strength),
        new("Member", "member@gym.demo", "Demo", "Member", "01000000004",
            new DateOnly(2000, 9, 12), Gender.Male)
    ];

    public static async Task SeedAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        GymDbContext db,
        ILogger logger)
    {
        foreach (var account in Accounts)
        {
            await SeedRoleAsync(roleManager, account.Role, logger);
            var user = await SeedUserAsync(userManager, account, logger);
            if (user is null)
                continue;

            switch (account.Role)
            {
                case "Trainer":
                    await SeedTrainerRecordAsync(db, user, account, logger);
                    break;
                case "Member":
                    await SeedMemberRecordAsync(db, user, account, logger);
                    break;
            }
        }

        await RepairSeededCategoriesAndSpecialtiesAsync(db, logger);
    }

    /// <summary>
    /// The categories and the Specialty enum have to agree, because a session may only be
    /// created when the trainer's specialty matches the category name. Two things drifted:
    /// the "Boxing" category was seeded as "Bocing", and the demo trainer sat on
    /// GeneralFitness, which no category parses to, so a fresh database could not create a
    /// single session. This only touches the seeded category row and the demo trainer, and
    /// only when they are still in the state the seed left them in.
    /// </summary>
    private static async Task RepairSeededCategoriesAndSpecialtiesAsync(GymDbContext db, ILogger logger)
    {
        var typo = await db.Categories.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.CategoryName == "Bocing");
        if (typo is not null)
        {
            var already = await db.Categories.IgnoreQueryFilters().AnyAsync(c => c.CategoryName == "Boxing");
            if (already)
            {
                typo.IsDeleted = true;
                typo.DeletedAt = DateTime.Now;
                logger.LogInformation("Default accounts: retired the duplicate 'Bocing' category");
            }
            else
            {
                typo.CategoryName = "Boxing";
                logger.LogInformation("Default accounts: renamed the category 'Bocing' to 'Boxing'");
            }
            await db.SaveChangesAsync();
        }

        var categories = await db.Categories.IgnoreQueryFilters().Select(c => c.CategoryName).ToListAsync();
        var demo = await db.Trainers.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Email == "trainer@gym.demo");
        if (demo is null || demo.Specialty != Specialty.GeneralFitness)
            return;

        var matchesSomething = categories.Any(name =>
            Enum.TryParse<Specialty>(name, ignoreCase: true, out var parsed) && parsed == demo.Specialty);
        if (matchesSomething)
            return;

        demo.Specialty = Specialty.Strength;
        await db.SaveChangesAsync();
        logger.LogInformation("Default accounts: gave the demo trainer the Strength specialty so sessions can be created");
    }

    private static async Task SeedRoleAsync(RoleManager<IdentityRole> roleManager, string role, ILogger logger)
    {
        if (await roleManager.RoleExistsAsync(role))
            return;

        var created = await roleManager.CreateAsync(new IdentityRole(role));
        if (created.Succeeded)
            logger.LogInformation("Default accounts: created role {Role}", role);
        else
            logger.LogError("Default accounts: could not create role {Role}: {Errors}", role,
                string.Join(" ", created.Errors.Select(e => e.Description)));
    }

    private static async Task<ApplicationUser?> SeedUserAsync(
        UserManager<ApplicationUser> userManager, DefaultAccount account, ILogger logger)
    {
        var user = await userManager.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == account.Email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = account.Email,
                Email = account.Email,
                EmailConfirmed = true,
                FristName = account.FirstName,
                LastName = account.LastName,
                PhoneNumber = account.Phone
            };

            var created = await userManager.CreateAsync(user, DefaultPassword);
            if (!created.Succeeded)
            {
                logger.LogError("Default accounts: could not create {Email}: {Errors}", account.Email,
                    string.Join(" ", created.Errors.Select(e => e.Description)));
                return null;
            }

            logger.LogInformation("Default accounts: created {Role} login {Email}", account.Role, account.Email);
        }
        else if (user.IsDeleted)
        {
            // Someone removed this account on purpose. Recreating it would fight them,
            // so leave it alone and say so in the log.
            logger.LogWarning("Default accounts: {Email} exists but is disabled, so it was left as it is", account.Email);
            return null;
        }

        if (!await userManager.IsInRoleAsync(user, account.Role))
        {
            var added = await userManager.AddToRoleAsync(user, account.Role);
            if (added.Succeeded)
                logger.LogInformation("Default accounts: gave {Email} the role {Role}", account.Email, account.Role);
            else
                logger.LogError("Default accounts: could not give {Email} the role {Role}: {Errors}", account.Email,
                    account.Role, string.Join(" ", added.Errors.Select(e => e.Description)));
        }

        return user;
    }

    private static async Task SeedTrainerRecordAsync(
        GymDbContext db, ApplicationUser user, DefaultAccount account, ILogger logger)
    {
        var linked = await db.Trainers.IgnoreQueryFilters()
            .AnyAsync(t => t.ApplicationUserId == user.Id);
        if (linked)
            return;

        var trainer = await db.Trainers.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Email == account.Email);

        if (trainer is null)
        {
            trainer = new Trainer
            {
                Name = $"{account.FirstName} {account.LastName}",
                Email = account.Email,
                Phone = account.Phone,
                DateOfBirth = account.DateOfBirth,
                Gender = account.Gender,
                Specialty = account.Specialty,
                Address = DemoAddress(account),
                CreatedAt = DateTime.Now
            };
            db.Trainers.Add(trainer);
            logger.LogInformation("Default accounts: created the Trainer record for {Email}", account.Email);
        }

        trainer.ApplicationUserId = user.Id;
        await db.SaveChangesAsync();
    }

    private static async Task SeedMemberRecordAsync(
        GymDbContext db, ApplicationUser user, DefaultAccount account, ILogger logger)
    {
        var linked = await db.Members.IgnoreQueryFilters()
            .AnyAsync(m => m.ApplicationUserId == user.Id);
        if (linked)
            return;

        var member = await db.Members.IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.Email == account.Email);

        if (member is null)
        {
            member = new Member
            {
                Name = $"{account.FirstName} {account.LastName}",
                Email = account.Email,
                Phone = account.Phone,
                DateOfBirth = account.DateOfBirth,
                Gender = account.Gender,
                Address = DemoAddress(account),
                CreatedAt = DateTime.Now
            };
            db.Members.Add(member);
            await db.SaveChangesAsync();
            logger.LogInformation("Default accounts: created the Member record for {Email}", account.Email);
        }

        member.ApplicationUserId = user.Id;
        await db.SaveChangesAsync();

        var hasHealthRecord = await db.HealthRecords.IgnoreQueryFilters()
            .AnyAsync(h => h.MemberId == member.Id);
        if (!hasHealthRecord)
        {
            db.HealthRecords.Add(new HealthRecord
            {
                MemberId = member.Id,
                Height = 175,
                Weight = 75,
                BloodType = "O+",
                Note = "Demo record.",
                CreatedAt = DateTime.Now
            });
            await db.SaveChangesAsync();
            logger.LogInformation("Default accounts: created the health record for {Email}", account.Email);
        }

        var hasActiveMembership = await db.MemberShips.IgnoreQueryFilters()
            .AnyAsync(m => m.MemberId == member.Id && m.EndDate > DateTime.Now);
        if (hasActiveMembership)
            return;

        var plan = await db.Plans.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.IsActive);
        if (plan is null)
        {
            logger.LogWarning("Default accounts: no active plan, so the demo member has no membership and cannot book");
            return;
        }

        db.MemberShips.Add(new MemberShip
        {
            MemberId = member.Id,
            PlanId = plan.Id,
            CreatedAt = DateTime.Now,
            EndDate = DateTime.Now.AddDays(plan.DurationDays > 0 ? plan.DurationDays : 30)
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Default accounts: gave {Email} an active membership on the plan {Plan}", account.Email, plan.Name);
    }

    private static Address DemoAddress(DefaultAccount account) => new()
    {
        Street = "Demo Street",
        City = "Alexandria",
        BuildingNumber = 1
    };
}
