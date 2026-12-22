using BackendCore.Application.Common;
using BackendCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;

namespace BackendCore.EnterpriseApi;

public sealed record RuntimeState(bool Configured);
public sealed record SafeCompression;

public sealed class ReadinessCheck(IServiceScopeFactory scopes, RuntimeState state) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!state.Configured) return HealthCheckResult.Unhealthy("Required configuration unavailable.");
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BusinessDbContext>();
            // Verifies business schema availability without returning any sensitive row data.
            await db.Companies.IgnoreQueryFilters().Select(c => c.Id).Take(1).ToArrayAsync(cancellationToken);
            var identity = scope.ServiceProvider.GetRequiredService<BackendCore.Infrastructure.Identity.IdentityDbContext>();
            await identity.Users.AsNoTracking().Select(u => new { u.Id, u.NativeCredentialsEnabled, u.AssurancePolicyVersion })
                .Take(1).ToArrayAsync(cancellationToken);
            var security = scope.ServiceProvider.GetRequiredService<BackendCore.Infrastructure.Security.SecurityDbContext>();
            await security.Sessions.AsNoTracking().Select(s => new { s.Id, s.DeviceId }).Take(1).ToArrayAsync(cancellationToken);
            if (scope.ServiceProvider.GetService<BackendCore.Infrastructure.Security.NativePasskeySettings>() is not null)
            {
                var protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("BackendCore.Readiness.v1");
                if (protector.Unprotect(protector.Protect("probe")) != "probe")
                    return HealthCheckResult.Unhealthy("Required key protection is unavailable.");
                await identity.UserPasskeys.AnyAsync(cancellationToken);
                await security.PasskeyChallenges.AsNoTracking().Select(c => c.Id).Take(1).ToArrayAsync(cancellationToken);
                await security.Devices.AsNoTracking().Select(d => d.Id).Take(1).ToArrayAsync(cancellationToken);
                await security.FactorEvents.AsNoTracking().Select(e => e.Id).Take(1).ToArrayAsync(cancellationToken);
            }
            return HealthCheckResult.Healthy();
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        { return HealthCheckResult.Unhealthy("A required dependency is unavailable."); }
    }
}

public sealed class SafeExceptionHandler(IProblemDetailsService problems, ILogger<SafeExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var status = exception switch
        {
            ArgumentException => 400,
            AccessDeniedException => 403,
            ResourceNotFoundException => 404,
            ConcurrencyException => 412,
            ConflictException => 409,
            _ => 500
        };
        logger.LogWarning("Request failed with status {Status}; correlation {CorrelationId}", status, context.TraceIdentifier);
        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new()
            {
                Status = status,
                Title = status == 500 ? "Request could not be completed." : "Request rejected.",
                Extensions = { ["correlationId"] = context.TraceIdentifier }
            }
        });
    }
}
