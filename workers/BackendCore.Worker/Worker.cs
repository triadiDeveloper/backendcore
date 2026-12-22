using BackendCore.Application.Jobs;

namespace BackendCore.Worker;

public class Worker(IServiceScopeFactory scopes, ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var queue = scope.ServiceProvider.GetRequiredService<IJobQueue>();
                var lease = await queue.ClaimAsync(stoppingToken);
                if (lease is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }
                var handlers = scope.ServiceProvider.GetServices<IJobHandler>().Where(h => h.Kind == lease.Kind).ToArray();
                if (handlers.Length != 1 || (lease.ReplaySafe && !handlers[0].ReplaySafe))
                {
                    await queue.FinishAsync(lease, JobOutcome.DeadLetter, stoppingToken);
                    logger.LogWarning("Job rejected because its registered handler contract is unavailable");
                    continue;
                }
                using var execution = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                var handling = handlers[0].ExecuteAsync(lease, execution.Token);
                try
                {
                    while (!handling.IsCompleted)
                    {
                        var heartbeat = Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
                        if (await Task.WhenAny(handling, heartbeat) == handling) break;
                        // Independent DbContext prevents concurrent EF use while the handler executes.
                        using var renewalScope = scopes.CreateScope();
                        var renewalQueue = renewalScope.ServiceProvider.GetRequiredService<IJobQueue>();
                        if (!await renewalQueue.RenewAsync(lease, stoppingToken))
                        {
                            execution.Cancel();
                            logger.LogWarning("Job lease lost; handler cancellation requested");
                            break;
                        }
                    }
                    if (execution.IsCancellationRequested) continue;
                    var outcome = await handling;
                    if (!await queue.FinishAsync(lease, outcome, stoppingToken))
                        logger.LogWarning("Job completion rejected by lease fencing");
                }
                finally
                {
                    await execution.CancelAsync();
                    try { await handling.WaitAsync(TimeSpan.FromSeconds(20)); }
                    catch (OperationCanceledException) when (execution.IsCancellationRequested) { }
                    catch (TimeoutException)
                    {
                        // A noncooperative consumer cannot be killed safely in process. Never record success.
                        logger.LogCritical("Job handler did not honor cancellation within the shutdown deadline");
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception)
            {
                // Leave uncertain execution under its lease. Recovery consults the persisted replay-safety contract.
                logger.LogError("Worker iteration failed; no success receipt was recorded");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
