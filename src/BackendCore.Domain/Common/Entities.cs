namespace BackendCore.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public Guid TenantId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsDeleted { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    protected BaseEntity() { }
    protected BaseEntity(Guid tenantId)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant is required.", nameof(tenantId));
        TenantId = tenantId;
    }

    public void SetActive(bool active)
    {
        if (IsDeleted) throw new InvalidOperationException("Deleted resources cannot be activated.");
        IsActive = active;
    }

    public void SoftDelete() { IsDeleted = true; IsActive = false; }
    public void Restore() { IsDeleted = false; IsActive = false; }
}

public abstract class AuditableEntity : BaseEntity
{
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedDate { get; private set; }
    public Guid? UpdatedBy { get; private set; }
    public DateTime? UpdatedDate { get; private set; }
    protected AuditableEntity() { }
    protected AuditableEntity(Guid tenantId) : base(tenantId) { }

    public void Stamp(Guid actor, DateTime localTime, bool created)
    {
        if (actor == Guid.Empty || localTime.Kind != DateTimeKind.Unspecified)
            throw new ArgumentException("Verified actor and explicit business local time required.");
        if (created) { CreatedBy = actor; CreatedDate = localTime; }
        else { UpdatedBy = actor; UpdatedDate = localTime; }
    }
}

public static class DomainText
{
    public static string Required(string? value, int maximum, string field)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > maximum)
            throw new ArgumentException($"{field} must contain 1 to {maximum} characters.", field);
        return text;
    }
}
