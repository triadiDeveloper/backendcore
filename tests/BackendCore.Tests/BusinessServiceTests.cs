using System.Text.Json;
using BackendCore.Application.Common;
using BackendCore.Application.HumanResource;
using BackendCore.Application.Organization;
using BackendCore.Domain.HumanResource;
using BackendCore.Domain.Organization;

namespace BackendCore.Tests;

public sealed class BusinessServiceTests
{
    private sealed record Actor(Guid TenantId, Guid UserId) : IActor;
    private sealed class Clock : IDateTimeProvider
    {
        public DateTimeOffset Instant => new(2026, 12, 22, 1, 0, 0, TimeSpan.Zero);
        public DateTime LocalNow => new(2026, 12, 22, 8, 0, 0, DateTimeKind.Unspecified);
        public DateTimeOffset WithOffset(DateTime localTime) => new(localTime, TimeSpan.FromHours(7));
    }
    private sealed class Access : IAccessControl
    {
        public List<(string Permission, Guid? Company)> Checks { get; } = [];
        public int DenyAt { get; set; } = int.MaxValue;
        public Task RequireAsync(string permission, Guid? companyId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Checks.Add((permission, companyId));
            return Checks.Count >= DenyAt ? Task.FromException(new AccessDeniedException()) : Task.CompletedTask;
        }
        public Task<IReadOnlyCollection<Guid>> CompanyIdsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyCollection<Guid>>([]);
    }
    // Controlled transaction port: assertions cover application boundaries, not SQL atomicity.
    private sealed class Transactions : ITransactionManager
    {
        public int Begins { get; private set; }
        public Exception? CommitFailure { get; set; }
        public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> command, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Begins++;
            var result = await command(ct);
            if (CommitFailure is not null) throw CommitFailure;
            return result;
        }
    }
    private sealed class Companies : ICompanyRepository
    {
        public Company? Entity { get; set; }
        public bool HasEmployees { get; set; }
        public int Reads { get; private set; }
        public int Adds { get; private set; }
        public bool IncludedDeleted { get; private set; }
        public byte[]? ExpectedVersion { get; private set; }
        public Task<Company?> FindAsync(Guid id, bool includeDeleted, CancellationToken ct)
        { Reads++; IncludedDeleted = includeDeleted; return Task.FromResult(Entity?.Id == id ? Entity : null); }
        public void Add(Company entity) { Adds++; Entity = entity; }
        public void ExpectVersion(Company entity, byte[] version) => ExpectedVersion = version;
        public Task<bool> HasEmployeesAsync(Guid companyId, CancellationToken ct) => Task.FromResult(HasEmployees);
        public Task<Page<Company>> ListAsync(PageRequest query, CancellationToken ct)
        { Reads++; return Task.FromResult(new Page<Company>([], 0, query.Offset, query.Limit)); }
    }
    private sealed class Employees : IEmployeeRepository
    {
        public Employee? Entity { get; set; }
        public bool CompanyActive { get; set; } = true;
        public int Reads { get; private set; }
        public int Adds { get; private set; }
        public byte[]? ExpectedVersion { get; private set; }
        public Task<Employee?> FindAsync(Guid id, bool includeDeleted, CancellationToken ct)
        { Reads++; return Task.FromResult(Entity?.Id == id ? Entity : null); }
        public void Add(Employee entity) { Adds++; Entity = entity; }
        public void ExpectVersion(Employee entity, byte[] version) => ExpectedVersion = version;
        public Task<bool> IsCompanyActiveAsync(Guid companyId, CancellationToken ct) => Task.FromResult(CompanyActive);
        public Task<Page<Employee>> ListAsync(Guid companyId, PageRequest query, CancellationToken ct)
        { Reads++; return Task.FromResult(new Page<Employee>([], 0, query.Offset, query.Limit)); }
    }

    [Fact]
    public async Task Denied_company_create_never_begins_transaction_or_touches_repository()
    {
        var repository = new Companies();
        var transactions = new Transactions();
        var access = new Access { DenyAt = 1 };
        var service = new CompanyService(repository, transactions, new Actor(Guid.NewGuid(), Guid.NewGuid()), access, new Clock());
        await Assert.ThrowsAsync<AccessDeniedException>(() => service.CreateAsync(new("C", "Synthetic", null), default));
        Assert.Equal(0, transactions.Begins);
        Assert.Equal(0, repository.Adds);
    }

    [Fact]
    public async Task Permission_revoked_before_company_transaction_denies_mutation()
    {
        var repository = new Companies();
        var transactions = new Transactions();
        var access = new Access { DenyAt = 2 };
        var service = new CompanyService(repository, transactions, new Actor(Guid.NewGuid(), Guid.NewGuid()), access, new Clock());
        await Assert.ThrowsAsync<AccessDeniedException>(() => service.CreateAsync(new("C", "Synthetic", null), default));
        Assert.Equal(1, transactions.Begins);
        Assert.Equal(0, repository.Adds);
        Assert.All(access.Checks, check => Assert.Equal(("Company.Create", (Guid?)null), check));
    }

    [Theory]
    [InlineData("deactivate")]
    [InlineData("delete")]
    public async Task Company_with_employees_rejects_unsafe_lifecycle(string action)
    {
        var actor = new Actor(Guid.NewGuid(), Guid.NewGuid());
        var company = new Company(actor.TenantId, "C", "Synthetic");
        var repository = new Companies { Entity = company, HasEmployees = true };
        var service = new CompanyService(repository, new Transactions(), actor, new Access(), new Clock());
        await Assert.ThrowsAsync<ConflictException>(() => service.LifecycleAsync(company.Id, action, new byte[8], default));
        Assert.True(company.IsActive);
        Assert.False(company.IsDeleted);
    }

    [Fact]
    public async Task Company_restore_includes_deleted_and_preserves_inactive_state()
    {
        var actor = new Actor(Guid.NewGuid(), Guid.NewGuid());
        var company = new Company(actor.TenantId, "C", "Synthetic");
        company.SoftDelete();
        var version = new byte[8];
        var repository = new Companies { Entity = company };
        var service = new CompanyService(repository, new Transactions(), actor, new Access(), new Clock());
        var result = await service.LifecycleAsync(company.Id, "restore", version, default);
        Assert.True(repository.IncludedDeleted);
        Assert.Same(version, repository.ExpectedVersion);
        Assert.False(result.IsDeleted);
        Assert.False(result.IsActive);
    }

    [Fact]
    public async Task Employee_create_requires_active_company_and_never_auto_creates_identity()
    {
        var actor = new Actor(Guid.NewGuid(), Guid.NewGuid());
        var company = Guid.NewGuid();
        var repository = new Employees { CompanyActive = false };
        var access = new Access();
        var service = new EmployeeService(repository, new Transactions(), actor, access, new Clock());
        await Assert.ThrowsAsync<ResourceNotFoundException>(() => service.CreateAsync(company, new("E", "Synthetic"), default));
        Assert.Equal(0, repository.Adds);
        repository.CompanyActive = true;
        var result = await service.CreateAsync(company, new(" E ", " Synthetic "), default);
        Assert.Equal("E", result.Code);
        Assert.Equal("Synthetic", result.Name);
        Assert.Equal(company, result.CompanyId);
        Assert.Equal(actor.TenantId, repository.Entity!.TenantId);
        Assert.Null(repository.Entity.UserId);
        Assert.All(access.Checks, check => Assert.Equal(("Employee.Create", (Guid?)company), check));
    }

    [Fact]
    public async Task Cross_company_employee_update_is_denied_before_version_or_mutation()
    {
        var actor = new Actor(Guid.NewGuid(), Guid.NewGuid());
        var entity = new Employee(actor.TenantId, Guid.NewGuid(), "Original", "Synthetic");
        var repository = new Employees { Entity = entity };
        var service = new EmployeeService(repository, new Transactions(), actor, new Access(), new Clock());
        await Assert.ThrowsAsync<ResourceNotFoundException>(() => service.UpdateAsync(Guid.NewGuid(), entity.Id,
            new("Changed", "Changed"), new byte[8], default));
        Assert.Null(repository.ExpectedVersion);
        Assert.Equal("Original", entity.Code);
    }

    [Fact]
    public async Task Employee_update_rechecks_permission_inside_transaction()
    {
        var actor = new Actor(Guid.NewGuid(), Guid.NewGuid());
        var entity = new Employee(actor.TenantId, Guid.NewGuid(), "E", "Synthetic");
        var repository = new Employees { Entity = entity };
        var service = new EmployeeService(repository, new Transactions(), actor, new Access { DenyAt = 2 }, new Clock());
        await Assert.ThrowsAsync<AccessDeniedException>(() => service.UpdateAsync(entity.CompanyId, entity.Id,
            new("Changed", "Changed"), new byte[8], default));
        Assert.Equal(0, repository.Reads);
        Assert.Equal("E", entity.Code);
    }

    [Fact]
    public async Task Transaction_failure_propagates_without_application_retry()
    {
        var failure = new ConcurrencyException();
        var transactions = new Transactions { CommitFailure = failure };
        var service = new CompanyService(new Companies(), transactions, new Actor(Guid.NewGuid(), Guid.NewGuid()), new Access(), new Clock());
        var actual = await Assert.ThrowsAsync<ConcurrencyException>(() => service.CreateAsync(new("C", "Synthetic", null), default));
        Assert.Same(failure, actual);
        Assert.Equal(1, transactions.Begins);
    }

    [Fact]
    public async Task Invalid_query_and_cancelled_request_do_not_read_repository()
    {
        var actor = new Actor(Guid.NewGuid(), Guid.NewGuid());
        var repository = new Employees();
        var service = new EmployeeService(repository, new Transactions(), actor, new Access(), new Clock());
        await Assert.ThrowsAsync<ArgumentException>(() => service.ListAsync(Guid.NewGuid(), new(0, 101), default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ListAsync(Guid.NewGuid(), new(), new CancellationToken(true)));
        Assert.Equal(0, repository.Reads);
    }

    [Fact]
    public void Employee_contract_exposes_only_standard_code_and_name_fields()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(new EmployeeWrite("E", "Synthetic"), options));
        Assert.Equal(new[] { "code", "name" }, json.RootElement.EnumerateObject().Select(p => p.Name));
    }
}
