using BackendCore.Application.Common;
using BackendCore.Domain.Common;
using BackendCore.Domain.HumanResource;
using BackendCore.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BackendCore.Infrastructure.Persistence;

public sealed class BusinessAudit
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ActorId { get; set; }
    public Guid ResourceId { get; set; }
    public string ResourceType { get; set; } = "";
    public string Action { get; set; } = "";
    public DateTime OccurredDate { get; set; }
}

public class BusinessDbContext(DbContextOptions options, IActor actor, IDateTimeProvider clock)
    : DbContext(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<BusinessAudit> Audits => Set<BusinessAudit>();
    protected virtual string? MigrationSchema => null;

    protected override void OnModelCreating(ModelBuilder model)
    {
        var company = model.Entity<Company>();
        Configure(company, "Companies", "Organization");
        company.Property(x => x.Code).HasMaxLength(100).IsRequired();
        company.Property(x => x.Name).HasMaxLength(250).IsRequired();
        company.Property(x => x.Description).HasMaxLength(500);
        company.HasAlternateKey(x => new { x.TenantId, x.Id });
        company.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
        company.HasQueryFilter(x => x.TenantId == actor.TenantId && !x.IsDeleted);

        var employee = model.Entity<Employee>();
        Configure(employee, "Employees", "HumanResource");
        employee.Property(x => x.Code).HasColumnName("EmployeeNumber").HasMaxLength(100).IsRequired();
        employee.Property(x => x.Name).HasColumnName("FullName").HasMaxLength(250).IsRequired();
        employee.HasOne<Company>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        employee.HasIndex(x => new { x.TenantId, x.CompanyId, x.Code }).HasDatabaseName("IX_Employees_TenantId_CompanyId_EmployeeNumber")
            .IsUnique().HasFilter("[IsDeleted] = 0");
        employee.HasIndex(x => new { x.TenantId, x.UserId })
            .IsUnique().HasFilter("[UserId] IS NOT NULL AND [IsDeleted] = 0");
        employee.HasQueryFilter(x => x.TenantId == actor.TenantId && !x.IsDeleted &&
            Companies.Any(c => c.Id == x.CompanyId && c.IsActive));

        var audit = model.Entity<BusinessAudit>();
        audit.ToTable("BusinessEvents", "Audit");
        audit.HasKey(x => x.Id);
        audit.Property(x => x.ResourceType).HasMaxLength(100);
        audit.Property(x => x.Action).HasMaxLength(40);
        audit.Property(x => x.OccurredDate).HasColumnType("datetime2(3)");
        audit.HasIndex(x => new { x.TenantId, x.OccurredDate, x.Id });
        audit.HasQueryFilter(x => x.TenantId == actor.TenantId);
        // Runtime unit of work spans modules; each owning context migrates only its schema.
        foreach (var entity in model.Model.GetEntityTypes())
            if (entity.GetSchema() != MigrationSchema) entity.SetIsTableExcludedFromMigrations(true);
    }

    private static void Configure<T>(EntityTypeBuilder<T> entity, string table, string schema) where T : AuditableEntity
    {
        entity.ToTable(table, schema);
        entity.HasKey(x => x.Id);
        entity.Property(x => x.RowVersion).IsRowVersion();
        entity.Property(x => x.CreatedDate).HasColumnType("datetime2(3)");
        entity.Property(x => x.UpdatedDate).HasColumnType("datetime2(3)");
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => SaveChangesAsync(true, cancellationToken);

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        if (!acceptAllChangesOnSuccess) throw new InvalidOperationException("Audited persistence requires accepted tracking state.");
        ChangeTracker.DetectChanges();
        if (ChangeTracker.Entries<BusinessAudit>().Any(e => e.State != EntityState.Added && e.State != EntityState.Unchanged))
            throw new InvalidOperationException("Business audit is append-only.");
        var changed = ChangeTracker.Entries<AuditableEntity>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
        var now = clock.LocalNow;
        foreach (var entry in changed)
        {
            if (actor.UserId == Guid.Empty || actor.TenantId == Guid.Empty || entry.Entity.TenantId != actor.TenantId)
                throw new AccessDeniedException();
            if (entry.State == EntityState.Deleted) throw new InvalidOperationException("Physical deletion is prohibited.");
            if (entry.State == EntityState.Modified && (entry.Property(x => x.TenantId).IsModified ||
                entry.Property(x => x.CreatedBy).IsModified || entry.Property(x => x.CreatedDate).IsModified))
                throw new AccessDeniedException();
            entry.Entity.Stamp(actor.UserId, now, entry.State == EntityState.Added);
            Audits.Add(new BusinessAudit
            {
                TenantId = actor.TenantId,
                ActorId = actor.UserId,
                ResourceId = entry.Entity.Id,
                ResourceType = entry.Metadata.ClrType.Name,
                Action = entry.State.ToString(),
                OccurredDate = now
            });
        }
        return base.SaveChangesAsync(true, cancellationToken);
    }

    public override int SaveChanges() => throw new InvalidOperationException("Use asynchronous audited persistence.");
    public override int SaveChanges(bool acceptAllChangesOnSuccess) => throw new InvalidOperationException("Use asynchronous audited persistence.");
}
