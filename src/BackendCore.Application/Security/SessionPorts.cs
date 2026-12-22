using BackendCore.Domain.Security;

namespace BackendCore.Application.Security;

public sealed record VerifiedSession(Guid TenantId, Guid UserId)
{
    public Guid Id { get; init; }
    public DateTimeOffset AuthenticatedAt { get; init; }
    public AuthenticationMethod Method { get; init; }
    public bool UserVerified { get; init; }
    public int PolicyVersion { get; init; }
    public Guid? DeviceId { get; init; }
    public string Issuer { get; init; } = "";
    public string Subject { get; init; } = "";
}

public interface ICurrentSession
{
    VerifiedSession Current { get; }
}
public interface ISessionValidator
{
    Task<VerifiedSession?> ValidateAsync(string issuer, string subject, string sessionId, CancellationToken cancellationToken);
}
