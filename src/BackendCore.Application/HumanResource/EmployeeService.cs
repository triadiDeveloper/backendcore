using BackendCore.Application.Common;
using BackendCore.Domain.HumanResource;

namespace BackendCore.Application.HumanResource;

public sealed record EmployeeWrite(string Code, string Name);
public sealed record EmployeeRead(Guid Id, Guid CompanyId, string Code, string Name,
    bool IsActive, bool IsDeleted, string RowVersion, DateTimeOffset CreatedDate, DateTimeOffset? UpdatedDate);

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<Page<Employee>> ListAsync(Guid companyId, PageRequest query, CancellationToken cancellationToken);
    Task<bool> IsCompanyActiveAsync(Guid companyId, CancellationToken cancellationToken);
}

public sealed class EmployeeService(IEmployeeRepository repository, ITransactionManager transactions,
    IActor actor, IAccessControl access, IDateTimeProvider clock)
{
    public async Task<Page<EmployeeRead>> ListAsync(Guid companyId, PageRequest query, CancellationToken ct)
    {
        query.Validate();
        await access.RequireAsync("Employee.Read", companyId, ct);
        var result = await repository.ListAsync(companyId, query, ct);
        return new(result.Items.Select(Map).ToArray(), result.Total, result.Offset, result.Limit);
    }

    public async Task<EmployeeRead> CreateAsync(Guid companyId, EmployeeWrite request, CancellationToken ct)
    {
        await access.RequireAsync("Employee.Create", companyId, ct);
        var result = await transactions.ExecuteAsync(async token =>
        {
            await access.RequireAsync("Employee.Create", companyId, token);
            if (!await repository.IsCompanyActiveAsync(companyId, token)) throw new ResourceNotFoundException();
            var employee = new Employee(actor.TenantId, companyId, request.Code, request.Name);
            repository.Add(employee);
            return employee;
        }, ct);
        return Map(result);
    }

    public async Task<EmployeeRead> UpdateAsync(Guid companyId, Guid id, EmployeeWrite request, byte[] version, CancellationToken ct)
    {
        await access.RequireAsync("Employee.Update", companyId, ct);
        var result = await transactions.ExecuteAsync(async token =>
        {
            await access.RequireAsync("Employee.Update", companyId, token);
            var employee = await repository.FindAsync(id, false, token) ?? throw new ResourceNotFoundException();
            if (employee.CompanyId != companyId) throw new ResourceNotFoundException();
            repository.ExpectVersion(employee, version);
            employee.Update(request.Code, request.Name);
            return employee;
        }, ct);
        return Map(result);
    }

    public async Task<EmployeeRead> LifecycleAsync(Guid companyId, Guid id, string action, byte[] version, CancellationToken ct)
    {
        if (action is not ("activate" or "deactivate" or "delete" or "restore")) throw new ArgumentException("Invalid lifecycle action.");
        await access.RequireAsync($"Employee.{action}", companyId, ct);
        var result = await transactions.ExecuteAsync(async token =>
        {
            await access.RequireAsync($"Employee.{action}", companyId, token);
            var employee = await repository.FindAsync(id, action == "restore", token) ?? throw new ResourceNotFoundException();
            if (employee.CompanyId != companyId) throw new ResourceNotFoundException();
            repository.ExpectVersion(employee, version);
            switch (action)
            {
                case "activate": employee.SetActive(true); break;
                case "deactivate": employee.SetActive(false); break;
                case "delete": employee.SoftDelete(); break;
                case "restore": employee.Restore(); break;
            }
            return employee;
        }, ct);
        return Map(result);
    }

    private EmployeeRead Map(Employee e) => new(e.Id, e.CompanyId, e.Code, e.Name, e.IsActive, e.IsDeleted,
        Convert.ToBase64String(e.RowVersion), clock.WithOffset(e.CreatedDate),
        e.UpdatedDate is { } updated ? clock.WithOffset(updated) : null);
}
