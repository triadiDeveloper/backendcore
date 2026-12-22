using BackendCore.EnterpriseApi.Security;

namespace BackendCore.Tests;

public sealed class JsonMaskerTests
{
    [Fact]
    public void Masks_sensitive_properties_recursively_and_preserves_safe_values()
    {
        var result = JsonMasker.Mask(new { name = "safe", password = "secret", nested = new { accessToken = "token" } });

        Assert.Equal("safe", result!["name"]!.GetValue<string>());
        Assert.Equal("***MASKED***", result["password"]!.GetValue<string>());
        Assert.Equal("***MASKED***", result["nested"]!["accessToken"]!.GetValue<string>());
    }
}
