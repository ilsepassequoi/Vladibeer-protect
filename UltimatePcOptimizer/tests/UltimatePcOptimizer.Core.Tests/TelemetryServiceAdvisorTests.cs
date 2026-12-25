using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class TelemetryServiceAdvisorTests
{
    [Fact]
    public void Running_without_privacy_priority_is_not_a_perf_reason_to_disable()
    {
        var a = TelemetryServiceAdvisor.Advise(diagTrackRunning: true, privacyConcernPrioritized: false);
        Assert.Equal(TelemetryServiceVerdict.RunningNoPerfReasonToDisable, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Fact]
    public void Running_with_privacy_priority_allows_disabling_for_privacy_only()
    {
        var a = TelemetryServiceAdvisor.Advise(diagTrackRunning: true, privacyConcernPrioritized: true);
        Assert.Equal(TelemetryServiceVerdict.RunningDisableForPrivacyOnly, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("confidentialité", a.Advice);
        Assert.Contains("PAS pour les FPS", a.Advice);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Already_stopped_is_limited_and_needs_no_change(bool privacy)
    {
        var a = TelemetryServiceAdvisor.Advise(diagTrackRunning: false, privacyConcernPrioritized: privacy);
        Assert.Equal(TelemetryServiceVerdict.AlreadyLimited, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var running in new[] { true, false })
            foreach (var privacy in new[] { true, false })
            {
                var advice = TelemetryServiceAdvisor.Advise(running, privacy).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
