using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using BackendCore.Application.Security;
using BackendCore.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BackendCore.Infrastructure.Security;

public static class NativePasskeyRegistration
{
    public static IServiceCollection AddBackendCoreNativePasskeys(this IServiceCollection services, NativePasskeySettings settings)
    {
        settings.Validate();
        var key = Convert.FromBase64String(settings.FingerprintKeyBase64);
        DeviceFingerprint digest;
        try { digest = new DeviceFingerprint(key, settings.FingerprintKeyId, settings.ApplicationId, settings.EnvironmentId); }
        finally { CryptographicOperations.ZeroMemory(key); }
        var certificate = X509CertificateLoader.LoadPkcs12FromFile(settings.KeyProtectionCertificatePath,
            settings.KeyProtectionCertificatePassword, X509KeyStorageFlags.EphemeralKeySet);
        if (!certificate.HasPrivateKey || certificate.NotAfter.ToUniversalTime() <= DateTime.UtcNow || certificate.NotBefore.ToUniversalTime() > DateTime.UtcNow)
        { certificate.Dispose(); digest.Dispose(); throw new ArgumentException("A valid dedicated key-protection certificate is required."); }
        services.AddSingleton(settings);
        services.AddSingleton(digest);
        services.AddDataProtection().SetApplicationName($"BackendCore/{settings.ApplicationId}/{settings.EnvironmentId}")
            .PersistKeysToFileSystem(new DirectoryInfo(settings.KeyRingPath)).ProtectKeysWithCertificate(certificate);
        services.AddIdentityCore<ApplicationUser>(options => options.Stores.SchemaVersion = IdentitySchemaVersions.Version3)
            .AddRoles<ApplicationRole>().AddEntityFrameworkStores<IdentityDbContext>().AddSignInManager();
        services.Configure<IdentityPasskeyOptions>(options =>
        {
            options.ServerDomain = settings.RelyingPartyId;
            options.UserVerificationRequirement = "required";
            options.AuthenticatorTimeout = TimeSpan.FromMinutes(2);
            options.ValidateOrigin = context => ValueTask.FromResult(!context.CrossOrigin &&
                settings.AllowedOrigins.Contains(context.Origin, StringComparer.Ordinal) && context.HttpContext.Request.IsHttps);
        });
        services.AddScoped<IPasskeyOperations, NativePasskeyOperations>();
        services.AddScoped<PasskeyService>();
        return services;
    }
}
