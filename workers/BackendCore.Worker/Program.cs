using BackendCore.Worker;
using BackendCore.Application.Jobs;
using BackendCore.Infrastructure.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddKeyPerFile("/run/backendcore-config", optional: true);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
var connection = builder.Configuration.GetConnectionString("BackendCore")
    ?? throw new InvalidOperationException("Worker requires a restricted SQL connection and reviewed Infrastructure migrations.");
var parsed = new SqlConnectionStringBuilder(connection);
if (parsed.TrustServerCertificate || parsed.Encrypt == SqlConnectionEncryptOption.Optional ||
    string.Equals(parsed.UserID, "sa", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Worker requires trusted SQL TLS and a restricted runtime identity.");
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<JobsDbContext>(o => o.UseSqlServer(connection,
    s => s.MigrationsHistoryTable("__EFMigrationsHistory", "Infrastructure")));
builder.Services.AddScoped<IJobQueue, SqlJobQueue>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
