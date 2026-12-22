using BackendCore.Domain.Common;

namespace BackendCore.Domain.Organization;

public sealed class Company : AuditableEntity
{
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    private Company() { }
    public Company(Guid tenantId, string code, string name, string? description = null) : base(tenantId)
        => Update(code, name, description);

    public void Update(string code, string name, string? description)
    {
        var validCode = DomainText.Required(code, 100, nameof(Code));
        var validName = DomainText.Required(name, 250, nameof(Name));
        if (description?.Length > 500) throw new ArgumentException("Description exceeds 500 characters.");
        Code = validCode;
        Name = validName;
        Description = description?.Trim();
    }
}
