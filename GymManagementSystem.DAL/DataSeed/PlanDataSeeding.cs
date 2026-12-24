using GymManagementSystem.DAl.Models;
using GymManagementSystem.DAL.Data.Contexts;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace GymManagementSystem.DAL.DataSeed;

public static class PlanDataSeeding
{
    public static async Task SeedAsync(GymDbContext gymDbContext, string seedFolderPath, ILogger logger)
    {
        try
        {

            if (!gymDbContext.Plans.Any())
            {
                logger.LogInformation("Start To Add Plans");
                var plans = LoadDataFromJsonFile<Plan>(seedFolderPath, "plans.json");
                await gymDbContext.Plans.AddRangeAsync(plans);
                logger.LogInformation($"Plans Seeded With Count = {plans.Count}");
            }
            else
            {
                // Plans seeded before the Arabic columns existed: fill the Arabic text without touching prices or names.
                var seedPlans = LoadDataFromJsonFile<Plan>(seedFolderPath, "plans.json");
                var existingPlans = await gymDbContext.Plans.ToListAsync();
                var updated = 0;
                foreach (var existing in existingPlans)
                {
                    var seed = seedPlans.FirstOrDefault(p => p.Name == existing.Name);
                    if (seed is null)
                        continue;
                    if (string.IsNullOrWhiteSpace(existing.NameAr) && !string.IsNullOrWhiteSpace(seed.NameAr))
                    {
                        existing.NameAr = seed.NameAr;
                        updated++;
                    }
                    if (string.IsNullOrWhiteSpace(existing.DescriptionAr) && !string.IsNullOrWhiteSpace(seed.DescriptionAr))
                    {
                        existing.DescriptionAr = seed.DescriptionAr;
                        updated++;
                    }
                }
                if (updated > 0)
                    logger.LogInformation($"Arabic plan text backfilled for {updated} field(s)");
            }
            if (gymDbContext.ChangeTracker.HasChanges())
                await gymDbContext.SaveChangesAsync();
            else
                logger.LogInformation($"Plans Seeded Already");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Plans Data Seed Faild");
            throw;
        }
    }

    private static List<T> LoadDataFromJsonFile<T>(string folderPath, string fileName)
    {
        var FilePath = Path.Combine(folderPath, fileName);

        if (!File.Exists(FilePath))
            throw new FileNotFoundException($"Seed File Not Found : {FilePath}");
        var data = File.ReadAllText(FilePath);

        var returnedData = JsonSerializer.Deserialize<List<T>>(data, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        return returnedData ?? [];
    }
}
