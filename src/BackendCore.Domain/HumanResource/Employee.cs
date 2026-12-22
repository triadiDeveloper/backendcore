using BackendCore.Domain.Common;

namespace BackendCore.Domain.HumanResource;

public sealed class Employee : AuditableEntity
{
    public Guid CompanyId { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public Guid? UserId { get; private set; }
    private Employee() { }
    public Employee(Guid tenantId, Guid companyId, string code, string name) : base(tenantId)
    {
        if (companyId == Guid.Empty) throw new ArgumentException("Company is required.");
        CompanyId = companyId;
        Update(code, name);
    }

    public void Update(string code, string name)
    {
        var validCode = DomainText.Required(code, 100, nameof(Code));
        var validName = DomainText.Required(name, 250, nameof(Name));
        Code = validCode;
        Name = validName;
    }

    public void LinkUser(Guid? userId)
    {
        if (userId == Guid.Empty) throw new ArgumentException("Invalid user identifier.");
        UserId = userId;
    }
}
