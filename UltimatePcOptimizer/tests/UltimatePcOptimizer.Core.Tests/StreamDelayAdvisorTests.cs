using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamDelayAdvisorTests
{
    [Fact]
    public void Competitive_sniping_risk_without_delay_adds_delay()
    {
        foreach (var interactive in new[] { true, false })
        {
            var a = StreamDelayAdvisor.Advise(competitiveSnipingRisk: true, delayEnabled: false, interactivityImportant: interactive);
            Assert.Equal(StreamDelayVerdict.AddDelayForSnipingProtection, a.Verdict);
            Assert.True(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Competitive_sniping_risk_with_delay_is_kept()
    {
        foreach (var interactive in new[] { true, false })
        {
            var a = StreamDelayAdvisor.Advise(competitiveSnipingRisk: true, delayEnabled: true, interactivityImportant: interactive);
            Assert.Equal(StreamDelayVerdict.DelayProtectingKeep, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void No_sniping_with_delay_and_interactivity_removes_delay()
    {
        var a = StreamDelayAdvisor.Advise(competitiveSnipingRisk: false, delayEnabled: true, interactivityImportant: true);
        Assert.Equal(StreamDelayVerdict.RemoveDelayForInteractivity, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void No_sniping_with_delay_but_no_interactivity_need_is_optional()
    {
        var a = StreamDelayAdvisor.Advise(competitiveSnipingRisk: false, delayEnabled: true, interactivityImportant: false);
        Assert.Equal(StreamDelayVerdict.DelayHarmlessOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void No_sniping_without_delay_is_fine()
    {
        foreach (var interactive in new[] { true, false })
        {
            var a = StreamDelayAdvisor.Advise(competitiveSnipingRisk: false, delayEnabled: false, interactivityImportant: interactive);
            Assert.Equal(StreamDelayVerdict.NoDelayFineInteractive, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var sniping in new[] { true, false })
            foreach (var delay in new[] { true, false })
                foreach (var interactive in new[] { true, false })
                {
                    var a = StreamDelayAdvisor.Advise(sniping, delay, interactive);
                    bool expectChange = sniping ? !delay : (delay && interactive);
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
