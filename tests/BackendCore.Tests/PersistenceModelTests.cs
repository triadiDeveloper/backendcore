using BackendCore.Application.Common;
using BackendCore.Domain.Organization;
using BackendCore.Domain.HumanResource;
using BackendCore.Infrastructure.Persistence;
using BackendCore.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace BackendCore.Tests;

public sealed class PersistenceModelTests
{
    private sealed record Actor(Guid TenantId, Guid UserId) : IActor;

    [Fact]
    public void Sql_model_enforces_composite_scope_rowversion_and_restrict_delete()
    {
        using var db = new BusinessDbContext(new DbContextOptionsBuilder<BusinessDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=true;Encrypt=true").Options,
            new Actor(Guid.NewGuid(), Guid.NewGuid()), new BusinessClock(TimeProvider.System, BusinessClock.Resolve("Asia/Jakarta")));
        var company = db.Model.FindEntityType(typeof(Company))!;
        var employee = db.Model.FindEntityType(typeof(Employee))!;
        Assert.Equal("Organization", company.GetSchema());
        Assert.Equal("HumanResource", employee.GetSchema());
        var employeeTable = Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Table("Employees", "HumanResource");
        Assert.Equal("EmployeeNumber", employee.FindProperty(nameof(Employee.Code))!.GetColumnName(employeeTable));
        Assert.Equal("FullName", employee.FindProperty(nameof(Employee.Name))!.GetColumnName(employeeTable));
        Assert.Null(employee.FindProperty("EmployeeNumber"));
        Assert.Null(employee.FindProperty("FullName"));
        Assert.True(company.FindProperty("RowVersion")!.IsConcurrencyToken);
        Assert.Equal("datetime2(3)", company.FindProperty("CreatedDate")!.GetColumnType());
        var fk = Assert.Single(employee.GetForeignKeys());
        Assert.Equal(new[] { "TenantId", "CompanyId" }, fk.Properties.Select(p => p.Name));
        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
        Assert.Contains(company.GetIndexes(), i => i.IsUnique && i.GetFilter() == "[IsDeleted] = 0");
        Assert.Contains(employee.GetIndexes(), i => i.IsUnique && i.Properties.Any(p => p.Name == "UserId"));
    }

    [Fact]
    public void Company_query_contains_tenant_and_soft_delete_predicates()
    {
        using var db = new BusinessDbContext(new DbContextOptionsBuilder<BusinessDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=true;Encrypt=true").Options,
            new Actor(Guid.NewGuid(), Guid.NewGuid()), new BusinessClock(TimeProvider.System, BusinessClock.Resolve("Asia/Jakarta")));
        var sql = db.Companies.ToQueryString();
        Assert.Contains("TenantId", sql);
        Assert.Contains("IsDeleted", sql);
        var employeeSql = db.Employees.ToQueryString();
        Assert.Contains("IsActive", employeeSql);
        Assert.Contains("EXISTS", employeeSql);
    }
}
