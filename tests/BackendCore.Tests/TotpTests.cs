using BackendCore.Application.Mfa;

namespace BackendCore.Tests;

public class TotpTests
{
    [Fact]
    public void Generates_and_verifies_rfc6238_vector()
    {
        var service = new TotpService();
        var secret = Convert.FromHexString("3132333435363738393031323334353637383930");
        var timestamp = DateTimeOffset.FromUnixTimeSeconds(59);

        Assert.Equal("287082", service.GenerateCode(secret, timestamp));
        Assert.True(service.Verify(secret, "287082", timestamp, toleranceWindows: 0));
        Assert.False(service.Verify(secret, "287083", timestamp, toleranceWindows: 0));
    }
}
