using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamCaptureMethodAdvisorTests
{
    [Fact]
    public void Game_capture_single_game_is_kept()
    {
        var a = StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.GameCapture, needsWholeScreenOrMultipleApps: false, gameCaptureHookWorks: true);
        Assert.Equal(StreamCaptureMethodVerdict.GameCaptureEfficientKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Game_capture_but_needs_whole_screen_is_flagged_informational()
    {
        var a = StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.GameCapture, needsWholeScreenOrMultipleApps: true, gameCaptureHookWorks: true);
        Assert.Equal(StreamCaptureMethodVerdict.GameCaptureMayMissOtherContent, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Display_capture_single_game_with_working_hook_switches_to_game_capture()
    {
        var a = StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.DisplayCapture, needsWholeScreenOrMultipleApps: false, gameCaptureHookWorks: true);
        Assert.Equal(StreamCaptureMethodVerdict.SwitchToGameCaptureFromDisplay, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Display_capture_single_game_hook_fails_is_legit_fallback()
    {
        var a = StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.DisplayCapture, needsWholeScreenOrMultipleApps: false, gameCaptureHookWorks: false);
        Assert.Equal(StreamCaptureMethodVerdict.DisplayCaptureFallbackHookFails, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Display_capture_when_whole_screen_needed_is_justified()
    {
        var a = StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.DisplayCapture, needsWholeScreenOrMultipleApps: true, gameCaptureHookWorks: true);
        Assert.Equal(StreamCaptureMethodVerdict.DisplayCaptureJustified, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Window_capture_single_game_with_hook_suggests_game_capture_optional()
    {
        var a = StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.WindowCapture, needsWholeScreenOrMultipleApps: false, gameCaptureHookWorks: true);
        Assert.Equal(StreamCaptureMethodVerdict.ConsiderGameCaptureOverWindow, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Window_capture_fallback_when_hook_fails_is_reasonable()
    {
        var a = StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.WindowCapture, needsWholeScreenOrMultipleApps: false, gameCaptureHookWorks: false);
        Assert.Equal(StreamCaptureMethodVerdict.WindowCaptureReasonable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.Unknown, needsWholeScreenOrMultipleApps: false, gameCaptureHookWorks: true);
        Assert.Equal(StreamCaptureMethodVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_display_for_single_game_with_hook_suggests_change_and_never_promises_fps()
    {
        foreach (StreamCaptureMethod method in System.Enum.GetValues(typeof(StreamCaptureMethod)))
            foreach (var needsMore in new[] { true, false })
                foreach (var hook in new[] { true, false })
                {
                    var a = StreamCaptureMethodAdvisor.Advise(method, needsMore, hook);
                    bool expectChange = method == StreamCaptureMethod.DisplayCapture && !needsMore && hook;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
