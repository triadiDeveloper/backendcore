using BackendCore.Domain.Security;

namespace BackendCore.Tests;

public sealed class AssurancePolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(AuthenticationMethod.EmailOtp)]
    [InlineData(AuthenticationMethod.SmsOtp)]
    [InlineData(AuthenticationMethod.RecoveryCode)]
    [InlineData(AuthenticationMethod.Totp)]
    public void Privileged_policy_cannot_be_satisfied_by_fallback_or_device(AuthenticationMethod method)
        => Assert.False(AssurancePolicy.Satisfies(new(method, Now), AssuranceRequirement.PhishingResistant, Now, TimeSpan.FromMinutes(5), trustedDevice: true));

    [Fact]
    public void Administrator_and_sensitive_policies_cannot_be_downgraded()
    {
        Assert.Equal(AssuranceRequirement.PhishingResistant, AssurancePolicy.Resolve([AssuranceRequirement.Password], true, false, false));
        Assert.Equal(AssuranceRequirement.PhishingResistant, AssurancePolicy.Resolve([AssuranceRequirement.Password], false, true, false));
        Assert.Equal(AssuranceRequirement.StrongMfa, AssurancePolicy.Resolve([AssuranceRequirement.Password, AssuranceRequirement.StrongMfa], false, false, false));
    }

    [Fact]
    public void Passkey_requires_verified_user_presence_and_freshness()
    {
        Assert.False(Check(new(AuthenticationMethod.Passkey, Now, false)));
        Assert.False(Check(new(AuthenticationMethod.Passkey, Now.AddMinutes(-6), true)));
        Assert.False(Check(new(AuthenticationMethod.Passkey, Now.AddSeconds(1), true)));
        Assert.True(Check(new(AuthenticationMethod.Passkey, Now, true)));
    }

    [Fact]
    public void External_claim_requires_trusted_issuer_assurance()
    {
        Assert.False(Check(new(AuthenticationMethod.ExternalPhishingResistant, Now, true, false)));
        Assert.True(Check(new(AuthenticationMethod.ExternalPhishingResistant, Now, true, true)));
    }

    private static bool Check(AssuranceEvidence evidence) => AssurancePolicy.Satisfies(evidence,
        AssuranceRequirement.PhishingResistant, Now, TimeSpan.FromMinutes(5));
}
