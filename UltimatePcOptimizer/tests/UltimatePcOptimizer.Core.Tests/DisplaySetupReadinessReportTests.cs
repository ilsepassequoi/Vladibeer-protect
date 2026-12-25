using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DisplaySetupReadinessReportTests
{
    // Bilans réels là où c'est simple ; records construits directement pour le cas « à la limite »
    // afin de découpler ce test des seuils internes du conseiller de lien.
    private static ColorRangeAdvice Color(ColorOutputRange range, bool tv)
        => ColorRangeAdvisor.Assess(range, tv);

    private static DisplayLinkAssessment LinkSufficient()
        => DisplayLinkBandwidthAdvisor.Assess(1920, 1080, 60, DisplayLinkStandard.DisplayPort14);

    private static DisplayLinkAssessment LinkInsufficient()
        => DisplayLinkBandwidthAdvisor.Assess(3840, 2160, 144, DisplayLinkStandard.Hdmi20);

    private static DisplayLinkAssessment LinkMarginal()
        => new(DisplayLinkVerdict.Marginal, 0, 0, false, "À la limite du lien.");

    [Fact]
    public void All_correct_is_ready()
    {
        var r = DisplaySetupReadinessReport.Evaluate(
            Color(ColorOutputRange.Full, tv: false), LinkSufficient());
        Assert.Equal(DisplaySetupReadiness.Ready, r.Readiness);
        Assert.Contains("Rien d'essentiel", r.PrimaryStep);
    }

    [Fact]
    public void Tv_limited_range_does_not_count_as_a_defect()
    {
        var r = DisplaySetupReadinessReport.Evaluate(
            Color(ColorOutputRange.Limited, tv: true), LinkSufficient());
        Assert.Equal(ColorRangeVerdict.LimitedOnTelevision, r.ColorRangeVerdict);
        Assert.Equal(DisplaySetupReadiness.Ready, r.Readiness);
    }

    [Fact]
    public void Limited_range_on_monitor_needs_fix_and_drives_the_step()
    {
        var color = Color(ColorOutputRange.Limited, tv: false);
        var r = DisplaySetupReadinessReport.Evaluate(color, LinkSufficient());
        Assert.Equal(DisplaySetupReadiness.NeedsFix, r.Readiness);
        Assert.Equal(ColorRangeVerdict.LimitedOnMonitor, r.ColorRangeVerdict);
        Assert.Equal(color.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Insufficient_link_needs_fix_and_drives_the_step()
    {
        var link = LinkInsufficient();
        var r = DisplaySetupReadinessReport.Evaluate(Color(ColorOutputRange.Full, false), link);
        Assert.Equal(DisplaySetupReadiness.NeedsFix, r.Readiness);
        Assert.Equal(DisplayLinkVerdict.Insufficient, r.LinkVerdict);
        Assert.Equal(link.Advice, r.PrimaryStep);
    }

    [Fact]
    public void When_both_rank_two_the_insufficient_link_step_wins()
    {
        var color = Color(ColorOutputRange.Limited, tv: false); // LimitedOnMonitor (rank 2)
        var link = LinkInsufficient();                          // Insufficient (rank 2)
        var r = DisplaySetupReadinessReport.Evaluate(color, link);
        Assert.Equal(DisplaySetupReadiness.NeedsFix, r.Readiness);
        Assert.Equal(link.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Marginal_link_only_is_a_usable_cleanup()
    {
        var link = LinkMarginal();
        var r = DisplaySetupReadinessReport.Evaluate(Color(ColorOutputRange.Full, false), link);
        Assert.Equal(DisplaySetupReadiness.Usable, r.Readiness);
        Assert.Equal(link.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Unknown_subaxes_do_not_penalize_readiness()
    {
        var r = DisplaySetupReadinessReport.Evaluate(
            Color(ColorOutputRange.Unknown, false),
            DisplayLinkBandwidthAdvisor.Assess(0, 0, 0, DisplayLinkStandard.Unknown));
        Assert.Equal(ColorRangeVerdict.Unknown, r.ColorRangeVerdict);
        Assert.Equal(DisplayLinkVerdict.Unknown, r.LinkVerdict);
        Assert.Equal(DisplaySetupReadiness.Ready, r.Readiness);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        var color = Color(ColorOutputRange.Full, false);
        var link = LinkSufficient();
        Assert.Throws<ArgumentNullException>(() => DisplaySetupReadinessReport.Evaluate(null!, link));
        Assert.Throws<ArgumentNullException>(() => DisplaySetupReadinessReport.Evaluate(color, null!));
    }

    [Fact]
    public void Never_promises_fps_across_a_representative_matrix()
    {
        var colors = new[]
        {
            Color(ColorOutputRange.Full, false),
            Color(ColorOutputRange.Limited, false),
            Color(ColorOutputRange.Limited, true),
            Color(ColorOutputRange.Unknown, false)
        };
        var links = new[]
        {
            LinkSufficient(), LinkMarginal(), LinkInsufficient(),
            DisplayLinkBandwidthAdvisor.Assess(0, 0, 0, DisplayLinkStandard.Unknown)
        };
        foreach (var c in colors)
            foreach (var l in links)
            {
                var r = DisplaySetupReadinessReport.Evaluate(c, l);
                Assert.False(string.IsNullOrWhiteSpace(r.PrimaryStep));
                Assert.False(string.IsNullOrWhiteSpace(r.Summary));
                Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"FPS : « {r.PrimaryStep} »");
                Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"FPS : « {r.Summary} »");
            }
    }
}
