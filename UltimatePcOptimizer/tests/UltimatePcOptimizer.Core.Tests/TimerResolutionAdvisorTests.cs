using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class TimerResolutionAdvisorTests
{
    [Fact]
    public void Default_idle_resolution_is_healthy_and_suggests_no_change()
    {
        var a = TimerResolutionAdvisor.Assess(15.6, platformClockForced: false, UsageScenario.General);
        Assert.Equal(TimerResolutionVerdict.HealthyDefault, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1.0)]
    [InlineData(2.0)] // borne incluse
    public void Fine_resolution_is_reported_as_foreground_requested(double ms)
    {
        var a = TimerResolutionAdvisor.Assess(ms, platformClockForced: false, UsageScenario.General);
        Assert.Equal(TimerResolutionVerdict.FineTimerActive, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("PAR PROCESSUS", a.Advice);
    }

    [Fact]
    public void Just_above_the_fine_threshold_is_default()
    {
        var a = TimerResolutionAdvisor.Assess(2.01, platformClockForced: false, UsageScenario.General);
        Assert.Equal(TimerResolutionVerdict.HealthyDefault, a.Verdict);
    }

    [Fact]
    public void Forced_platform_clock_is_flagged_and_change_is_suggested()
    {
        var a = TimerResolutionAdvisor.Assess(1.0, platformClockForced: true, UsageScenario.Competitive);
        Assert.Equal(TimerResolutionVerdict.PlatformClockForced, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("useplatformclock", a.Advice);
        Assert.Contains("déconseille", a.Advice);
    }

    [Fact]
    public void Forced_platform_clock_takes_precedence_over_a_fine_timer()
    {
        var a = TimerResolutionAdvisor.Assess(0.5, platformClockForced: true, UsageScenario.General);
        Assert.Equal(TimerResolutionVerdict.PlatformClockForced, a.Verdict);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Invalid_measure_is_unknown(double ms)
        => Assert.Equal(TimerResolutionVerdict.Unknown,
            TimerResolutionAdvisor.Assess(ms, platformClockForced: false, UsageScenario.General).Verdict);

    [Fact]
    public void Competitive_scenario_adds_a_foreground_note()
    {
        var a = TimerResolutionAdvisor.Assess(15.6, platformClockForced: false, UsageScenario.Competitive);
        Assert.Contains("compétition", a.Advice);
    }

    [Fact]
    public void Reports_the_measured_value()
        => Assert.Equal(15.6, TimerResolutionAdvisor.Assess(15.6, false, UsageScenario.General).CurrentResolutionMs);

    [Theory]
    [InlineData(15.6, false, UsageScenario.General)]
    [InlineData(0.5, false, UsageScenario.Competitive)]
    [InlineData(1.0, true, UsageScenario.Mixed)]
    [InlineData(0, false, UsageScenario.Streaming)]
    public void Never_promises_fps(double ms, bool forced, UsageScenario scenario)
    {
        var a = TimerResolutionAdvisor.Assess(ms, forced, scenario);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }
}
