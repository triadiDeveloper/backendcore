using BackendCore.Application.Common;
using BackendCore.Application.HumanResource;
using BackendCore.Application.Organization;
using BackendCore.Application.Security;
using BackendCore.Infrastructure.Authorization;
using BackendCore.Infrastructure.Identity;
using BackendCore.Infrastructure.Persistence;
using BackendCore.Infrastructure.Security;
using BackendCore.Infrastructure.Time;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BackendCore.Infrastructure;

public static class Registration
{
    public static IServiceCollection AddBackendCorePersistence(this IServiceCollection services, string connection, string zone)
    {
        var parsed = new SqlConnectionStringBuilder(connection);
        if (parsed.TrustServerCertificate || parsed.Encrypt == SqlConnectionEncryptOption.Optional ||
            string.Equals(parsed.UserID, "sa", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Runtime SQL requires trusted TLS and a restricted application identity.");
        services.AddSingleton(TimeProvider.System);
        var timeZone = BusinessClock.Resolve(zone);
        services.AddSingleton<IDateTimeProvider>(sp => new BusinessClock(sp.GetRequiredService<TimeProvider>(), timeZone));
        services.AddDbContext<BusinessDbContext>(o => o.UseSqlServer(connection));
        services.AddDbContext<IdentityDbContext>(o => o.UseSqlServer(connection, s => s.MigrationsHistoryTable("__EFMigrationsHistory", "Identity")));
        services.AddDbContext<AuthorizationDbContext>(o => o.UseSqlServer(connection, s => s.MigrationsHistoryTable("__EFMigrationsHistory", "Authorization")));
        services.AddDbContext<SecurityDbContext>(o => o.UseSqlServer(connection, s => s.MigrationsHistoryTable("__EFMigrationsHistory", "Security")));
        services.AddScoped<ISessionValidator, SqlSessionValidator>();
        services.AddScoped<IAccessControl, SqlAccessControl>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<ITransactionManager, TransactionManager>();
        services.AddScoped<CompanyService>();
        services.AddScoped<EmployeeService>();
        return services;
    }
}
