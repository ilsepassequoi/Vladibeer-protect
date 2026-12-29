using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WebcamCaptureAdvisorTests
{
    [Fact]
    public void Sixty_frames_suggests_thirty_for_facecam()
    {
        var a = WebcamCaptureAdvisor.Advise(WebcamOutputLevel.Full1080OrHigher, sixtyFrames: true, prominentInLayout: true);
        Assert.Equal(WebcamCaptureVerdict.ConsiderThirtyForFacecam, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Sixty_frames_wins_over_resolution_regardless_of_layout()
    {
        var a = WebcamCaptureAdvisor.Advise(WebcamOutputLevel.LowSdOrHd720, sixtyFrames: true, prominentInLayout: false);
        Assert.Equal(WebcamCaptureVerdict.ConsiderThirtyForFacecam, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void High_res_small_cam_is_lowered()
    {
        var a = WebcamCaptureAdvisor.Advise(WebcamOutputLevel.Full1080OrHigher, sixtyFrames: false, prominentInLayout: false);
        Assert.Equal(WebcamCaptureVerdict.LowerOversizedSmallCam, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void High_res_prominent_cam_is_justified()
    {
        var a = WebcamCaptureAdvisor.Advise(WebcamOutputLevel.Full1080OrHigher, sixtyFrames: false, prominentInLayout: true);
        Assert.Equal(WebcamCaptureVerdict.HighResJustifiedKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Low_res_prominent_cam_may_raise()
    {
        var a = WebcamCaptureAdvisor.Advise(WebcamOutputLevel.LowSdOrHd720, sixtyFrames: false, prominentInLayout: true);
        Assert.Equal(WebcamCaptureVerdict.LowResMayRaiseIfProminent, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Low_res_small_cam_is_well_matched()
    {
        var a = WebcamCaptureAdvisor.Advise(WebcamOutputLevel.LowSdOrHd720, sixtyFrames: false, prominentInLayout: false);
        Assert.Equal(WebcamCaptureVerdict.ModestWellMatchedKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = WebcamCaptureAdvisor.Advise(WebcamOutputLevel.Unknown, sixtyFrames: true, prominentInLayout: false);
        Assert.Equal(WebcamCaptureVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_only_in_waste_cases_and_never_promises_fps()
    {
        foreach (WebcamOutputLevel level in System.Enum.GetValues(typeof(WebcamOutputLevel)))
            foreach (var sixty in new[] { true, false })
                foreach (var prominent in new[] { true, false })
                {
                    var a = WebcamCaptureAdvisor.Advise(level, sixty, prominent);
                    bool expectChange =
                        (level != WebcamOutputLevel.Unknown && sixty) ||
                        (level == WebcamOutputLevel.Full1080OrHigher && !sixty && !prominent);
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
