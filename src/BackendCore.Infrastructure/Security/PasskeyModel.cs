using BackendCore.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace BackendCore.Infrastructure.Security;

public sealed class PasskeyChallenge
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid SessionId { get; set; }
    public int PolicyVersion { get; set; }
    public PasskeyPurpose Purpose { get; set; }
    public Guid? ResourceId { get; set; }
    public string ProtectedState { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class BoundDevice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public Guid SessionId { get; set; }
    public int PolicyVersion { get; set; }
    public string KeyId { get; set; } = "";
    public string CredentialDigest { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class FactorSecurityEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public string Event { get; set; } = "";
    public DateTime OccurredDate { get; set; }
}

internal static class PasskeyModel
{
    public static void Configure(ModelBuilder model)
    {
        var challenge = model.Entity<PasskeyChallenge>();
        challenge.ToTable("PasskeyChallenges", "Security");
        challenge.HasKey(x => x.Id);
        challenge.Property(x => x.ProtectedState).IsRequired();
        challenge.Property(x => x.RowVersion).IsRowVersion();
        challenge.HasIndex(x => new { x.TenantId, x.UserId, x.SessionId, x.CreatedAt });

        var device = model.Entity<BoundDevice>();
        device.ToTable("Devices", "Security");
        device.HasKey(x => x.Id);
        device.HasAlternateKey(x => new { x.TenantId, x.UserId, x.SessionId, x.Id });
        device.Property(x => x.CredentialDigest).HasMaxLength(64).IsRequired();
        device.Property(x => x.KeyId).HasMaxLength(100).IsRequired();
        device.Property(x => x.RowVersion).IsRowVersion();
        device.HasIndex(x => new { x.TenantId, x.UserId, x.SessionId, x.CredentialDigest }).IsUnique();
        device.HasIndex(x => new { x.TenantId, x.UserId, x.ExpiresAt });

        device.HasOne<AuthenticationSession>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.UserId, x.SessionId })
            .HasPrincipalKey(x => new { x.TenantId, x.UserId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        model.Entity<AuthenticationSession>().HasOne<BoundDevice>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.UserId, x.Id, x.DeviceId })
            .HasPrincipalKey(x => new { x.TenantId, x.UserId, x.SessionId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        challenge.HasOne<AuthenticationSession>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.UserId, x.SessionId })
            .HasPrincipalKey(x => new { x.TenantId, x.UserId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        ConfigureAudit(model, true);
    }

    internal static void ConfigureAudit(ModelBuilder model, bool exclude)
    {
        var audit = model.Entity<FactorSecurityEvent>();
        audit.ToTable("SecurityEvents", "Audit", table => table.ExcludeFromMigrations(exclude));
        audit.HasKey(x => x.Id);
        audit.Property(x => x.Event).HasMaxLength(100);
        audit.Property(x => x.OccurredDate).HasColumnType("datetime2(3)");
        audit.HasIndex(x => new { x.TenantId, x.UserId, x.OccurredDate });
    }
}
