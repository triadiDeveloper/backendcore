using BackendCore.Application.Common;
using BackendCore.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BackendCore.Infrastructure.Persistence;

public sealed class OrganizationDbContext(DbContextOptions<OrganizationDbContext> options, IActor actor, IDateTimeProvider clock)
    : BusinessDbContext(options, actor, clock)
{
    protected override string MigrationSchema => "Organization";
}

public sealed class HumanResourceDbContext(DbContextOptions<HumanResourceDbContext> options, IActor actor, IDateTimeProvider clock)
    : BusinessDbContext(options, actor, clock)
{
    protected override string MigrationSchema => "HumanResource";
}

public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options, IActor actor, IDateTimeProvider clock)
    : BusinessDbContext(options, actor, clock)
{
    protected override string MigrationSchema => "Audit";
    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        BackendCore.Infrastructure.Security.PasskeyModel.ConfigureAudit(model, false);
    }
}

internal sealed record DesignActor : IActor
{
    public Guid TenantId => Guid.Empty;
    public Guid UserId => Guid.Empty;
}

internal static class DesignOptions
{
    // Model generation never opens a connection. Applying scripts requires an explicit configured principal.
    public static DbContextOptions<T> For<T>(string schema) where T : DbContext =>
        new DbContextOptionsBuilder<T>().UseSqlServer(
            Environment.GetEnvironmentVariable("BACKENDCORE_MIGRATION_CONNECTION") ??
            "Server=localhost;Database=BackendCore_DesignOnly;Integrated Security=true;Encrypt=true;TrustServerCertificate=false",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options;
    public static IDateTimeProvider Clock => new BusinessClock(TimeProvider.System, BusinessClock.Resolve("Asia/Jakarta"));
}

public sealed class OrganizationDesignFactory : IDesignTimeDbContextFactory<OrganizationDbContext>
{
    public OrganizationDbContext CreateDbContext(string[] args) => new(DesignOptions.For<OrganizationDbContext>("Organization"), new DesignActor(), DesignOptions.Clock);
}

public sealed class HumanResourceDesignFactory : IDesignTimeDbContextFactory<HumanResourceDbContext>
{
    public HumanResourceDbContext CreateDbContext(string[] args) => new(DesignOptions.For<HumanResourceDbContext>("HumanResource"), new DesignActor(), DesignOptions.Clock);
}

public sealed class AuditDesignFactory : IDesignTimeDbContextFactory<AuditDbContext>
{
    public AuditDbContext CreateDbContext(string[] args) => new(DesignOptions.For<AuditDbContext>("Audit"), new DesignActor(), DesignOptions.Clock);
}
