using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using BackendCore.Infrastructure.Persistence;
using BackendCore.Domain.Security;

namespace BackendCore.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public Guid TenantId { get; set; }
    public bool IsActive { get; set; }
    public bool IsPrivileged { get; set; }
    public AssuranceRequirement RequiredAssurance { get; set; } = AssuranceRequirement.StrongMfa;
    public int AssurancePolicyVersion { get; set; } = 1;
    public bool NativeCredentialsEnabled { get; set; }
}

public sealed class ApplicationRole : IdentityRole<Guid>
{
    public Guid TenantId { get; set; }
}

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    protected override Version SchemaVersion => IdentitySchemaVersions.Version3;
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("Identity");
        builder.Entity<ApplicationUser>().HasAlternateKey(x => new { x.TenantId, x.Id });
        builder.Entity<ApplicationRole>().HasAlternateKey(x => new { x.TenantId, x.Id });
        // Preserve framework uniqueness; one normalized username is owned by one native account.
        builder.Entity<ApplicationUser>().HasIndex(x => new { x.TenantId, x.IsActive });
    }
}

public sealed class IdentityDesignFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args) => new(DesignOptions.For<IdentityDbContext>("Identity"));
}
