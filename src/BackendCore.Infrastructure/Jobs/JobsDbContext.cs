using BackendCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BackendCore.Infrastructure.Jobs;

public sealed class DurableJob
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Kind { get; set; } = "";
    public Guid ReferenceId { get; set; }
    public string State { get; set; } = "Pending";
    public bool ReplaySafe { get; set; }
    public int Attempts { get; set; }
    public int MaximumAttempts { get; set; } = 5;
    public DateTimeOffset AvailableAt { get; set; }
    public Guid? LeaseToken { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class JobHistory
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid JobId { get; set; }
    public Guid TenantId { get; set; }
    public string Outcome { get; set; } = "";
    public int Attempt { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}

public sealed class JobsDbContext(DbContextOptions<JobsDbContext> options) : DbContext(options)
{
    public DbSet<DurableJob> Jobs => Set<DurableJob>();
    public DbSet<JobHistory> History => Set<JobHistory>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        var job = model.Entity<DurableJob>();
        job.ToTable("Jobs", "Infrastructure", t =>
        {
            t.HasCheckConstraint("CK_Jobs_Attempts", "[Attempts] >= 0 AND [MaximumAttempts] BETWEEN 1 AND 20");
            t.HasCheckConstraint("CK_Jobs_State", "[State] IN ('Pending','Processing','Completed','DeadLetter','Review')");
        });
        job.HasKey(x => x.Id);
        job.Property(x => x.Kind).HasMaxLength(100);
        job.Property(x => x.State).HasMaxLength(20);
        job.Property(x => x.RowVersion).IsRowVersion();
        job.HasIndex(x => new { x.State, x.AvailableAt, x.LeaseUntil });
        job.HasIndex(x => new { x.TenantId, x.Kind, x.ReferenceId }).IsUnique();
        var history = model.Entity<JobHistory>();
        history.ToTable("JobHistory", "Infrastructure");
        history.HasKey(x => x.Id);
        history.Property(x => x.Outcome).HasMaxLength(20);
        history.HasOne<DurableJob>().WithMany().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Restrict);
        history.HasIndex(x => new { x.TenantId, x.JobId, x.RecordedAt });
    }
}

public sealed class JobsDesignFactory : IDesignTimeDbContextFactory<JobsDbContext>
{
    public JobsDbContext CreateDbContext(string[] args) => new(DesignOptions.For<JobsDbContext>("Infrastructure"));
}
