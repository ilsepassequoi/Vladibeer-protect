using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SnapTapSocdAdvisorTests
{
    [Theory]
    [InlineData(SocdGamePolicy.Banned)]
    [InlineData(SocdGamePolicy.Allowed)]
    [InlineData(SocdGamePolicy.Unknown)]
    public void Disabled_is_no_ban_risk_regardless_of_policy(SocdGamePolicy policy)
    {
        var a = SnapTapSocdAdvisor.Advise(featureEnabled: false, policy: policy);
        Assert.Equal(SnapTapSocdVerdict.DisabledNoBanRisk, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_but_banned_suggests_disabling()
    {
        var a = SnapTapSocdAdvisor.Advise(featureEnabled: true, policy: SocdGamePolicy.Banned);
        Assert.Equal(SnapTapSocdVerdict.EnabledButBannedDisable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("bannissement", a.Advice);
    }

    [Fact]
    public void Enabled_and_allowed_is_a_preference()
    {
        var a = SnapTapSocdAdvisor.Advise(featureEnabled: true, policy: SocdGamePolicy.Allowed);
        Assert.Equal(SnapTapSocdVerdict.EnabledAllowedPreference, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_with_unknown_policy_suggests_verification()
    {
        var a = SnapTapSocdAdvisor.Advise(featureEnabled: true, policy: SocdGamePolicy.Unknown);
        Assert.Equal(SnapTapSocdVerdict.EnabledPolicyUnknownVerify, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("vérifiez", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var enabled in new[] { true, false })
            foreach (SocdGamePolicy policy in System.Enum.GetValues(typeof(SocdGamePolicy)))
            {
                var advice = SnapTapSocdAdvisor.Advise(enabled, policy).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
