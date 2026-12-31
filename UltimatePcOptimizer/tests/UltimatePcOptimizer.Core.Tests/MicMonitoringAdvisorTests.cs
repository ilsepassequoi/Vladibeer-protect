using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MicMonitoringAdvisorTests
{
    [Fact]
    public void Echo_feedback_is_resolved()
    {
        var a = MicMonitoringAdvisor.Advise(monitoringEnabled: true, usingHeadphones: false, echoOrFeedbackHeard: true);
        Assert.Equal(MicMonitoringVerdict.ResolveEchoFeedback, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Echo_takes_priority_even_on_headphones()
    {
        var a = MicMonitoringAdvisor.Advise(monitoringEnabled: true, usingHeadphones: true, echoOrFeedbackHeard: true);
        Assert.Equal(MicMonitoringVerdict.ResolveEchoFeedback, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Monitoring_on_speakers_is_flagged()
    {
        var a = MicMonitoringAdvisor.Advise(monitoringEnabled: true, usingHeadphones: false, echoOrFeedbackHeard: false);
        Assert.Equal(MicMonitoringVerdict.DisableMonitoringOnSpeakers, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Monitoring_on_headphones_is_fine()
    {
        var a = MicMonitoringAdvisor.Advise(monitoringEnabled: true, usingHeadphones: true, echoOrFeedbackHeard: false);
        Assert.Equal(MicMonitoringVerdict.MonitoringOnHeadphonesFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Monitoring_off_is_the_safe_default()
    {
        foreach (var headphones in new[] { true, false })
            foreach (var echo in new[] { true, false })
            {
                var a = MicMonitoringAdvisor.Advise(monitoringEnabled: false, usingHeadphones: headphones, echoOrFeedbackHeard: echo);
                Assert.Equal(MicMonitoringVerdict.MonitoringOffNormal, a.Verdict);
                Assert.False(a.ChangeSuggested);
            }
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var headphones in new[] { true, false })
                foreach (var echo in new[] { true, false })
                {
                    var a = MicMonitoringAdvisor.Advise(enabled, headphones, echo);
                    bool expectChange = enabled && (echo || !headphones);
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
