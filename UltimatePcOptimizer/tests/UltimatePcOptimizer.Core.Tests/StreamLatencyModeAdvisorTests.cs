using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamLatencyModeAdvisorTests
{
    [Fact]
    public void Low_latency_with_buffering_is_disabled()
    {
        foreach (var interaction in new[] { true, false })
        {
            var a = StreamLatencyModeAdvisor.Advise(lowLatencyModeOn: true, realTimeInteractionImportant: interaction, viewersReportBuffering: true);
            Assert.Equal(StreamLatencyModeVerdict.DisableLowLatencyForBuffering, a.Verdict);
            Assert.True(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Low_latency_interactive_no_buffering_is_kept()
    {
        var a = StreamLatencyModeAdvisor.Advise(lowLatencyModeOn: true, realTimeInteractionImportant: true, viewersReportBuffering: false);
        Assert.Equal(StreamLatencyModeVerdict.LowLatencyFineInteractive, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Low_latency_without_interaction_need_is_optional()
    {
        var a = StreamLatencyModeAdvisor.Advise(lowLatencyModeOn: true, realTimeInteractionImportant: false, viewersReportBuffering: false);
        Assert.Equal(StreamLatencyModeVerdict.LowLatencyOkButOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Normal_latency_interactive_no_buffering_considers_low_latency()
    {
        var a = StreamLatencyModeAdvisor.Advise(lowLatencyModeOn: false, realTimeInteractionImportant: true, viewersReportBuffering: false);
        Assert.Equal(StreamLatencyModeVerdict.ConsiderLowLatencyForInteraction, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Normal_latency_otherwise_is_resilient_default()
    {
        // no interaction need, or buffering present
        Assert.Equal(StreamLatencyModeVerdict.NormalLatencyFineResilient,
            StreamLatencyModeAdvisor.Advise(false, realTimeInteractionImportant: false, viewersReportBuffering: false).Verdict);
        Assert.Equal(StreamLatencyModeVerdict.NormalLatencyFineResilient,
            StreamLatencyModeAdvisor.Advise(false, realTimeInteractionImportant: true, viewersReportBuffering: true).Verdict);
        Assert.Equal(StreamLatencyModeVerdict.NormalLatencyFineResilient,
            StreamLatencyModeAdvisor.Advise(false, realTimeInteractionImportant: false, viewersReportBuffering: true).Verdict);
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var on in new[] { true, false })
            foreach (var interaction in new[] { true, false })
                foreach (var buffering in new[] { true, false })
                {
                    var a = StreamLatencyModeAdvisor.Advise(on, interaction, buffering);
                    bool expectChange = on ? buffering : (interaction && !buffering);
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
