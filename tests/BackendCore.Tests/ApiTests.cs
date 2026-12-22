using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BackendCore.Tests;

public sealed class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;
    public ApiTests(WebApplicationFactory<Program> factory) => client = factory.CreateClient(new WebApplicationFactoryClientOptions
    { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    [Fact]
    public async Task Liveness_is_available_without_identity_or_database()
    {
        using var result = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal("nosniff", Assert.Single(result.Headers.GetValues("X-Content-Type-Options")));
        Assert.True(result.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task Readiness_fails_when_required_configuration_is_missing()
    {
        using var result = await client.GetAsync("/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, result.StatusCode);
    }

    [Fact]
    public async Task Unknown_and_protected_routes_require_authentication()
    {
        using var result = await client.GetAsync("/api/v1/system/info");
        Assert.Equal(HttpStatusCode.Unauthorized, result.StatusCode);
        Assert.Empty(result.Content.Headers.ContentEncoding);
    }

    [Fact]
    public async Task Untrusted_correlation_header_is_not_reflected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-ID", "untrusted-input");
        using var result = await client.SendAsync(request);
        Assert.NotEqual("untrusted-input", Assert.Single(result.Headers.GetValues("X-Correlation-ID")));
    }
}
