using System.Threading.RateLimiting;
using BackendCore.Application.Common;
using BackendCore.Application.Organization;
using BackendCore.Application.HumanResource;
using BackendCore.Infrastructure;
using BackendCore.Infrastructure.Persistence;
using BackendCore.Infrastructure.Security;
using BackendCore.Security;
using BackendCore.EnterpriseApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.OData.Extensions;
using Microsoft.AspNetCore.OData;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDataProtection().SetApplicationName("BackendCore/EnterpriseApi");
builder.Services.AddControllers().AddOData();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new() { Title = "BackendCore Enterprise API", Version = "v1" });
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header
        });
    });
}
builder.Configuration.AddKeyPerFile("/run/backendcore-config", optional: true);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 65_536);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<SafeExceptionHandler>();
builder.Services.AddBackendCoreAuthentication(builder.Configuration["Authentication:Authority"], builder.Configuration["Authentication:Audience"]);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.GlobalLimiter = PartitionedRateLimiter.Create<Microsoft.AspNetCore.Http.HttpContext, string>(_ =>
        RateLimitPartition.GetFixedWindowLimiter("global", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 500, Window = TimeSpan.FromSeconds(1), QueueLimit = 0, AutoReplenishment = true }));
});
builder.Services.AddRequestTimeouts(o => o.AddPolicy("bounded", TimeSpan.FromSeconds(30)));
builder.Services.AddBackendCoreCompression(builder.Configuration);
var connection = builder.Configuration.GetConnectionString("BackendCore");
var configured = !string.IsNullOrWhiteSpace(connection) &&
    !string.IsNullOrWhiteSpace(builder.Configuration["Authentication:Authority"]) &&
    !string.IsNullOrWhiteSpace(builder.Configuration["Authentication:Audience"]);
if (configured)
    builder.Services.AddBackendCorePersistence(connection!, builder.Configuration["Application:TimeZone"] ?? "Asia/Jakarta");
// External IdP mode owns its own factors. Native credentials require explicit authority configuration.
var nativePasskeys = configured && string.Equals(builder.Configuration["Identity:Mode"], "Native", StringComparison.Ordinal);
if (nativePasskeys)
{
    var passkeySettings = builder.Configuration.GetSection("NativePasskeys").Get<NativePasskeySettings>()
        ?? throw new InvalidOperationException("Native passkey configuration is required.");
    builder.Services.AddBackendCoreNativePasskeys(passkeySettings);
}
builder.Services.AddSingleton(new RuntimeState(configured));
builder.Services.AddHealthChecks().AddCheck<ReadinessCheck>("dependencies", tags: ["ready"]);
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "BackendCore Enterprise API v1"));
}
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseRouting();
app.Use(async (context, next) =>
{
    // Use a server-generated ID: no untrusted header reflection into logs or responses.
    context.Response.Headers["X-Correlation-ID"] = context.TraceIdentifier;
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next(context);
});
app.UseRateLimiter();
app.UseRequestTimeouts();
app.UseAuthentication();
app.UseAuthorization();
app.UseBackendCoreCompression();
app.MapControllers();
if (nativePasskeys) app.MapNativePasskeys();
if (configured)
{
    var companies = app.MapGroup("/api/v1/companies");
    companies.WithRequestTimeout("bounded");
    companies.MapGet("/", async (int? offset, int? limit, string? search, CompanyService service, CancellationToken ct) =>
        Results.Ok(await service.ListAsync(new PageRequest(offset ?? 0, limit ?? 50, search), ct)));
    companies.MapGet("/{id:guid}", async (Guid id, CompanyService service, HttpContext context, CancellationToken ct) =>
    {
        var company = await service.GetAsync(id, ct);
        context.Response.Headers.ETag = $"\"{company.RowVersion}\"";
        return Results.Ok(company);
    });
    app.MapGet("/api/v1/companies/{companyId:guid}/employees", async (Guid companyId, int? offset, int? limit,
        string? search, EmployeeService service, CancellationToken ct) =>
        Results.Ok(await service.ListAsync(companyId, new PageRequest(offset ?? 0, limit ?? 50, search), ct)))
        .WithRequestTimeout("bounded");
}
app.Run();

public partial class Program;
