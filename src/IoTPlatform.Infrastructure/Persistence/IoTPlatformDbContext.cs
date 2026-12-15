using IoTPlatform.Application.Abstractions.Repositories;
using IoTPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IoTPlatform.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the platform. It is provider-neutral: SQL Server is chosen by
/// <see cref="DesignTimeDbContextFactory"/>, SQLite by the unit-test helper.
/// </summary>
/// <remarks>
/// Each member adds the <c>DbSet</c> for their own entities here (A: DeviceAssets, B: TelemetryMetrics
/// and AlertRules, C: MaintenanceLogs). Mappings go in <c>Persistence/Configurations</c> and are applied automatically.
/// </remarks>
public sealed class IoTPlatformDbContext : DbContext, IUnitOfWork
{
    public IoTPlatformDbContext(DbContextOptions<IoTPlatformDbContext> options)
        : base(options)
    {
    }

    public DbSet<DeviceAsset> DeviceAssets => Set<DeviceAsset>();
    public DbSet<MaintenanceLog> MaintenanceLogs => Set<MaintenanceLog>();
    public DbSet<AlertRule> AlertRules => Set<AlertRule>();
    public DbSet<TelemetryMetric> TelemetryMetrics => Set<TelemetryMetric>();

    /// <summary>
    /// Every time in the domain is UTC, but the database (datetime2) does not store the "kind" of a DateTime,
    /// so values read back would be <see cref="DateTimeKind.Unspecified"/> and the API would send them without "Z".
    /// This converter marks every DateTime read from the database as UTC. It changes no column, so no migration is needed.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IoTPlatformDbContext).Assembly);
    }
}
