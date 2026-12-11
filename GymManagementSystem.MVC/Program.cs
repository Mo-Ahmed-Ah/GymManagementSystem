using GymManagementSystem.DAL.Data.Contexts;
using GymManagementSystem.DAL.Repositories.Classes;
using GymManagementSystem.DAL.Repositories.Interfaces;
using GymManagementSystem.PL.Extensions.Services.DependencyInjection;
using GymManagementSystem.PL.Extensions.Services.SeedData;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace GymManagementSystem.MVC;

public class Program
{
    public static async Task Main(string[] args)
    {
        var environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        var bootstrapLoggerConfiguration = new LoggerConfiguration()
            .WriteTo.File("Logs/bootstrap-.log", rollingInterval: RollingInterval.Day);

        if (string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase))
        {
            bootstrapLoggerConfiguration.WriteTo.Console();
        }

        Log.Logger = bootstrapLoggerConfiguration.CreateBootstrapLogger();

        try
        {
            Log.Information("Application host starting up...");

            var builder = WebApplication.CreateBuilder(args);

            builder.Host.UseSerilog((context, services, loggerConfiguration) =>
            {
                loggerConfiguration
                    .ReadFrom.Configuration(context.Configuration)
                    .Enrich.FromLogContext()
                    .Enrich.WithProperty("ApplicationName", "GymManagementSystem")
                    .Enrich.WithProperty(
                        "Environment",
                        context.HostingEnvironment.EnvironmentName)
                    .Filter.ByExcluding(logEvent =>
                        logEvent.Properties.TryGetValue("RequestPath", out var requestPath) &&
                        requestPath.ToString().Contains(
                            "/health",
                            StringComparison.OrdinalIgnoreCase));
            });

            builder.Services.AddControllersWithViews()
                .AddViewLocalization(LanguageViewLocationExpanderFormat.Suffix);

            var connectionString = builder.Configuration.GetConnectionString("DefConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'DefConnection' is not configured for "
                    + $"the {builder.Environment.EnvironmentName} environment.");
            }

            builder.Services.AddDbContext<GymDbContext>(options =>
            {
                options.UseSqlServer(connectionString);
            });

            builder.Services.AddHttpContextAccessor();

            builder.Services
                .AddRepositories()
                .AddServiceClasses()
                .AddScoped<IUnitOfWork, UnitOfWork>()
                .AddProfiles()
                .AddValidations()
                .AddLocalizationServices()
                .AddEntities();

            builder.Services.AddTransient<ViewAwareStringLocalizer>();

            var app = builder.Build();

            app.UseSerilogRequestLogging();

            app.AddLocalizationPipeline();

            await app.SeedingData();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Account}/{action=Login}/{id?}")
                .WithStaticAssets();

            await app.RunAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application host terminated unexpectedly");
        }
        finally
        {
            Log.Information("Host shut down complete. Flushing log buffers.");
            await Log.CloseAndFlushAsync();
        }
    }
}