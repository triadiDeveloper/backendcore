using BackendCore.Infrastructure.Security;

namespace BackendCore.Tests;

public sealed class NativePasskeySettingsTests
{
    private static NativePasskeySettings Settings(string origin) => new()
    {
        RelyingPartyId = "synthetic.test",
        AllowedOrigins = [origin],
        ApplicationId = "Synthetic",
        EnvironmentId = "Test",
        KeyRingPath = Path.GetFullPath("synthetic-test-key-ring"),
        KeyProtectionCertificatePath = Path.GetFullPath("synthetic-test-cert.pfx")
    };

    [Theory]
    [InlineData("http://synthetic.test")]
    [InlineData("https://synthetic.test/extra")]
    [InlineData("https://synthetic.test.attacker.test")]
    [InlineData("https://synthetic.test?redirect=x")]
    [InlineData("https://*.synthetic.test")]
    public void Nonexact_or_untrusted_origin_configuration_is_rejected(string origin)
        => Assert.Throws<ArgumentException>(() => Settings(origin).Validate());

    [Fact]
    public void Exact_https_origin_within_rp_scope_is_accepted()
        => Settings("https://app.synthetic.test:8443").Validate();
}
