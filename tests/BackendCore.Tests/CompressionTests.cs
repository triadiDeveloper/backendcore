using System.IO.Compression;
using System.Net;
using System.Text;
using BackendCore.EnterpriseApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BackendCore.Tests;

#pragma warning disable ASPDEPR004, ASPDEPR008 // TestServer requires the legacy IWebHostBuilder adapter in .NET 10.
public sealed class CompressionTests
{
    private static readonly string Payload = "{\"items\":[\"" + new string('x', 4096) + "\"]}";

    private static TestServer Server(bool https = true, bool safe = true, bool excluded = false,
        bool cookie = false, bool encoded = false, int status = 200, string contentType = "application/json",
        bool attachment = false, params (string Key, string Value)[] configuration)
    {
        var values = new Dictionary<string, string?> { ["ResponseCompression:EnableForHttps"] = https.ToString() };
        foreach (var (key, value) in configuration) values["ResponseCompression:" + key] = value;
        return new TestServer(new WebHostBuilder().ConfigureServices(services =>
        {
            services.AddRouting();
            services.AddBackendCoreCompression(new ConfigurationBuilder().AddInMemoryCollection(values).Build());
        }).Configure(app =>
        {
            app.UseRouting();
            app.UseBackendCoreCompression();
            app.UseEndpoints(endpoints =>
            {
                var endpoint = endpoints.MapGet("/payload", async context =>
                {
                    context.Response.StatusCode = status;
                    context.Response.ContentType = contentType;
                    if (cookie) context.Response.Headers.SetCookie = "synthetic=opaque; Secure; HttpOnly";
                    if (encoded) context.Response.Headers.ContentEncoding = "synthetic";
                    if (attachment) context.Response.Headers.ContentDisposition = "attachment";
                    await context.Response.WriteAsync(Payload);
                });
                if (safe) endpoint.WithMetadata(new SafeCompression());
                if (excluded) endpoint.WithMetadata(new ExcludeCompression());
            });
        }));
    }

    private static async Task<HttpResponseMessage> Request(TestServer server, string accept)
    {
        using var client = server.CreateClient();
        client.BaseAddress = new Uri("https://localhost");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/payload");
        request.Headers.AcceptEncoding.ParseAdd(accept);
        return await client.SendAsync(request);
    }

    [Theory]
    [InlineData("br, gzip", "br")]
    [InlineData("br;q=0.2, gzip;q=0.8", "gzip")]
    [InlineData("br;q=0, gzip", "gzip")]
    [InlineData("gzip;q=0, br", "br")]
    [InlineData("*", "br")]
    public async Task Safe_json_negotiates_and_round_trips(string accept, string encoding)
    {
        using var server = Server();
        using var response = await Request(server, accept);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(encoding, Assert.Single(response.Content.Headers.ContentEncoding));
        Assert.Contains("Accept-Encoding", response.Headers.Vary);
        Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
        await using var stream = await response.Content.ReadAsStreamAsync();
        await using Stream decoded = encoding == "br"
            ? new BrotliStream(stream, CompressionMode.Decompress)
            : new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(decoded, Encoding.UTF8);
        Assert.Equal(Payload, await reader.ReadToEndAsync());
    }

    [Theory]
    [InlineData("br;q=0, gzip;q=0, *;q=0")]
    [InlineData("identity")]
    [InlineData("unsupported")]
    public async Task No_acceptable_provider_preserves_identity(string accept)
    {
        using var server = Server();
        using var response = await Request(server, accept);
        Assert.Empty(response.Content.Headers.ContentEncoding);
        Assert.Equal(Payload, await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("https-default")]
    [InlineData("unknown")]
    [InlineData("sensitive")]
    [InlineData("cookie")]
    [InlineData("error")]
    [InlineData("jwe")]
    [InlineData("stream")]
    [InlineData("download")]
    [InlineData("disabled")]
    public async Task Confidential_unclassified_and_disabled_responses_are_never_compressed(string scenario)
    {
        using var server = Server(https: scenario != "https-default", safe: scenario != "unknown",
            excluded: scenario == "sensitive", cookie: scenario == "cookie", status: scenario == "error" ? 500 : 200,
            contentType: scenario == "jwe" ? "application/jose" : scenario == "stream" ? "text/event-stream" : "application/json",
            attachment: scenario == "download", configuration: [("Enabled", (scenario != "disabled").ToString())]);
        using var response = await Request(server, "br, gzip");
        Assert.Empty(response.Content.Headers.ContentEncoding);
        Assert.Equal(Payload, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Existing_content_encoding_is_not_compressed_twice()
    {
        using var server = Server(encoded: true);
        using var response = await Request(server, "br, gzip");
        Assert.Equal("synthetic", Assert.Single(response.Content.Headers.ContentEncoding));
        Assert.Equal(Payload, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Disabled_brotli_uses_configured_gzip_provider()
    {
        using var server = Server(configuration: [("EnableBrotli", "false")]);
        using var response = await Request(server, "br, gzip");
        Assert.Equal("gzip", Assert.Single(response.Content.Headers.ContentEncoding));
    }

    [Theory]
    [InlineData("ExcludeSensitiveEndpoints", "false")]
    [InlineData("ExcludeEncryptedPayload", "false")]
    [InlineData("BrotliLevel", "99")]
    [InlineData("GzipLevel", "99")]
    public void Invalid_or_unsafe_configuration_is_rejected(string key, string value)
    {
        var services = new ServiceCollection();
        services.AddBackendCoreCompression(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ResponseCompression:" + key] = value }).Build());
        using var provider = services.BuildServiceProvider();
        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<BackendCoreCompressionOptions>>().Value);
    }
}
#pragma warning restore ASPDEPR004, ASPDEPR008
