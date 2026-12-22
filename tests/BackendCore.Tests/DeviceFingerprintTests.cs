using System.Security.Cryptography;
using BackendCore.Infrastructure.Security;

namespace BackendCore.Tests;

public sealed class DeviceFingerprintTests
{
    private static readonly DeviceScope Scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, "https://identity.synthetic.test", "synthetic-subject");
    private static byte[] TestKey => Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();

    [Fact]
    public void Opaque_credential_is_random_and_its_digest_does_not_reveal_it()
    {
        using var service = new DeviceFingerprint(TestKey, "test-epoch", "Synthetic", "Test");
        var credential = service.CreateCredential();
        Assert.Equal(43, credential.Length);
        Assert.NotEqual(credential, service.CreateCredential());
        var digest = service.Compute(Scope, credential);
        Assert.Equal(64, digest.Length);
        Assert.DoesNotContain(credential, digest);
        Assert.Equal(digest, service.Compute(Scope, credential));
    }

    [Fact]
    public void Fingerprint_is_bound_to_tenant_user_session_policy_application_environment_and_key_epoch()
    {
        using var service = new DeviceFingerprint(TestKey, "epoch-1", "Synthetic", "Test");
        var credential = service.CreateCredential();
        var expected = service.Compute(Scope, credential);
        foreach (var other in new[] { Scope with { TenantId = Guid.NewGuid() }, Scope with { UserId = Guid.NewGuid() },
            Scope with { SessionId = Guid.NewGuid() }, Scope with { PolicyVersion = 2 }, Scope with { Subject = "other" },
            Scope with { Issuer = "https://other.synthetic.test" } })
            Assert.NotEqual(expected, service.Compute(other, credential));
        using var anotherApp = new DeviceFingerprint(TestKey, "epoch-1", "Other", "Test");
        using var anotherEnvironment = new DeviceFingerprint(TestKey, "epoch-1", "Synthetic", "Other");
        using var anotherEpoch = new DeviceFingerprint(TestKey, "epoch-2", "Synthetic", "Test");
        Assert.NotEqual(expected, anotherApp.Compute(Scope, credential));
        Assert.NotEqual(expected, anotherEnvironment.Compute(Scope, credential));
        Assert.NotEqual(expected, anotherEpoch.Compute(Scope, credential));
    }

    [Fact]
    public void Key_is_copied_and_disposed_instance_cannot_hash_with_a_zeroed_key()
    {
        var key = TestKey;
        var service = new DeviceFingerprint(key, "epoch-1", "Synthetic", "Test");
        var credential = service.CreateCredential();
        var expected = service.Compute(Scope, credential);
        CryptographicOperations.ZeroMemory(key);
        Assert.Equal(expected, service.Compute(Scope, credential));
        service.Dispose();
        Assert.Throws<ObjectDisposedException>(() => service.Compute(Scope, credential));
    }

    [Fact]
    public void Empty_scope_and_fingerprint_style_client_input_are_rejected()
    {
        using var service = new DeviceFingerprint(TestKey, "epoch-1", "Synthetic", "Test");
        Assert.Throws<ArgumentException>(() => service.Compute(Scope, "browser-user-agent"));
        Assert.Throws<ArgumentException>(() => service.Compute(Scope with { SessionId = Guid.Empty }, service.CreateCredential()));
    }
}
