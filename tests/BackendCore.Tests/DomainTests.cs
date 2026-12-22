using BackendCore.Domain.Organization;
using BackendCore.Domain.HumanResource;
using BackendCore.Application.Common;

namespace BackendCore.Tests;

public sealed class DomainTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Company_requires_nonblank_code(string? code) => Assert.Throws<ArgumentException>(() => new Company(Guid.NewGuid(), code!, "Synthetic"));

    [Fact]
    public void Failed_update_preserves_previous_values()
    {
        var company = new Company(Guid.NewGuid(), "A", "Original");
        Assert.Throws<ArgumentException>(() => company.Update("B", "", null));
        Assert.Equal("A", company.Code);
        Assert.Equal("Original", company.Name);
    }

    [Fact]
    public void Restore_never_implicitly_activates()
    {
        var company = new Company(Guid.NewGuid(), "A", "Synthetic");
        company.SoftDelete();
        Assert.False(company.IsActive);
        Assert.Throws<InvalidOperationException>(() => company.SetActive(true));
        company.Restore();
        Assert.False(company.IsDeleted);
        Assert.False(company.IsActive);
    }

    [Fact]
    public void Employee_does_not_require_identity()
    {
        var employee = new Employee(Guid.NewGuid(), Guid.NewGuid(), "E-1", "Synthetic");
        Assert.Equal("E-1", employee.Code);
        Assert.Equal("Synthetic", employee.Name);
        Assert.Throws<ArgumentException>(() => employee.Update("E-2", " "));
        Assert.Equal("E-1", employee.Code);
        Assert.Equal("Synthetic", employee.Name);
        Assert.Null(employee.UserId);
        Assert.Throws<ArgumentException>(() => employee.LinkUser(Guid.Empty));
    }

    [Fact]
    public void Audit_rejects_implicit_os_time_and_missing_actor()
    {
        var company = new Company(Guid.NewGuid(), "A", "Synthetic");
        Assert.Throws<ArgumentException>(() => company.Stamp(Guid.NewGuid(), DateTime.UtcNow, true));
        Assert.Throws<ArgumentException>(() => company.Stamp(Guid.Empty, new DateTime(2026, 12, 21), true));
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(0, 0)]
    [InlineData(0, 101)]
    [InlineData(100001, 1)]
    public void Query_rejects_unbounded_inputs(int offset, int limit) => Assert.Throws<ArgumentException>(() => new PageRequest(offset, limit).Validate());
}
