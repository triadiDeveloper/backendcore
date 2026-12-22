using System.IO.Compression;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace BackendCore.EnterpriseApi;

public sealed class BackendCoreCompressionOptions
{
    public const string SectionName = "ResponseCompression";
    public bool Enabled { get; set; } = true;
    public bool EnableBrotli { get; set; } = true;
    public bool EnableGzip { get; set; } = true;
    public CompressionLevel BrotliLevel { get; set; } = CompressionLevel.Fastest;
    public CompressionLevel GzipLevel { get; set; } = CompressionLevel.Fastest;
    public bool EnableForHttps { get; set; }
    public bool ExcludeSensitiveEndpoints { get; set; } = true;
    public bool ExcludeEncryptedPayload { get; set; } = true;
}

/// <summary>Overrides safe classification for confidential, encrypted, download or streaming endpoints.</summary>
public sealed record ExcludeCompression;

public static class CompressionRegistration
{
    public static IServiceCollection AddBackendCoreCompression(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BackendCoreCompressionOptions>()
            .Bind(configuration.GetSection(BackendCoreCompressionOptions.SectionName))
            .Validate(o => o.ExcludeSensitiveEndpoints && o.ExcludeEncryptedPayload,
                "Sensitive and encrypted response exclusions cannot be disabled.")
            .Validate(o => !o.Enabled || o.EnableBrotli || o.EnableGzip,
                "Enabled compression requires at least one provider.")
            .Validate(o => Enum.IsDefined(o.BrotliLevel) && Enum.IsDefined(o.GzipLevel),
                "Compression levels must be supported CompressionLevel values.")
            .ValidateOnStart();
        services.AddResponseCompression();
        services.AddOptions<ResponseCompressionOptions>().Configure<IOptions<BackendCoreCompressionOptions>>((o, settings) =>
        {
            o.EnableForHttps = settings.Value.EnableForHttps;
            o.MimeTypes = ["application/json", "application/problem+json"];
            if (settings.Value.EnableBrotli) o.Providers.Add<BrotliCompressionProvider>();
            if (settings.Value.EnableGzip) o.Providers.Add<GzipCompressionProvider>();
        });
        services.AddOptions<BrotliCompressionProviderOptions>().Configure<IOptions<BackendCoreCompressionOptions>>(
            (o, settings) => o.Level = settings.Value.BrotliLevel);
        services.AddOptions<GzipCompressionProviderOptions>().Configure<IOptions<BackendCoreCompressionOptions>>(
            (o, settings) => o.Level = settings.Value.GzipLevel);
        services.Replace(ServiceDescriptor.Singleton<IResponseCompressionProvider, ClassifiedCompressionProvider>());
        return services;
    }

    // Invoke after routing so endpoint classification is available. Classification is rechecked on first write.
    public static IApplicationBuilder UseBackendCoreCompression(this IApplicationBuilder app) => app.UseResponseCompression();
}

public sealed class ClassifiedCompressionProvider(IServiceProvider services,
    IOptions<ResponseCompressionOptions> providers, IOptions<BackendCoreCompressionOptions> settings)
    : IResponseCompressionProvider
{
    private readonly ResponseCompressionProvider inner = new(services, providers);

    private bool IsAllowed(HttpContext context) => settings.Value.Enabled &&
        (!context.Request.IsHttps || settings.Value.EnableForHttps) &&
        context.GetEndpoint()?.Metadata.GetMetadata<SafeCompression>() is not null &&
        context.GetEndpoint()?.Metadata.GetMetadata<ExcludeCompression>() is null;

    public bool CheckRequestAcceptsCompression(HttpContext context)
        => IsAllowed(context) && inner.CheckRequestAcceptsCompression(context);

    public ICompressionProvider? GetCompressionProvider(HttpContext context)
        => IsAllowed(context) ? inner.GetCompressionProvider(context) : null;

    public bool ShouldCompressResponse(HttpContext context) => IsAllowed(context) &&
        context.Response.StatusCode is >= 200 and < 300 &&
        !context.Response.Headers.ContainsKey("Set-Cookie") &&
        !context.Response.Headers.ContainsKey("Content-Disposition") &&
        !context.WebSockets.IsWebSocketRequest && inner.ShouldCompressResponse(context);
}
