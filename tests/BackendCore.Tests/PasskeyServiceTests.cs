using BackendCore.Application.Common;
using BackendCore.Application.Security;
using BackendCore.Domain.Security;

namespace BackendCore.Tests;

public sealed class PasskeyServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 8, 0, 0, TimeSpan.Zero);
    private sealed record Actor(Guid TenantId, Guid UserId) : IActor;
    private sealed record Session(VerifiedSession Current) : ICurrentSession;
    private sealed class Clock : IDateTimeProvider
    {
        public DateTimeOffset Instant => Now;
        public DateTime LocalNow => Now.DateTime;
        public DateTimeOffset WithOffset(DateTime localTime) => new(localTime, TimeSpan.Zero);
    }
    private sealed class Access(bool deny = false) : IAccessControl
    {
        public Task RequireAsync(string permission, Guid? companyId, CancellationToken ct)
            => deny ? Task.FromException(new AccessDeniedException()) : Task.CompletedTask;
        public Task<IReadOnlyCollection<Guid>> CompanyIdsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyCollection<Guid>>([]);
    }
    private sealed class Operations : IPasskeyOperations
    {
        public int Begins { get; private set; }
        public Task<PasskeyOptions> BeginAsync(VerifiedSession session, PasskeyPurpose purpose, Guid? resource, CancellationToken ct)
        { Begins++; return Task.FromResult(new PasskeyOptions(Guid.NewGuid(), "{}", Now.AddMinutes(2))); }
        public Task CompleteEnrollmentAsync(VerifiedSession s, Guid id, string json, CancellationToken ct) => Task.CompletedTask;
        public Task<DeviceRegistration> CompleteDeviceRegistrationAsync(VerifiedSession s, Guid id, string json, CancellationToken ct) => throw new NotSupportedException("Not used by this controlled-port test.");
        public Task CompleteDeviceRevocationAsync(VerifiedSession s, Guid id, string json, CancellationToken ct) => Task.CompletedTask;
        public Task<IReadOnlyList<DeviceRead>> ListDevicesAsync(VerifiedSession s, CancellationToken ct) => Task.FromResult<IReadOnlyList<DeviceRead>>([]);
        public Task<bool> ValidateDeviceAsync(VerifiedSession s, string credential, CancellationToken ct) => Task.FromResult(false);
    }
    private static VerifiedSession Verified() => new(Guid.NewGuid(), Guid.NewGuid())
    {
        Id = Guid.NewGuid(),
        AuthenticatedAt = Now,
        Method = AuthenticationMethod.Passkey,
        UserVerified = true,
        PolicyVersion = 1,
        Issuer = "https://identity.synthetic.test",
        Subject = "synthetic-user"
    };
    private static PasskeyService Service(VerifiedSession session, Operations operations, bool denied = false, Guid? actorTenant = null)
        => new(operations, new Session(session), new Actor(actorTenant ?? session.TenantId, session.UserId), new Access(denied), new Clock());

    [Fact]
    public async Task Device_registration_requires_explicit_opt_in_before_challenge_creation()
    {
        var operations = new Operations();
        await Assert.ThrowsAsync<ArgumentException>(() => Service(Verified(), operations).BeginDeviceRegistrationAsync(false, default));
        Assert.Equal(0, operations.Begins);
    }

    [Fact]
    public async Task Recent_verified_factor_and_live_permission_are_required()
    {
        var operations = new Operations();
        var verified = Verified();
        await Assert.ThrowsAsync<AccessDeniedException>(() => Service(verified with { AuthenticatedAt = Now.AddMinutes(-6) }, operations).BeginEnrollmentAsync(default));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Service(verified with { Method = AuthenticationMethod.Password }, operations).BeginEnrollmentAsync(default));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Service(verified, operations, true).BeginEnrollmentAsync(default));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Service(verified, operations, actorTenant: Guid.NewGuid()).BeginEnrollmentAsync(default));
        Assert.Equal(0, operations.Begins);
    }

    [Fact]
    public async Task Verified_passkey_session_can_begin_enrollment()
    {
        var operations = new Operations();
        var options = await Service(Verified(), operations).BeginEnrollmentAsync(default);
        Assert.NotEqual(Guid.Empty, options.ChallengeId);
        Assert.Equal(1, operations.Begins);
    }

    [Fact]
    public async Task Invalid_credential_response_is_rejected_before_protocol_adapter()
    {
        var service = Service(Verified(), new Operations());
        await Assert.ThrowsAsync<ArgumentException>(() => service.CompleteEnrollmentAsync(Guid.Empty, "{}", default));
        await Assert.ThrowsAsync<ArgumentException>(() => service.CompleteEnrollmentAsync(Guid.NewGuid(), new string('x', 65_537), default));
    }
}
