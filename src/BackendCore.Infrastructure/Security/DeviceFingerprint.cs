using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace BackendCore.Infrastructure.Security;

public sealed record DeviceScope(Guid TenantId, Guid UserId, Guid SessionId, int PolicyVersion, string Issuer, string Subject);

/// <summary>Explicit credential binding, without browser fingerprinting or biometric data.</summary>
public sealed class DeviceFingerprint : IDisposable
{
    private readonly byte[] key;
    private readonly string application;
    private readonly string environment;
    private bool disposed;
    public string KeyId { get; }

    public DeviceFingerprint(byte[] key, string keyId, string application, string environment)
    {
        if (key.Length != 32 || string.IsNullOrWhiteSpace(keyId) || keyId.Length > 100 ||
            string.IsNullOrWhiteSpace(application) || application.Length > 100 ||
            string.IsNullOrWhiteSpace(environment) || environment.Length > 100)
            throw new ArgumentException("A separate 256-bit key, key epoch, application and environment are required.");
        this.key = key.ToArray();
        KeyId = keyId;
        this.application = application;
        this.environment = environment;
    }

    public string CreateCredential()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    }

    public string Compute(DeviceScope scope, string credential)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (scope.TenantId == Guid.Empty || scope.UserId == Guid.Empty || scope.SessionId == Guid.Empty || scope.PolicyVersion < 1 ||
            string.IsNullOrWhiteSpace(scope.Issuer) || scope.Issuer.Length > 256 || string.IsNullOrWhiteSpace(scope.Subject) || scope.Subject.Length > 256 ||
            credential.Length != 43 || credential.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_')))
            throw new ArgumentException("Invalid device credential scope.");
        using var payload = new MemoryStream();
        Span<byte> length = stackalloc byte[4];
        foreach (var part in new[] { "BackendCore.Device.v1", application, environment, KeyId, scope.Issuer, scope.Subject, "User", scope.TenantId.ToString("D"),
            scope.UserId.ToString("D"), scope.SessionId.ToString("D"), scope.PolicyVersion.ToString(System.Globalization.CultureInfo.InvariantCulture), credential })
        {
            var bytes = Encoding.UTF8.GetBytes(part);
            BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
            payload.Write(length);
            payload.Write(bytes);
        }
        return Convert.ToHexString(HMACSHA256.HashData(key, payload.ToArray()));
    }

    public void Dispose()
    {
        CryptographicOperations.ZeroMemory(key);
        disposed = true;
    }
}
