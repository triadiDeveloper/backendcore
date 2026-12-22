namespace BackendCore.Infrastructure.Security;

public sealed class NativePasskeySettings
{
    public string RelyingPartyId { get; set; } = "";
    public string[] AllowedOrigins { get; set; } = [];
    public bool EnableDeviceBinding { get; set; }
    public string ApplicationId { get; set; } = "";
    public string EnvironmentId { get; set; } = "";
    public string FingerprintKeyId { get; set; } = "";
    public string FingerprintKeyBase64 { get; set; } = "";
    public string KeyRingPath { get; set; } = "";
    public string KeyProtectionCertificatePath { get; set; } = "";
    public string KeyProtectionCertificatePassword { get; set; } = "";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(RelyingPartyId) || Uri.CheckHostName(RelyingPartyId) != UriHostNameType.Dns ||
            string.IsNullOrWhiteSpace(ApplicationId) || string.IsNullOrWhiteSpace(EnvironmentId) ||
            string.IsNullOrWhiteSpace(KeyRingPath) || !Path.IsPathFullyQualified(KeyRingPath) ||
            string.IsNullOrWhiteSpace(KeyProtectionCertificatePath) || !Path.IsPathFullyQualified(KeyProtectionCertificatePath) ||
            AllowedOrigins.Length is < 1 or > 10)
            throw new ArgumentException("Native passkeys require an explicit RP ID, origins, application/environment and protected persistent key ring.");
        foreach (var origin in AllowedOrigins)
        {
            if (origin.Contains('*') || !Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo.Length != 0 ||
                uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0 ||
                origin != uri.GetLeftPart(UriPartial.Authority) ||
                !(uri.Host == RelyingPartyId || uri.Host.EndsWith("." + RelyingPartyId, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Passkey origins must be exact HTTPS origins within the configured RP ID.");
        }
    }
}
