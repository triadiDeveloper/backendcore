using BackendCore.Application.Security;
using BackendCore.Domain.Security;
using BackendCore.Infrastructure.Identity;
using BackendCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BackendCore.Infrastructure.Security;

public sealed class AuthenticationSession
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public string Issuer { get; set; } = "";
    public string Subject { get; set; } = "";
    public string SessionId { get; set; } = "";
    public string SecurityStamp { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public DateTimeOffset AuthenticatedAt { get; set; }
    public AuthenticationMethod AuthenticationMethod { get; set; }
    public bool UserVerified { get; set; }
    public bool TrustedIssuerAssurance { get; set; }
    public bool IsRestricted { get; set; } = true;
    public int AssurancePolicyVersion { get; set; }
    public Guid? DeviceId { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class SecurityDbContext(DbContextOptions<SecurityDbContext> options) : DbContext(options)
{
    public DbSet<AuthenticationSession> Sessions => Set<AuthenticationSession>();
    public DbSet<PasskeyChallenge> PasskeyChallenges => Set<PasskeyChallenge>();
    public DbSet<BoundDevice> Devices => Set<BoundDevice>();
    public DbSet<FactorSecurityEvent> FactorEvents => Set<FactorSecurityEvent>();
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => SaveChangesAsync(true, cancellationToken);
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        if (ChangeTracker.Entries<FactorSecurityEvent>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Security events are append-only.");
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
    public override int SaveChanges() => throw new InvalidOperationException("Use asynchronous security persistence.");
    public override int SaveChanges(bool acceptAllChangesOnSuccess) => throw new InvalidOperationException("Use asynchronous security persistence.");
    protected override void OnModelCreating(ModelBuilder model)
    {
        var session = model.Entity<AuthenticationSession>();
        session.ToTable("Sessions", "Security");
        session.HasKey(x => x.Id);
        session.Property(x => x.Issuer).HasMaxLength(256);
        session.Property(x => x.Subject).HasMaxLength(256);
        session.Property(x => x.SessionId).HasMaxLength(256);
        session.Property(x => x.SecurityStamp).HasMaxLength(256);
        session.Property(x => x.RowVersion).IsRowVersion();
        session.HasIndex(x => new { x.Issuer, x.Subject, x.SessionId }).IsUnique();
        session.HasIndex(x => new { x.TenantId, x.UserId, x.ExpiresAt });
        PasskeyModel.Configure(model);
    }
}

public sealed class SqlSessionValidator(SecurityDbContext sessions, IdentityDbContext identity, TimeProvider clock) : ISessionValidator
{
    public async Task<VerifiedSession?> ValidateAsync(string issuer, string subject, string sessionId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(issuer) || issuer.Length > 256 || string.IsNullOrWhiteSpace(subject) || subject.Length > 256 ||
            string.IsNullOrWhiteSpace(sessionId) || sessionId.Length > 256) return null;
        var now = clock.GetUtcNow();
        var session = await sessions.Sessions.AsNoTracking().SingleOrDefaultAsync(s => s.Issuer == issuer && s.Subject == subject &&
            s.SessionId == sessionId && s.RevokedAt == null && s.ExpiresAt > now, ct);
        if (session is null || session.TenantId == Guid.Empty || session.UserId == Guid.Empty) return null;
        var user = await identity.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == session.UserId && u.TenantId == session.TenantId &&
            u.IsActive && u.SecurityStamp == session.SecurityStamp && (u.LockoutEnd == null || u.LockoutEnd <= now), ct);
        if (user is null || session.IsRestricted || user.AssurancePolicyVersion != session.AssurancePolicyVersion) return null;
        var required = AssurancePolicy.Resolve([AssuranceRequirement.Mfa, user.RequiredAssurance], user.IsPrivileged, false, false);
        var assurance = new AssuranceEvidence(session.AuthenticationMethod, session.AuthenticatedAt, session.UserVerified, session.TrustedIssuerAssurance);
        return AssurancePolicy.Satisfies(assurance, required, now, TimeSpan.FromHours(8))
            ? new(session.TenantId, session.UserId)
            {
                Id = session.Id,
                AuthenticatedAt = session.AuthenticatedAt,
                Method = session.AuthenticationMethod,
                UserVerified = session.UserVerified,
                PolicyVersion = session.AssurancePolicyVersion,
                DeviceId = session.DeviceId,
                Issuer = session.Issuer,
                Subject = session.Subject
            } : null;
    }
}

public sealed class SecurityDesignFactory : IDesignTimeDbContextFactory<SecurityDbContext>
{
    public SecurityDbContext CreateDbContext(string[] args) => new(DesignOptions.For<SecurityDbContext>("Security"));
}
