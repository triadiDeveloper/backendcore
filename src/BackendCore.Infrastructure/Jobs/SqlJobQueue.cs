using BackendCore.Application.Jobs;
using Microsoft.EntityFrameworkCore;

namespace BackendCore.Infrastructure.Jobs;

public sealed class SqlJobQueue(JobsDbContext db, TimeProvider clock) : IJobQueue
{
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(60);

    public async Task<JobLease?> ClaimAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var until = now + LeaseDuration;
        var token = Guid.NewGuid();
        // Unknown non-idempotent outcomes cannot be automatically replayed after worker loss.
        await db.Jobs.Where(j => j.State == "Processing" && j.LeaseUntil <= now &&
            (!j.ReplaySafe || j.Attempts >= j.MaximumAttempts))
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.State, "Review")
                .SetProperty(j => j.LeaseToken, (Guid?)null).SetProperty(j => j.LeaseUntil, (DateTimeOffset?)null), ct);
        var jobs = await db.Jobs.FromSqlInterpolated($"""
            ;WITH Candidate AS (
                SELECT TOP (1) * FROM [Infrastructure].[Jobs] WITH (UPDLOCK, READPAST, READCOMMITTEDLOCK)
                WHERE [Attempts] < [MaximumAttempts] AND (
                    ([State] = 'Pending' AND [AvailableAt] <= {now}) OR
                    ([State] = 'Processing' AND [ReplaySafe] = 1 AND [LeaseUntil] <= {now}))
                ORDER BY [AvailableAt], [Id]
            )
            UPDATE Candidate SET [State] = 'Processing', [LeaseToken] = {token},
                [LeaseUntil] = {until}, [Attempts] = [Attempts] + 1
            OUTPUT INSERTED.*;
            """).AsNoTracking().ToArrayAsync(ct);
        var job = jobs.SingleOrDefault();
        return job is null ? null : new(job.Id, job.TenantId, job.CompanyId, job.Kind, job.ReferenceId,
            token, job.Attempts, job.ReplaySafe);
    }

    public async Task<bool> RenewAsync(JobLease lease, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return await db.Jobs.Where(j => j.Id == lease.Id && j.TenantId == lease.TenantId &&
            j.State == "Processing" && j.LeaseToken == lease.LeaseToken && j.LeaseUntil > now)
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.LeaseUntil, now + LeaseDuration), ct) == 1;
    }

    public async Task<bool> FinishAsync(JobLease lease, JobOutcome outcome, CancellationToken ct)
    {
        if (!Enum.IsDefined(outcome)) throw new ArgumentException("Unknown outcome.");
        var now = clock.GetUtcNow();
        var delay = TimeSpan.FromSeconds(Math.Min(3600, Math.Pow(2, Math.Min(lease.Attempt, 10)) * 5) + Random.Shared.Next(0, 6));
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var state = outcome switch
        {
            JobOutcome.Completed => "Completed",
            JobOutcome.DeadLetter => "DeadLetter",
            JobOutcome.Review => "Review",
            JobOutcome.Retry when !lease.ReplaySafe => "Review",
            JobOutcome.Retry => "Pending",
            _ => throw new ArgumentException("Unknown outcome.")
        };
        var affected = await db.Jobs.Where(j => j.Id == lease.Id && j.TenantId == lease.TenantId &&
            j.State == "Processing" && j.LeaseToken == lease.LeaseToken && j.LeaseUntil > now)
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.State,
                    j => state == "Pending" && j.Attempts >= j.MaximumAttempts ? "DeadLetter" : state)
                .SetProperty(j => j.AvailableAt, now + delay)
                .SetProperty(j => j.LeaseToken, (Guid?)null).SetProperty(j => j.LeaseUntil, (DateTimeOffset?)null), ct);
        if (affected != 1) return false;
        db.History.Add(new()
        {
            JobId = lease.Id,
            TenantId = lease.TenantId,
            Attempt = lease.Attempt,
            Outcome = outcome.ToString(),
            RecordedAt = now
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
