using BackendCore.Application.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BackendCore.Infrastructure.Persistence;

public sealed class TransactionManager(BusinessDbContext db) : ITransactionManager
{
    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> command, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null) throw new InvalidOperationException("Nested transactions are prohibited.");
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        try
        {
            var result = await command(ct);
            await db.SaveChangesAsync(ct);
            // Never retry commit: a transport failure can leave an uncertain outcome.
            await transaction.CommitAsync(ct);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw new ConcurrencyException();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        {
            db.ChangeTracker.Clear();
            throw new ConflictException("A unique value or relationship conflicts with existing data.");
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
        // Disposal attempts rollback of uncommitted transactions; no operation is automatically retried.
    }
}
