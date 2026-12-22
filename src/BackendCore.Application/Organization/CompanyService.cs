using BackendCore.Application.Common;
using BackendCore.Domain.Organization;

namespace BackendCore.Application.Organization;

public sealed record CompanyWrite(string Code, string Name, string? Description);
public sealed record CompanyRead(Guid Id, string Code, string Name, string? Description,
    bool IsActive, bool IsDeleted, string RowVersion, DateTimeOffset CreatedDate, DateTimeOffset? UpdatedDate);

public interface ICompanyRepository : IRepository<Company>
{
    Task<Page<Company>> ListAsync(PageRequest query, CancellationToken cancellationToken);
    Task<bool> HasEmployeesAsync(Guid companyId, CancellationToken cancellationToken);
}

public sealed class CompanyService(ICompanyRepository repository, ITransactionManager transactions,
    IActor actor, IAccessControl access, IDateTimeProvider clock)
{
    public async Task<CompanyRead> GetAsync(Guid id, CancellationToken ct)
    {
        await access.RequireAsync("Company.Read", id, ct);
        return Map(await repository.FindAsync(id, false, ct) ?? throw new ResourceNotFoundException());
    }

    public async Task<Page<CompanyRead>> ListAsync(PageRequest query, CancellationToken ct)
    {
        query.Validate();
        await access.RequireAsync("Company.Read", null, ct);
        var result = await repository.ListAsync(query, ct);
        return new(result.Items.Select(Map).ToArray(), result.Total, result.Offset, result.Limit);
    }

    public async Task<CompanyRead> CreateAsync(CompanyWrite request, CancellationToken ct)
    {
        await access.RequireAsync("Company.Create", null, ct);
        var result = await transactions.ExecuteAsync(async token =>
        {
            await access.RequireAsync("Company.Create", null, token);
            var entity = new Company(actor.TenantId, request.Code, request.Name, request.Description);
            repository.Add(entity);
            return entity;
        }, ct);
        return Map(result);
    }

    public async Task<CompanyRead> UpdateAsync(Guid id, CompanyWrite request, byte[] version, CancellationToken ct)
    {
        await access.RequireAsync("Company.Update", id, ct);
        var result = await transactions.ExecuteAsync(async token =>
        {
            await access.RequireAsync("Company.Update", id, token);
            var company = await repository.FindAsync(id, false, token) ?? throw new ResourceNotFoundException();
            repository.ExpectVersion(company, version);
            company.Update(request.Code, request.Name, request.Description);
            return company;
        }, ct);
        return Map(result);
    }

    public async Task<CompanyRead> LifecycleAsync(Guid id, string action, byte[] version, CancellationToken ct)
    {
        if (action is not ("activate" or "deactivate" or "delete" or "restore")) throw new ArgumentException("Invalid lifecycle action.");
        await access.RequireAsync($"Company.{action}", id, ct);
        var result = await transactions.ExecuteAsync(async token =>
        {
            await access.RequireAsync($"Company.{action}", id, token);
            var company = await repository.FindAsync(id, action == "restore", token) ?? throw new ResourceNotFoundException();
            repository.ExpectVersion(company, version);
            if (action is "deactivate" or "delete" && await repository.HasEmployeesAsync(id, token))
                throw new ConflictException("Company has employees; lifecycle change requires an approved consumer policy.");
            switch (action)
            {
                case "activate": company.SetActive(true); break;
                case "deactivate": company.SetActive(false); break;
                case "delete": company.SoftDelete(); break;
                case "restore": company.Restore(); break;
            }
            return company;
        }, ct);
        return Map(result);
    }

    private CompanyRead Map(Company c) => new(c.Id, c.Code, c.Name, c.Description, c.IsActive, c.IsDeleted,
        Convert.ToBase64String(c.RowVersion), clock.WithOffset(c.CreatedDate),
        c.UpdatedDate is { } updated ? clock.WithOffset(updated) : null);
}
