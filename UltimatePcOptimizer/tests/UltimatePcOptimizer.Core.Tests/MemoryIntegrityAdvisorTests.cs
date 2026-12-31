using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MemoryIntegrityAdvisorTests
{
    private static readonly UsageScenario[] Scenarios =
    {
        UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Unsupported_platform_has_nothing_to_set(bool enabled)
    {
        var a = MemoryIntegrityAdvisor.Advise(platformSupportsVbs: false, memoryIntegrityEnabled: enabled,
            UsageScenario.General);
        Assert.Equal(MemoryIntegrityVerdict.NotSupported, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Enabled_is_kept_security_first_and_suggests_no_change(UsageScenario scenario)
    {
        var a = MemoryIntegrityAdvisor.Advise(platformSupportsVbs: true, memoryIntegrityEnabled: true, scenario);
        Assert.Equal(MemoryIntegrityVerdict.EnabledSecurityFirst, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("n'ajoute pas de FPS", a.Advice);
    }

    [Fact]
    public void Enabled_in_competitive_frames_disabling_as_a_measured_informed_tradeoff()
    {
        var a = MemoryIntegrityAdvisor.Advise(true, true, UsageScenario.Competitive);
        Assert.Contains("mesure", a.Advice);
        Assert.Contains("acceptez", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    public void Disabled_is_advised_toward_the_secure_direction(UsageScenario scenario)
    {
        var a = MemoryIntegrityAdvisor.Advise(platformSupportsVbs: true, memoryIntegrityEnabled: false, scenario);
        Assert.Equal(MemoryIntegrityVerdict.DisabledConsiderEnabling, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("renforce la protection", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var supports in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var s in Scenarios)
                {
                    var advice = MemoryIntegrityAdvisor.Advise(supports, enabled, s).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
