using BackendCore.Application.Common;
using BackendCore.Domain.Security;

namespace BackendCore.Application.Security;

public enum PasskeyPurpose { Enrollment, RegisterDevice, RevokeDevice }
public sealed record PasskeyOptions(Guid ChallengeId, string OptionsJson, DateTimeOffset ExpiresAt);
public sealed record DeviceRead(Guid Id, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, bool IsRevoked);
// Transport adapters must place Credential into a secure HttpOnly cookie, never serialize this internal result.
public sealed record DeviceRegistration(DeviceRead Device, string Credential);

public interface IPasskeyOperations
{
    Task<PasskeyOptions> BeginAsync(VerifiedSession session, PasskeyPurpose purpose, Guid? resourceId, CancellationToken ct);
    Task CompleteEnrollmentAsync(VerifiedSession session, Guid challengeId, string credentialJson, CancellationToken ct);
    Task<DeviceRegistration> CompleteDeviceRegistrationAsync(VerifiedSession session, Guid challengeId, string credentialJson, CancellationToken ct);
    Task CompleteDeviceRevocationAsync(VerifiedSession session, Guid challengeId, string credentialJson, CancellationToken ct);
    Task<IReadOnlyList<DeviceRead>> ListDevicesAsync(VerifiedSession session, CancellationToken ct);
    Task<bool> ValidateDeviceAsync(VerifiedSession session, string credential, CancellationToken ct);
}

public sealed class PasskeyService(IPasskeyOperations operations, ICurrentSession sessions,
    IActor actor, IAccessControl access, IDateTimeProvider clock)
{
    public async Task<PasskeyOptions> BeginEnrollmentAsync(CancellationToken ct)
    {
        var session = await AuthorizeAsync("Security.Passkeys.Manage", true, ct);
        return await operations.BeginAsync(session, PasskeyPurpose.Enrollment, null, ct);
    }

    public async Task CompleteEnrollmentAsync(Guid challengeId, string credentialJson, CancellationToken ct)
    {
        ValidateCredential(challengeId, credentialJson);
        await operations.CompleteEnrollmentAsync(await AuthorizeAsync("Security.Passkeys.Manage", true, ct), challengeId, credentialJson, ct);
    }

    public async Task<PasskeyOptions> BeginDeviceRegistrationAsync(bool explicitConsent, CancellationToken ct)
    {
        if (!explicitConsent) throw new ArgumentException("Explicit device registration consent is required.");
        return await operations.BeginAsync(await AuthorizeAsync("Security.Devices.Manage", true, ct), PasskeyPurpose.RegisterDevice, null, ct);
    }

    public async Task<DeviceRegistration> CompleteDeviceRegistrationAsync(Guid challengeId, string credentialJson, CancellationToken ct)
    {
        ValidateCredential(challengeId, credentialJson);
        return await operations.CompleteDeviceRegistrationAsync(await AuthorizeAsync("Security.Devices.Manage", true, ct), challengeId, credentialJson, ct);
    }

    public async Task<PasskeyOptions> BeginDeviceRevocationAsync(Guid id, CancellationToken ct)
    {
        if (id == Guid.Empty) throw new ArgumentException("Device identifier is required.");
        return await operations.BeginAsync(await AuthorizeAsync("Security.Devices.Manage", true, ct), PasskeyPurpose.RevokeDevice, id, ct);
    }

    public async Task CompleteDeviceRevocationAsync(Guid challengeId, string credentialJson, CancellationToken ct)
    {
        ValidateCredential(challengeId, credentialJson);
        await operations.CompleteDeviceRevocationAsync(await AuthorizeAsync("Security.Devices.Manage", true, ct), challengeId, credentialJson, ct);
    }

    public async Task<IReadOnlyList<DeviceRead>> ListDevicesAsync(CancellationToken ct)
        => await operations.ListDevicesAsync(await AuthorizeAsync("Security.Devices.Read", false, ct), ct);

    private async Task<VerifiedSession> AuthorizeAsync(string permission, bool fresh, CancellationToken ct)
    {
        var session = sessions.Current;
        if (session.Id == Guid.Empty || session.TenantId == Guid.Empty || session.UserId == Guid.Empty || session.PolicyVersion < 1 ||
            string.IsNullOrWhiteSpace(session.Issuer) || string.IsNullOrWhiteSpace(session.Subject) ||
            session.TenantId != actor.TenantId || session.UserId != actor.UserId)
            throw new AccessDeniedException();
        if (fresh && !AssurancePolicy.Satisfies(new(session.Method, session.AuthenticatedAt, session.UserVerified, true),
            AssuranceRequirement.StrongMfa, clock.Instant, TimeSpan.FromMinutes(5))) throw new AccessDeniedException();
        await access.RequireAsync(permission, null, ct);
        return session;
    }

    private static void ValidateCredential(Guid id, string? json)
    {
        if (id == Guid.Empty || string.IsNullOrWhiteSpace(json) || json.Length > 65_536)
            throw new ArgumentException("Invalid authenticator response.");
    }
}
