using IoTPlatform.Infrastructure.Persistence;
using IoTPlatform.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

namespace IoTPlatform.Api.Startup;

/// <summary>
/// Builds and fills the database when the API starts (only if <c>Database:MigrateOnStartup</c> is true, e.g. in Docker).
/// </summary>
public static class DatabaseStartup
{
    public const int MaxAttempts = 10;
    public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Applies the EF Core migrations, then loads the JSON seed data (the loader does nothing if devices already exist).
    /// The migration is retried because SQL Server in Docker needs some seconds before it accepts connections.
    /// </summary>
    public static async Task MigrateAndSeedAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IoTPlatformDbContext>();
        var seedLoader = scope.ServiceProvider.GetRequiredService<JsonSeedLoader>();
        // Own category: "Microsoft.AspNetCore.*" is filtered to Warning in appsettings.json, so ILogger<WebApplication> would hide the info lines.
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseStartup).FullName!);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await context.Database.MigrateAsync(cancellationToken);
                break;
            }
            catch (Exception ex) when (attempt < MaxAttempts)
            {
                logger.LogWarning("Database not ready (attempt {Attempt}/{MaxAttempts}): {Error}. Retrying in {Delay} s.",
                    attempt, MaxAttempts, ex.Message, RetryDelay.TotalSeconds);
                await Task.Delay(RetryDelay, cancellationToken);
            }
        }

        logger.LogInformation("Database migrated. Seeding sample data if the database is empty.");
        await seedLoader.SeedAsync(context, cancellationToken);
    }
}
