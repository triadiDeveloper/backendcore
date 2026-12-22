using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using BackendCore.Application.Common;
using BackendCore.Application.Security;
using BackendCore.Domain.Security;
using BackendCore.Infrastructure.Identity;
using BackendCore.Infrastructure.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BackendCore.Infrastructure.Security;

public sealed class NativePasskeyOperations(IdentityDbContext identity, SecurityDbContext security,
    AuthorizationDbContext authorization, IAccessControl access,
    UserManager<ApplicationUser> users, IPasskeyHandler<ApplicationUser> protocol, IDataProtectionProvider protection,
    IHttpContextAccessor http, IDateTimeProvider clock, DeviceFingerprint fingerprint, NativePasskeySettings settings)
    : IPasskeyOperations
{
    public async Task<PasskeyOptions> BeginAsync(VerifiedSession session, PasskeyPurpose purpose, Guid? resourceId, CancellationToken ct)
    {
        if (!Enum.IsDefined(purpose)) throw new ArgumentException("Invalid passkey purpose.");
        var context = Context();
        var user = await LoadUserAsync(session, ct);
        if (purpose != PasskeyPurpose.Enrollment && !settings.EnableDeviceBinding) throw new AccessDeniedException();
        if (purpose == PasskeyPurpose.RevokeDevice && !await security.Devices.AnyAsync(d => d.Id == resourceId &&
            d.TenantId == session.TenantId && d.UserId == session.UserId && d.RevokedAt == null, ct)) throw new ResourceNotFoundException();

        string optionsJson;
        string state;
        if (purpose == PasskeyPurpose.Enrollment)
        {
            if ((await users.GetPasskeysAsync(user)).Count >= 10) throw new ConflictException("Passkey enrollment limit reached.");
            var generated = await protocol.MakeCreationOptionsAsync(new PasskeyUserEntity
            {
                Id = user.Id.ToString("D"),
                Name = user.Id.ToString("D"),
                DisplayName = "BackendCore account"
            }, context);
            optionsJson = generated.CreationOptionsJson;
            state = generated.AttestationState ?? throw new InvalidOperationException("Passkey state unavailable.");
        }
        else
        {
            if ((await users.GetPasskeysAsync(user)).Count == 0) throw new AccessDeniedException();
            var generated = await protocol.MakeRequestOptionsAsync(user, context);
            optionsJson = generated.RequestOptionsJson;
            state = generated.AssertionState ?? throw new InvalidOperationException("Passkey state unavailable.");
        }

        var challenge = new PasskeyChallenge
        {
            TenantId = session.TenantId,
            UserId = session.UserId,
            SessionId = session.Id,
            PolicyVersion = session.PolicyVersion,
            Purpose = purpose,
            ResourceId = resourceId,
            CreatedAt = clock.Instant,
            ExpiresAt = clock.Instant.AddMinutes(2)
        };
        var token = purpose == PasskeyPurpose.RegisterDevice ? fingerprint.CreateCredential() : null;
        challenge.ProtectedState = Protector(challenge).Protect(JsonSerializer.Serialize(new CeremonyState(state, token)));
        await using var transaction = await security.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var since = clock.Instant.AddMinutes(-5);
        if (await security.PasskeyChallenges.CountAsync(c => c.TenantId == session.TenantId && c.UserId == session.UserId && c.CreatedAt >= since, ct) >= 10)
            throw new ConflictException("Authenticator request limit reached.");
        security.PasskeyChallenges.Add(challenge);
        await security.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(challenge.Id, optionsJson, challenge.ExpiresAt);
    }

    public async Task CompleteEnrollmentAsync(VerifiedSession session, Guid challengeId, string credentialJson, CancellationToken ct)
    {
        var consumed = await ConsumeAsync(session, challengeId, PasskeyPurpose.Enrollment, ct);
        var result = await protocol.PerformAttestationAsync(new PasskeyAttestationContext
        { HttpContext = Context(), CredentialJson = credentialJson, AttestationState = consumed.State.FrameworkState });
        if (!result.Succeeded || !result.Passkey.IsUserVerified ||
            !string.Equals(result.UserEntity.Id, session.UserId.ToString("D"), StringComparison.Ordinal)) throw new AccessDeniedException();
        ct.ThrowIfCancellationRequested();
        await InTransactionAsync("Security.Passkeys.Manage", async () =>
        {
            var user = await LoadUserAsync(session, ct);
            if ((await users.GetPasskeysAsync(user)).Count >= 10) throw new ConflictException("Passkey enrollment limit reached.");
            RequireSuccess(await users.AddOrUpdatePasskeyAsync(user, result.Passkey));
            await security.Sessions.Where(s => s.TenantId == session.TenantId && s.UserId == session.UserId && s.Id != session.Id && s.RevokedAt == null)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.RevokedAt, clock.Instant), ct);
            Event(session, "Passkey.Enrolled");
            return true;
        }, ct);
    }

    public async Task<DeviceRegistration> CompleteDeviceRegistrationAsync(VerifiedSession session, Guid challengeId, string credentialJson, CancellationToken ct)
    {
        if (!settings.EnableDeviceBinding) throw new AccessDeniedException();
        var consumed = await ConsumeAsync(session, challengeId, PasskeyPurpose.RegisterDevice, ct);
        var assertion = await AssertAsync(session, consumed.State.FrameworkState, credentialJson);
        ct.ThrowIfCancellationRequested();
        return await InTransactionAsync("Security.Devices.Manage", async () =>
        {
            var user = await LoadUserAsync(session, ct);
            RequireSuccess(await users.AddOrUpdatePasskeyAsync(user, assertion));
            var now = clock.Instant;
            if (await security.Devices.CountAsync(d => d.TenantId == session.TenantId && d.UserId == session.UserId && d.RevokedAt == null && d.ExpiresAt > now, ct) >= 20)
                throw new ConflictException("Device registration limit reached.");
            var token = consumed.State.DeviceCredential ?? throw new AccessDeniedException();
            var device = new BoundDevice
            {
                TenantId = session.TenantId,
                UserId = session.UserId,
                SessionId = session.Id,
                PolicyVersion = session.PolicyVersion,
                KeyId = fingerprint.KeyId,
                CredentialDigest = fingerprint.Compute(Scope(session), token),
                CreatedAt = now,
                ExpiresAt = now.AddDays(30)
            };
            // Replace a binding only after fresh, operation-bound passkey verification.
            await security.Devices.Where(d => d.TenantId == session.TenantId && d.UserId == session.UserId && d.SessionId == session.Id && d.RevokedAt == null)
                .ExecuteUpdateAsync(update => update.SetProperty(d => d.RevokedAt, now), ct);
            security.Devices.Add(device);
            await security.SaveChangesAsync(ct);
            var updated = await security.Sessions.Where(s => s.Id == session.Id && s.TenantId == session.TenantId && s.UserId == session.UserId && s.RevokedAt == null)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.DeviceId, device.Id)
                    .SetProperty(s => s.AuthenticatedAt, now).SetProperty(s => s.AuthenticationMethod, AuthenticationMethod.Passkey)
                    .SetProperty(s => s.UserVerified, true), ct);
            if (updated != 1) throw new AccessDeniedException();
            Event(session, "Device.Registered");
            return new DeviceRegistration(new(device.Id, device.CreatedAt, device.ExpiresAt, false), token);
        }, ct);
    }

    public async Task CompleteDeviceRevocationAsync(VerifiedSession session, Guid challengeId, string credentialJson, CancellationToken ct)
    {
        var consumed = await ConsumeAsync(session, challengeId, PasskeyPurpose.RevokeDevice, ct);
        var assertion = await AssertAsync(session, consumed.State.FrameworkState, credentialJson);
        ct.ThrowIfCancellationRequested();
        await InTransactionAsync("Security.Devices.Manage", async () =>
        {
            var user = await LoadUserAsync(session, ct);
            RequireSuccess(await users.AddOrUpdatePasskeyAsync(user, assertion));
            var now = clock.Instant;
            var changed = await security.Devices.Where(d => d.Id == consumed.Challenge.ResourceId && d.TenantId == session.TenantId &&
                d.UserId == session.UserId && d.RevokedAt == null)
                .ExecuteUpdateAsync(update => update.SetProperty(d => d.RevokedAt, now), ct);
            if (changed != 1) throw new ResourceNotFoundException();
            await security.Sessions.Where(s => s.TenantId == session.TenantId && s.UserId == session.UserId && s.DeviceId == consumed.Challenge.ResourceId && s.RevokedAt == null)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.RevokedAt, now), ct);
            Event(session, "Device.Revoked");
            return true;
        }, ct);
    }

    public async Task<IReadOnlyList<DeviceRead>> ListDevicesAsync(VerifiedSession session, CancellationToken ct)
    {
        await LoadUserAsync(session, ct);
        return await security.Devices.AsNoTracking().Where(d => d.TenantId == session.TenantId && d.UserId == session.UserId)
            .OrderByDescending(d => d.CreatedAt).Take(100)
            .Select(d => new DeviceRead(d.Id, d.CreatedAt, d.ExpiresAt, d.RevokedAt != null)).ToArrayAsync(ct);
    }

    public async Task<bool> ValidateDeviceAsync(VerifiedSession session, string credential, CancellationToken ct)
    {
        if (!settings.EnableDeviceBinding || session.DeviceId is null || credential.Length != 43 ||
            credential.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))) return false;
        var now = clock.Instant;
        var device = await security.Devices.AsNoTracking().SingleOrDefaultAsync(d => d.Id == session.DeviceId && d.TenantId == session.TenantId &&
            d.UserId == session.UserId && d.SessionId == session.Id && d.PolicyVersion == session.PolicyVersion &&
            d.RevokedAt == null && d.ExpiresAt > now && d.KeyId == fingerprint.KeyId, ct);
        return device is not null && CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(device.CredentialDigest), Convert.FromHexString(fingerprint.Compute(Scope(session), credential)));
    }

    private async Task<(PasskeyChallenge Challenge, CeremonyState State)> ConsumeAsync(VerifiedSession session, Guid id, PasskeyPurpose purpose, CancellationToken ct)
    {
        await LoadUserAsync(session, ct);
        var now = clock.Instant;
        var query = security.PasskeyChallenges.Where(c => c.Id == id && c.TenantId == session.TenantId && c.UserId == session.UserId &&
            c.SessionId == session.Id && c.PolicyVersion == session.PolicyVersion && c.Purpose == purpose && c.ExpiresAt > now && c.ConsumedAt == null);
        var challenge = await query.AsNoTracking().SingleOrDefaultAsync(ct);
        // The conditional write, not the preceding read, decides the winner across replicas.
        if (challenge is null || await query.ExecuteUpdateAsync(update => update.SetProperty(c => c.ConsumedAt, now), ct) != 1)
            throw new AccessDeniedException();
        try
        {
            var state = JsonSerializer.Deserialize<CeremonyState>(Protector(challenge).Unprotect(challenge.ProtectedState))
                ?? throw new AccessDeniedException();
            return (challenge, state);
        }
        catch (CryptographicException) { throw new AccessDeniedException(); }
        catch (JsonException) { throw new AccessDeniedException(); }
    }

    private async Task<UserPasskeyInfo> AssertAsync(VerifiedSession session, string state, string json)
    {
        var result = await protocol.PerformAssertionAsync(new PasskeyAssertionContext
        { HttpContext = Context(), CredentialJson = json, AssertionState = state });
        if (!result.Succeeded || !result.Passkey.IsUserVerified || result.User.Id != session.UserId || result.User.TenantId != session.TenantId)
            throw new AccessDeniedException();
        return result.Passkey;
    }

    private async Task<ApplicationUser> LoadUserAsync(VerifiedSession session, CancellationToken ct)
    {
        var now = clock.Instant;
        var user = await identity.Users.SingleOrDefaultAsync(u => u.Id == session.UserId && u.TenantId == session.TenantId && u.IsActive &&
            u.NativeCredentialsEnabled && (u.LockoutEnd == null || u.LockoutEnd <= now), ct) ?? throw new AccessDeniedException();
        var valid = await security.Sessions.AnyAsync(s => s.Id == session.Id && s.TenantId == session.TenantId && s.UserId == session.UserId &&
            s.RevokedAt == null && !s.IsRestricted && s.ExpiresAt > now && s.SecurityStamp == user.SecurityStamp &&
            s.AssurancePolicyVersion == user.AssurancePolicyVersion && s.AssurancePolicyVersion == session.PolicyVersion &&
            s.AuthenticatedAt == session.AuthenticatedAt && s.AuthenticationMethod == session.Method && s.UserVerified == session.UserVerified &&
            s.Issuer == session.Issuer && s.Subject == session.Subject && s.DeviceId == session.DeviceId, ct);
        if (!valid) throw new AccessDeniedException();
        return user;
    }

    private async Task<T> InTransactionAsync<T>(string permission, Func<Task<T>> command, CancellationToken ct)
    {
        if (identity.Database.CurrentTransaction is not null || security.Database.CurrentTransaction is not null || authorization.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Nested credential transactions are prohibited.");
        security.Database.SetDbConnection(identity.Database.GetDbConnection(), contextOwnsConnection: false);
        authorization.Database.SetDbConnection(identity.Database.GetDbConnection(), contextOwnsConnection: false);
        await using var transaction = await identity.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await security.Database.UseTransactionAsync(transaction.GetDbTransaction(), ct);
        await authorization.Database.UseTransactionAsync(transaction.GetDbTransaction(), ct);
        try
        {
            await access.RequireAsync(permission, null, ct);
            var result = await command();
            await access.RequireAsync(permission, null, ct);
            await security.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return result;
        }
        finally
        {
            await security.Database.UseTransactionAsync(null, CancellationToken.None);
            await authorization.Database.UseTransactionAsync(null, CancellationToken.None);
        }
    }

    private HttpContext Context()
    {
        var context = http.HttpContext ?? throw new AccessDeniedException();
        if (!context.Request.IsHttps || context.Request.Headers.Origin.Count != 1 ||
            !settings.AllowedOrigins.Contains(context.Request.Headers.Origin.ToString(), StringComparer.Ordinal)) throw new AccessDeniedException();
        return context;
    }

    private IDataProtector Protector(PasskeyChallenge challenge) => protection.CreateProtector("BackendCore.Passkeys.State.v1",
        challenge.TenantId.ToString("D"), challenge.UserId.ToString("D"), challenge.SessionId.ToString("D"),
        challenge.Id.ToString("D"), challenge.Purpose.ToString(), challenge.ResourceId?.ToString("D") ?? "none", challenge.PolicyVersion.ToString(CultureInfo.InvariantCulture));
    private static DeviceScope Scope(VerifiedSession session) => new(session.TenantId, session.UserId, session.Id, session.PolicyVersion, session.Issuer, session.Subject);
    private static void RequireSuccess(IdentityResult result) { if (!result.Succeeded) throw new ConflictException("Credential persistence failed."); }
    private void Event(VerifiedSession session, string name) => security.FactorEvents.Add(new()
    { TenantId = session.TenantId, UserId = session.UserId, Event = name, OccurredDate = clock.LocalNow });
    private sealed record CeremonyState(string FrameworkState, string? DeviceCredential);
}
