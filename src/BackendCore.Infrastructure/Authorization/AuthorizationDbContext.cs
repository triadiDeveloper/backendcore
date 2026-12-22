using BackendCore.Application.Common;
using BackendCore.Infrastructure.Identity;
using BackendCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BackendCore.Infrastructure.Authorization;

public sealed class RolePermission
{
    public Guid TenantId { get; set; }
    public Guid RoleId { get; set; }
    public string Permission { get; set; } = "";
}

public sealed class CompanyGrant
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid CompanyId { get; set; }
}

public sealed class AuthorizationDbContext(DbContextOptions<AuthorizationDbContext> options) : DbContext(options)
{
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<CompanyGrant> CompanyGrants => Set<CompanyGrant>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        var permission = model.Entity<RolePermission>();
        permission.ToTable("RolePermissions", "Authorization");
        permission.HasKey(x => new { x.TenantId, x.RoleId, x.Permission });
        permission.Property(x => x.Permission).HasMaxLength(150);
        var grant = model.Entity<CompanyGrant>();
        grant.ToTable("CompanyGrants", "Authorization");
        grant.HasKey(x => new { x.TenantId, x.UserId, x.CompanyId });
    }
}

public sealed class SqlAccessControl(AuthorizationDbContext authorization, IdentityDbContext identity, IActor actor) : IAccessControl
{
    public async Task RequireAsync(string permission, Guid? companyId, CancellationToken ct)
    {
        if (actor.TenantId == Guid.Empty || actor.UserId == Guid.Empty) throw new AccessDeniedException();
        if (!await identity.Users.AnyAsync(u => u.TenantId == actor.TenantId && u.Id == actor.UserId && u.IsActive, ct))
            throw new AccessDeniedException();
        var roles = await (from membership in identity.UserRoles
                           join role in identity.Roles on membership.RoleId equals role.Id
                           where membership.UserId == actor.UserId && role.TenantId == actor.TenantId
                           select role.Id).ToArrayAsync(ct);
        if (!await authorization.RolePermissions.AnyAsync(p => p.TenantId == actor.TenantId &&
            roles.Contains(p.RoleId) && p.Permission == permission, ct)) throw new AccessDeniedException();
        if (companyId is { } company && !await authorization.CompanyGrants.AnyAsync(g => g.TenantId == actor.TenantId &&
            g.UserId == actor.UserId && g.CompanyId == company, ct)) throw new AccessDeniedException();
    }

    public async Task<IReadOnlyCollection<Guid>> CompanyIdsAsync(CancellationToken ct)
    {
        if (actor.TenantId == Guid.Empty || actor.UserId == Guid.Empty) throw new AccessDeniedException();
        return await authorization.CompanyGrants.Where(g => g.TenantId == actor.TenantId && g.UserId == actor.UserId)
            .Select(g => g.CompanyId).Take(1001).ToArrayAsync(ct) is { Length: <= 1000 } grants
            ? grants : throw new InvalidOperationException("Company grant limit exceeded.");
    }
}

public sealed class AuthorizationDesignFactory : IDesignTimeDbContextFactory<AuthorizationDbContext>
{
    public AuthorizationDbContext CreateDbContext(string[] args) => new(DesignOptions.For<AuthorizationDbContext>("Authorization"));
}
