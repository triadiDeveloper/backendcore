using BackendCore.Application.Common;
using BackendCore.Domain.HumanResource;
using BackendCore.Domain.Organization;
using BackendCore.Infrastructure.Persistence;
using BackendCore.Infrastructure.Time;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BackendCore.Tests;

// Absence is explicitly reported as skipped. The local verification script requires configuration
// and rejects any skipped tests; a normal unit run does not imply SQL acceptance.
public sealed class LocalDbFactAttribute : FactAttribute
{
    public LocalDbFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BACKENDCORE_LOCALDB_TEST_CONNECTION")))
            Skip = "LocalDB integration requires scripts/Verify-LocalDb.ps1 and reviewed migrations.";
    }
}

[Trait("Category", "LocalDb")]
public sealed class LocalDbPersistenceTests
{
    private sealed record Actor(Guid TenantId, Guid UserId) : IActor;

    private static string Connection()
    {
        var value = Environment.GetEnvironmentVariable("BACKENDCORE_LOCALDB_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Explicit local test connection is required.");
        var parsed = new SqlConnectionStringBuilder(value);
        if (!string.Equals(parsed.DataSource, @"(localdb)\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(parsed.InitialCatalog, "BackendCore", StringComparison.Ordinal) ||
            !parsed.IntegratedSecurity || parsed.TrustServerCertificate ||
            parsed.Encrypt == SqlConnectionEncryptOption.Optional || parsed.MultipleActiveResultSets ||
            !string.IsNullOrEmpty(parsed.UserID) || !string.IsNullOrEmpty(parsed.Password))
            throw new InvalidOperationException("Tests require the approved LocalDB database with integrated authentication and trusted TLS.");
        return value;
    }

    private static BusinessDbContext Context(Actor actor) => new(
        new DbContextOptionsBuilder<BusinessDbContext>().UseSqlServer(Connection(), o => o.CommandTimeout(30)).Options,
        actor, new BusinessClock(TimeProvider.System, BusinessClock.Resolve("Asia/Jakarta")));

    private static BusinessDbContext SharedContext(BusinessDbContext owner, Actor actor) => new(
        new DbContextOptionsBuilder<BusinessDbContext>().UseSqlServer(owner.Database.GetDbConnection(),
            o => o.CommandTimeout(30)).Options,
        actor, new BusinessClock(TimeProvider.System, BusinessClock.Resolve("Asia/Jakarta")));

    [LocalDbFact]
    public async Task Company_employee_and_atomic_audit_are_rolled_back_together()
    {
        var actor = new Actor(Guid.NewGuid(), Guid.NewGuid());
        await using var db = Context(actor);
        var company = new Company(actor.TenantId, "Synthetic-LocalDb", "Synthetic company");
        var employee = new Employee(actor.TenantId, company.Id, "Synthetic-E", "Synthetic employee");
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            db.Companies.Add(company);
            db.Employees.Add(employee);
            await db.SaveChangesAsync();
            Assert.Equal(8, company.RowVersion.Length);
            Assert.Equal(8, employee.RowVersion.Length);
            Assert.Equal(actor.UserId, employee.CreatedBy);
            Assert.Equal(DateTimeKind.Unspecified, employee.CreatedDate.Kind);
            Assert.Equal(2, await db.Audits.CountAsync(a => a.ResourceId == company.Id || a.ResourceId == employee.Id));
            Assert.True(await db.Employees.AnyAsync(e => e.Id == employee.Id && e.Code == "Synthetic-E"));
            // Disposal rolls back all synthetic business/audit rows; no cleanup deletes are used.
        }
        db.ChangeTracker.Clear();
        Assert.False(await db.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == company.Id));
        Assert.False(await db.Employees.IgnoreQueryFilters().AnyAsync(e => e.Id == employee.Id));
        Assert.False(await db.Audits.IgnoreQueryFilters().AnyAsync(a => a.ResourceId == company.Id || a.ResourceId == employee.Id));
    }

    [LocalDbFact]
    public async Task Tenant_filter_and_inactive_company_hide_employees()
    {
        var actor = new Actor(Guid.NewGuid(), Guid.NewGuid());
        await using var db = Context(actor);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var company = new Company(actor.TenantId, "Synthetic-LocalDb", "Synthetic company");
        var employee = new Employee(actor.TenantId, company.Id, "Synthetic-E", "Synthetic employee");
        db.AddRange(company, employee);
        await db.SaveChangesAsync();
        await using (var other = SharedContext(db, new Actor(Guid.NewGuid(), Guid.NewGuid())))
        {
            await other.Database.UseTransactionAsync(transaction.GetDbTransaction());
            Assert.False(await other.Companies.AnyAsync(c => c.Id == company.Id));
            Assert.False(await other.Employees.AnyAsync(e => e.Id == employee.Id));
            Assert.True(await other.Employees.IgnoreQueryFilters().AnyAsync(e => e.Id == employee.Id));
            await other.Database.UseTransactionAsync(null);
        }
        company.SetActive(false);
        await db.SaveChangesAsync();
        Assert.False(await db.Employees.AnyAsync(e => e.Id == employee.Id));
    }

    [LocalDbFact]
    public async Task Stale_rowversion_rejects_update_without_a_second_update_audit()
    {
        var actor = new Actor(Guid.NewGuid(), Guid.NewGuid());
        await using var db = Context(actor);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var company = new Company(actor.TenantId, "Synthetic-LocalDb", "Original");
        db.Companies.Add(company);
        await db.SaveChangesAsync();
        await using var stale = SharedContext(db, actor);
        await stale.Database.UseTransactionAsync(transaction.GetDbTransaction());
        var older = await stale.Companies.SingleAsync(c => c.Id == company.Id);
        var oldVersion = older.RowVersion.ToArray();
        company.Update(company.Code, "Current", null);
        await db.SaveChangesAsync();
        Assert.False(oldVersion.SequenceEqual(company.RowVersion));
        older.Update(older.Code, "Stale", null);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => stale.SaveChangesAsync());
        Assert.Equal("Current", await db.Companies.Where(c => c.Id == company.Id).Select(c => c.Name).SingleAsync());
        Assert.Equal(2, await db.Audits.CountAsync(a => a.ResourceId == company.Id));
        await stale.Database.UseTransactionAsync(null);
    }
}
