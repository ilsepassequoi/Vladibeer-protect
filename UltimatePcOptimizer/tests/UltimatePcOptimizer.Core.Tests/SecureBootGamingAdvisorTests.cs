using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SecureBootGamingAdvisorTests
{
    [Fact]
    public void Legacy_boot_platform_reports_not_supported()
    {
        var a = SecureBootGamingAdvisor.Advise(
            secureBootEnabled: false, anticheatRequiresSecureBoot: true, platformSupportsSecureBoot: false);
        Assert.Equal(SecureBootGamingVerdict.NotSupportedLegacyBoot, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_is_healthy_no_change()
    {
        var a = SecureBootGamingAdvisor.Advise(
            secureBootEnabled: true, anticheatRequiresSecureBoot: false, platformSupportsSecureBoot: true);
        Assert.Equal(SecureBootGamingVerdict.EnabledHealthy, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_with_anticheat_requirement_suggests_enabling()
    {
        var a = SecureBootGamingAdvisor.Advise(
            secureBootEnabled: false, anticheatRequiresSecureBoot: true, platformSupportsSecureBoot: true);
        Assert.Equal(SecureBootGamingVerdict.DisabledRequiredByAnticheatEnable, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_without_requirement_is_optional_no_change()
    {
        var a = SecureBootGamingAdvisor.Advise(
            secureBootEnabled: false, anticheatRequiresSecureBoot: false, platformSupportsSecureBoot: true);
        Assert.Equal(SecureBootGamingVerdict.DisabledNoCostConsiderEnable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Legacy_platform_takes_priority_over_enabled_flag()
    {
        // Même si un drapeau "activé" fuite, une plateforme héritée reste "non pris en charge".
        var a = SecureBootGamingAdvisor.Advise(
            secureBootEnabled: true, anticheatRequiresSecureBoot: false, platformSupportsSecureBoot: false);
        Assert.Equal(SecureBootGamingVerdict.NotSupportedLegacyBoot, a.Verdict);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var anticheat in new[] { true, false })
                foreach (var supported in new[] { true, false })
                {
                    var advice = SecureBootGamingAdvisor.Advise(enabled, anticheat, supported).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
