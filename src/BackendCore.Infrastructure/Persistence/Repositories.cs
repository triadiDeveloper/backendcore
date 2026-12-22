using BackendCore.Application.Common;
using BackendCore.Application.Organization;
using BackendCore.Application.HumanResource;
using BackendCore.Domain.Common;
using BackendCore.Domain.Organization;
using BackendCore.Domain.HumanResource;
using Microsoft.EntityFrameworkCore;

namespace BackendCore.Infrastructure.Persistence;

public abstract class ScopedRepository<T>(BusinessDbContext db, IActor actor) : IRepository<T> where T : AuditableEntity
{
    protected BusinessDbContext Db => db;
    protected Guid TenantId => actor.TenantId;
    public virtual Task<T?> FindAsync(Guid id, bool includeDeleted, CancellationToken ct)
    {
        var query = includeDeleted ? db.Set<T>().IgnoreQueryFilters() : db.Set<T>();
        return query.SingleOrDefaultAsync(x => x.Id == id && x.TenantId == actor.TenantId, ct);
    }

    public void Add(T entity)
    {
        if (actor.TenantId == Guid.Empty || entity.TenantId != actor.TenantId) throw new AccessDeniedException();
        db.Set<T>().Add(entity);
    }

    public void ExpectVersion(T entity, byte[] version)
    {
        if (version.Length != 8) throw new ArgumentException("SQL RowVersion must contain eight bytes.");
        db.Entry(entity).Property(x => x.RowVersion).OriginalValue = version.ToArray();
        // Force a checked update even when a repeated set-state command changes no value.
        db.Entry(entity).Property(x => x.IsActive).IsModified = true;
    }
}

public sealed class CompanyRepository(BusinessDbContext db, IActor actor, IAccessControl access)
    : ScopedRepository<Company>(db, actor), ICompanyRepository
{
    public async Task<Page<Company>> ListAsync(PageRequest query, CancellationToken ct)
    {
        query.Validate();
        var grants = (await access.CompanyIdsAsync(ct)).ToArray();
        var companies = Db.Companies.AsNoTracking().Where(c => grants.Contains(c.Id));
        if (!string.IsNullOrWhiteSpace(query.Search))
            companies = companies.Where(c => c.Name.Contains(query.Search) || c.Code.Contains(query.Search));
        var total = await companies.CountAsync(ct);
        var items = await companies.OrderBy(c => c.Code).ThenBy(c => c.Id).Skip(query.Offset).Take(query.Limit).ToArrayAsync(ct);
        return new(items, total, query.Offset, query.Limit);
    }

    public Task<bool> HasEmployeesAsync(Guid companyId, CancellationToken ct) => Db.Employees.IgnoreQueryFilters()
        .AnyAsync(e => e.TenantId == TenantId && e.CompanyId == companyId && !e.IsDeleted, ct);
}

public sealed class EmployeeRepository(BusinessDbContext db, IActor actor)
    : ScopedRepository<Employee>(db, actor), IEmployeeRepository
{
    public override Task<Employee?> FindAsync(Guid id, bool includeDeleted, CancellationToken ct)
    {
        var query = includeDeleted ? Db.Employees.IgnoreQueryFilters() : Db.Employees;
        return query.SingleOrDefaultAsync(e => e.Id == id && e.TenantId == TenantId &&
            Db.Companies.Any(c => c.Id == e.CompanyId && c.IsActive), ct);
    }

    public Task<bool> IsCompanyActiveAsync(Guid id, CancellationToken ct)
        => Db.Companies.AnyAsync(c => c.Id == id && c.IsActive, ct);

    public async Task<Page<Employee>> ListAsync(Guid companyId, PageRequest query, CancellationToken ct)
    {
        query.Validate();
        var employees = Db.Employees.AsNoTracking().Where(e => e.CompanyId == companyId);
        if (!string.IsNullOrWhiteSpace(query.Search))
            employees = employees.Where(e => e.Name.Contains(query.Search) || e.Code.Contains(query.Search));
        var total = await employees.CountAsync(ct);
        var items = await employees.OrderBy(e => e.Code).ThenBy(e => e.Id)
            .Skip(query.Offset).Take(query.Limit).ToArrayAsync(ct);
        return new(items, total, query.Offset, query.Limit);
    }
}
