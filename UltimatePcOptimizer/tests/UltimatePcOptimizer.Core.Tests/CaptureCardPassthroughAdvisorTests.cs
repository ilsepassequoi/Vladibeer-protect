using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CaptureCardPassthroughAdvisorTests
{
    [Fact]
    public void No_capture_card_is_not_applicable()
    {
        foreach (var preview in new[] { true, false })
            foreach (var passthrough in new[] { true, false })
            {
                var a = CaptureCardPassthroughAdvisor.Advise(usingCaptureCard: false, playingOffSoftwarePreview: preview, passthroughOrDirectDisplayAvailable: passthrough);
                Assert.Equal(CaptureCardPassthroughVerdict.NoCaptureCardNotApplicable, a.Verdict);
                Assert.False(a.ChangeSuggested);
            }
    }

    [Fact]
    public void Preview_with_passthrough_available_switches_to_passthrough()
    {
        var a = CaptureCardPassthroughAdvisor.Advise(usingCaptureCard: true, playingOffSoftwarePreview: true, passthroughOrDirectDisplayAvailable: true);
        Assert.Equal(CaptureCardPassthroughVerdict.UsePassthroughNotPreview, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Preview_without_passthrough_reduces_preview_latency()
    {
        var a = CaptureCardPassthroughAdvisor.Advise(usingCaptureCard: true, playingOffSoftwarePreview: true, passthroughOrDirectDisplayAvailable: false);
        Assert.Equal(CaptureCardPassthroughVerdict.ReducePreviewLatencyNoPassthrough, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Playing_off_direct_display_is_good()
    {
        foreach (var passthrough in new[] { true, false })
        {
            var a = CaptureCardPassthroughAdvisor.Advise(usingCaptureCard: true, playingOffSoftwarePreview: false, passthroughOrDirectDisplayAvailable: passthrough);
            Assert.Equal(CaptureCardPassthroughVerdict.PlayingOffDirectGood, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Change_only_when_card_and_playing_off_preview_and_never_promises_fps()
    {
        foreach (var card in new[] { true, false })
            foreach (var preview in new[] { true, false })
                foreach (var passthrough in new[] { true, false })
                {
                    var a = CaptureCardPassthroughAdvisor.Advise(card, preview, passthrough);
                    bool expectChange = card && preview;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
