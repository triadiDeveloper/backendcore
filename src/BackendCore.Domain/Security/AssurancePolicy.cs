namespace BackendCore.Domain.Security;

public enum AuthenticationMethod { Password, EmailOtp, SmsOtp, RecoveryCode, Totp, Passkey, ExternalMfa, ExternalPhishingResistant }
public enum AssuranceRequirement { Password, Mfa, StrongMfa, PhishingResistant }

public sealed record AssuranceEvidence(AuthenticationMethod Method, DateTimeOffset AuthenticatedAt,
    bool UserVerified = false, bool TrustedIssuerAssurance = false);

public static class AssurancePolicy
{
    public static AssuranceRequirement Resolve(IEnumerable<AssuranceRequirement> policies, bool administrator,
        bool sensitiveOperation, bool newDevice)
    {
        var selected = policies.ToArray();
        if (selected.Any(policy => !Enum.IsDefined(policy))) throw new ArgumentException("Unknown assurance policy.");
        var effective = selected.DefaultIfEmpty(AssuranceRequirement.Mfa).Max();
        if (newDevice) effective = Max(effective, AssuranceRequirement.Mfa);
        if (administrator || sensitiveOperation) effective = Max(effective, AssuranceRequirement.PhishingResistant);
        return effective;
    }

    public static bool Satisfies(AssuranceEvidence evidence, AssuranceRequirement required, DateTimeOffset now,
        TimeSpan maximumAge, bool recoverySession = false, bool trustedDevice = false)
    {
        if (!Enum.IsDefined(required) || !Enum.IsDefined(evidence.Method) || maximumAge <= TimeSpan.Zero ||
            evidence.AuthenticatedAt > now || now - evidence.AuthenticatedAt > maximumAge || recoverySession)
            return false;
        // Device recognition never changes the required level or turns recovery into full authentication.
        _ = trustedDevice;
        var level = evidence.Method switch
        {
            AuthenticationMethod.Password => AssuranceRequirement.Password,
            AuthenticationMethod.SmsOtp => AssuranceRequirement.Mfa,
            AuthenticationMethod.Totp => AssuranceRequirement.StrongMfa,
            AuthenticationMethod.Passkey when evidence.UserVerified => AssuranceRequirement.PhishingResistant,
            AuthenticationMethod.ExternalMfa when evidence.TrustedIssuerAssurance => AssuranceRequirement.StrongMfa,
            AuthenticationMethod.ExternalPhishingResistant when evidence.TrustedIssuerAssurance && evidence.UserVerified => AssuranceRequirement.PhishingResistant,
            _ => (AssuranceRequirement)(-1)
        };
        return level >= required;
    }

    private static AssuranceRequirement Max(AssuranceRequirement a, AssuranceRequirement b) => a > b ? a : b;
}
