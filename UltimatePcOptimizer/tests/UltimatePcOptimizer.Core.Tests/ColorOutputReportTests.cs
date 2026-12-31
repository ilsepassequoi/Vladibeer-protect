using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ColorOutputReportTests
{
    private static ColorRangeAdvice Range(bool change) =>
        ColorRangeAdvisor.Assess(
            change ? ColorOutputRange.Limited : ColorOutputRange.Full, displayIsTelevision: false);

    private static ChromaSubsamplingAdvice Chroma(ChromaFormat format) =>
        ChromaSubsamplingAdvisor.Advise(format);

    private static ColorBitDepthAdvice Depth(int bits, bool hdr) =>
        ColorBitDepthAdvisor.Advise(bits, hdr);

    [Fact]
    public void All_correct_is_ready()
    {
        var r = ColorOutputReport.Evaluate(Range(change: false), Chroma(ChromaFormat.Full444), Depth(8, false));
        Assert.Equal(ColorOutputReadiness.Correct, r.Readiness);
    }

    [Fact]
    public void Any_suggested_change_means_action_would_improve()
    {
        var r = ColorOutputReport.Evaluate(Range(change: false), Chroma(ChromaFormat.Reduced420), Depth(8, false));
        Assert.Equal(ColorOutputReadiness.ActionWouldImprove, r.Readiness);
    }

    [Fact]
    public void Range_takes_priority_for_the_primary_step()
    {
        var range = Range(change: true);
        var r = ColorOutputReport.Evaluate(range, Chroma(ChromaFormat.Reduced420), Depth(8, true));
        Assert.Equal(range.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Chroma_is_primary_when_range_is_clean()
    {
        var chroma = Chroma(ChromaFormat.Reduced422);
        var r = ColorOutputReport.Evaluate(Range(change: false), chroma, Depth(8, true));
        Assert.Equal(chroma.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Depth_is_primary_when_range_and_chroma_are_clean()
    {
        var depth = Depth(8, hdr: true); // 8 bits + HDR -> ChangeSuggested
        var r = ColorOutputReport.Evaluate(Range(change: false), Chroma(ChromaFormat.Full444), depth);
        Assert.Equal(depth.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Primary_step_anchors_on_range_when_nothing_to_change()
    {
        var range = Range(change: false);
        var r = ColorOutputReport.Evaluate(range, Chroma(ChromaFormat.Full444), Depth(10, true));
        Assert.Equal(range.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            ColorOutputReport.Evaluate(null!, Chroma(ChromaFormat.Full444), Depth(8, false)));
        Assert.Throws<ArgumentNullException>(() =>
            ColorOutputReport.Evaluate(Range(false), null!, Depth(8, false)));
        Assert.Throws<ArgumentNullException>(() =>
            ColorOutputReport.Evaluate(Range(false), Chroma(ChromaFormat.Full444), null!));
    }

    [Fact]
    public void Summary_lists_the_three_dimensions()
    {
        var r = ColorOutputReport.Evaluate(Range(false), Chroma(ChromaFormat.Full444), Depth(8, false));
        Assert.Contains("Plage", r.Summary);
        Assert.Contains("Chroma", r.Summary);
        Assert.Contains("Profondeur", r.Summary);
    }

    [Fact]
    public void Never_promises_fps_across_a_sweep()
    {
        foreach (var rangeChange in new[] { true, false })
            foreach (var format in new[] { ChromaFormat.Full444, ChromaFormat.Reduced422, ChromaFormat.Reduced420 })
                foreach (var bits in new[] { 8, 10 })
                    foreach (var hdr in new[] { true, false })
                    {
                        var r = ColorOutputReport.Evaluate(Range(rangeChange), Chroma(format), Depth(bits, hdr));
                        Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep));
                        Assert.False(FpsClaimDetector.ContainsClaim(r.Summary));
                    }
    }
}
