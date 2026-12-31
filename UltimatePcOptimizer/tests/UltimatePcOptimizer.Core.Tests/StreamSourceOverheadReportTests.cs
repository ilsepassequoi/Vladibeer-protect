using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamSourceOverheadReportTests
{
    private static StreamCaptureMethodAdvice CaptureOk() =>
        StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.GameCapture, needsWholeScreenOrMultipleApps: false, gameCaptureHookWorks: true);

    private static StreamCaptureMethodAdvice CaptureFlagged() =>
        StreamCaptureMethodAdvisor.Advise(StreamCaptureMethod.DisplayCapture, needsWholeScreenOrMultipleApps: false, gameCaptureHookWorks: true);

    private static WebcamCaptureAdvice WebcamOk() =>
        WebcamCaptureAdvisor.Advise(WebcamOutputLevel.LowSdOrHd720, sixtyFrames: false, prominentInLayout: false);

    private static WebcamCaptureAdvice WebcamFlagged() =>
        WebcamCaptureAdvisor.Advise(WebcamOutputLevel.Full1080OrHigher, sixtyFrames: false, prominentInLayout: false);

    private static BrowserSourceAdvice BrowserOk() =>
        BrowserSourceAdvisor.Advise(hasBrowserSources: false, highFpsBrowserSources: false, inactiveSourcesKeptRunning: false);

    private static BrowserSourceAdvice BrowserFlagged() =>
        BrowserSourceAdvisor.Advise(hasBrowserSources: true, highFpsBrowserSources: true, inactiveSourcesKeptRunning: false);

    [Fact]
    public void No_overhead_when_nothing_flagged()
    {
        var r = StreamSourceOverheadReport.Evaluate(CaptureOk(), WebcamOk(), BrowserOk());
        Assert.Equal(StreamSourceOverheadReadiness.NoSourceOverhead, r.Readiness);
        Assert.Equal(0, r.FlaggedSourceCount);
    }

    [Fact]
    public void Capture_flag_takes_priority_and_reuses_its_advice()
    {
        var capture = CaptureFlagged();
        var r = StreamSourceOverheadReport.Evaluate(capture, WebcamFlagged(), BrowserFlagged());
        Assert.Equal(StreamSourceOverheadReadiness.SourcesToTrim, r.Readiness);
        Assert.Equal(3, r.FlaggedSourceCount);
        Assert.Equal(capture.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Webcam_flag_used_when_capture_ok()
    {
        var webcam = WebcamFlagged();
        var r = StreamSourceOverheadReport.Evaluate(CaptureOk(), webcam, BrowserOk());
        Assert.Equal(StreamSourceOverheadReadiness.SourcesToTrim, r.Readiness);
        Assert.Equal(1, r.FlaggedSourceCount);
        Assert.Equal(webcam.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Browser_flag_used_when_capture_and_webcam_ok()
    {
        var browser = BrowserFlagged();
        var r = StreamSourceOverheadReport.Evaluate(CaptureOk(), WebcamOk(), browser);
        Assert.Equal(1, r.FlaggedSourceCount);
        Assert.Equal(browser.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => StreamSourceOverheadReport.Evaluate(null!, WebcamOk(), BrowserOk()));
        Assert.Throws<ArgumentNullException>(() => StreamSourceOverheadReport.Evaluate(CaptureOk(), null!, BrowserOk()));
        Assert.Throws<ArgumentNullException>(() => StreamSourceOverheadReport.Evaluate(CaptureOk(), WebcamOk(), null!));
    }

    [Fact]
    public void Never_promises_fps_on_step_or_summary()
    {
        var captures = new[] { CaptureOk(), CaptureFlagged() };
        var webcams = new[] { WebcamOk(), WebcamFlagged() };
        var browsers = new[] { BrowserOk(), BrowserFlagged() };
        foreach (var c in captures)
            foreach (var w in webcams)
                foreach (var b in browsers)
                {
                    var r = StreamSourceOverheadReport.Evaluate(c, w, b);
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"Étape : « {r.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Résumé : « {r.Summary} »");
                }
    }
}
