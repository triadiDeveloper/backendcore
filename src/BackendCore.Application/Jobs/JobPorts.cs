namespace BackendCore.Application.Jobs;

public sealed record JobLease(Guid Id, Guid TenantId, Guid CompanyId, string Kind, Guid ReferenceId,
    Guid LeaseToken, int Attempt, bool ReplaySafe);
public enum JobOutcome { Completed, Retry, DeadLetter, Review }

public interface IJobQueue
{
    Task<JobLease?> ClaimAsync(CancellationToken cancellationToken);
    Task<bool> RenewAsync(JobLease lease, CancellationToken cancellationToken);
    Task<bool> FinishAsync(JobLease lease, JobOutcome outcome, CancellationToken cancellationToken);
}

/// <summary>Handlers own transactional inbox deduplication and resource scope checks. External unknown outcomes require review.</summary>
public interface IJobHandler
{
    string Kind { get; }
    bool ReplaySafe { get; }
    Task<JobOutcome> ExecuteAsync(JobLease lease, CancellationToken cancellationToken);
}
