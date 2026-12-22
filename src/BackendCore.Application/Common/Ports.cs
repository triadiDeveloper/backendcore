using BackendCore.Domain.Common;

namespace BackendCore.Application.Common;

public interface IActor
{
    Guid TenantId { get; }
    Guid UserId { get; }
}

public interface IDateTimeProvider
{
    DateTimeOffset Instant { get; }
    DateTime LocalNow { get; }
    DateTimeOffset WithOffset(DateTime localTime);
}

public interface IAccessControl
{
    Task RequireAsync(string permission, Guid? companyId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Guid>> CompanyIdsAsync(CancellationToken cancellationToken);
}

public sealed record PageRequest(int Offset = 0, int Limit = 50, string? Search = null)
{
    public void Validate()
    {
        if (Offset < 0 || Offset > 100_000 || Limit is < 1 or > 100 || Search?.Length > 100)
            throw new ArgumentException("Query exceeds permitted bounds.");
    }
}

public sealed record Page<T>(IReadOnlyList<T> Items, int Total, int Offset, int Limit);

public interface IRepository<T> where T : AuditableEntity
{
    Task<T?> FindAsync(Guid id, bool includeDeleted, CancellationToken cancellationToken);
    void Add(T entity);
    void ExpectVersion(T entity, byte[] version);
}

public interface ITransactionManager
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> command, CancellationToken cancellationToken);
}

public sealed class AccessDeniedException() : Exception("Access denied.");
public sealed class ResourceNotFoundException() : Exception("Resource not found.");
public sealed class ConcurrencyException() : Exception("Resource changed; reload and retry.");
public sealed class ConflictException(string message) : Exception(message);
