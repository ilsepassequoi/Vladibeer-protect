using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FastSyncAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Vrr_active_prefers_disable_and_suggests_off_only_when_enabled(bool enabled)
    {
        var a = FastSyncAdvisor.Advise(vrrActive: true, framerateWellAboveRefresh: true,
            fastSyncEnabled: enabled, UsageScenario.General);
        Assert.Equal(FastSyncVerdict.VrrPreferDisable, a.Verdict);
        Assert.Equal(enabled, a.ChangeSuggested); // suggest turning off only if it is on
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void No_vrr_without_headroom_is_not_recommended(bool enabled)
    {
        var a = FastSyncAdvisor.Advise(vrrActive: false, framerateWellAboveRefresh: false,
            fastSyncEnabled: enabled, UsageScenario.Competitive);
        Assert.Equal(FastSyncVerdict.NoVrrInsufficientHeadroom, a.Verdict);
        Assert.Equal(enabled, a.ChangeSuggested);
        Assert.Contains("saccade", a.Advice);
    }

    [Fact]
    public void No_vrr_high_headroom_enabled_is_reasonable_no_change()
    {
        var a = FastSyncAdvisor.Advise(vrrActive: false, framerateWellAboveRefresh: true,
            fastSyncEnabled: true, UsageScenario.General);
        Assert.Equal(FastSyncVerdict.EnabledHighHeadroomReasonable, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("micro-saccadement", a.Advice);
    }

    [Fact]
    public void No_vrr_high_headroom_off_is_optional_to_try()
    {
        var a = FastSyncAdvisor.Advise(vrrActive: false, framerateWellAboveRefresh: true,
            fastSyncEnabled: false, UsageScenario.General);
        Assert.Equal(FastSyncVerdict.NoVrrHighHeadroomOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_adds_a_note_in_the_optional_case()
    {
        var general = FastSyncAdvisor.Advise(false, true, false, UsageScenario.General);
        var competitive = FastSyncAdvisor.Advise(false, true, false, UsageScenario.Competitive);
        Assert.DoesNotContain("En compétition", general.Advice);
        Assert.Contains("En compétition", competitive.Advice);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = FastSyncAdvisor.Advise(true, true, false, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var vrr in new[] { true, false })
            foreach (var headroom in new[] { true, false })
                foreach (var enabled in new[] { true, false })
                    foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                                 UsageScenario.Streaming, UsageScenario.Mixed })
                    {
                        var advice = FastSyncAdvisor.Advise(vrr, headroom, enabled, scenario).Advice;
                        Assert.False(string.IsNullOrWhiteSpace(advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                    }
    }
}
