using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CaptureComparabilityGateTests
{
    private static CaptureProfile P(string? app, int frames, int dropped = 0)
        => new(app, frames, dropped);

    [Fact]
    public void Same_app_adequate_clean_captures_are_comparable()
    {
        var r = CaptureComparabilityGate.Evaluate(P("game.exe", 5000), P("game.exe", 5200));
        Assert.Equal(CaptureComparability.Comparable, r.Verdict);
        Assert.Empty(r.Blockers);
        Assert.Empty(r.Caveats);
    }

    [Fact]
    public void Different_applications_are_not_comparable()
    {
        var r = CaptureComparabilityGate.Evaluate(P("fortnite.exe", 5000), P("valorant.exe", 5000));
        Assert.Equal(CaptureComparability.NotComparable, r.Verdict);
        Assert.Contains(r.Blockers, b => b.Contains("Applications différentes"));
    }

    [Fact]
    public void Application_match_ignores_case_and_whitespace()
    {
        var r = CaptureComparabilityGate.Evaluate(P("Game.exe", 5000), P("  game.exe ", 5000));
        Assert.Equal(CaptureComparability.Comparable, r.Verdict);
    }

    [Fact]
    public void A_capture_below_the_minimum_blocks()
    {
        var r = CaptureComparabilityGate.Evaluate(P("game.exe", 500), P("game.exe", 5000));
        Assert.Equal(CaptureComparability.NotComparable, r.Verdict);
        Assert.Contains(r.Blockers, b => b.Contains("avant") && b.Contains("trop courte"));
    }

    [Fact]
    public void Heavy_dropped_frames_block_the_comparison()
    {
        // 500 perdues sur 5000+500 = ~9 % > 5 %.
        var r = CaptureComparabilityGate.Evaluate(P("game.exe", 5000, dropped: 500), P("game.exe", 5000));
        Assert.Equal(CaptureComparability.NotComparable, r.Verdict);
        Assert.Contains(r.Blockers, b => b.Contains("Trop d'images perdues"));
    }

    [Fact]
    public void Moderate_dropped_frames_are_a_caveat_not_a_blocker()
    {
        // ~3 % : entre 2 % et 5 %.
        var r = CaptureComparabilityGate.Evaluate(P("game.exe", 5000, dropped: 155), P("game.exe", 5000));
        Assert.Equal(CaptureComparability.ComparableWithCaveats, r.Verdict);
        Assert.Contains(r.Caveats, c => c.Contains("Images perdues notables"));
        Assert.Empty(r.Blockers);
    }

    [Fact]
    public void Unknown_application_is_a_caveat()
    {
        var r = CaptureComparabilityGate.Evaluate(P(null, 5000), P("game.exe", 5000));
        Assert.Equal(CaptureComparability.ComparableWithCaveats, r.Verdict);
        Assert.Contains(r.Caveats, c => c.Contains("Application non identifiée"));
    }

    [Fact]
    public void Large_size_imbalance_is_a_caveat()
    {
        var r = CaptureComparabilityGate.Evaluate(P("game.exe", 1000), P("game.exe", 60000));
        Assert.Equal(CaptureComparability.ComparableWithCaveats, r.Verdict);
        Assert.Contains(r.Caveats, c => c.Contains("déséquilibrées"));
    }

    [Fact]
    public void Builds_a_profile_from_a_presentmon_capture()
    {
        var capture = new PresentMonCapture(
            FrametimesMs: Enumerable.Repeat(8.0, 3000).ToList(),
            DroppedFrames: 10,
            Application: "game.exe",
            MalformedRows: 0,
            FrametimeColumnFound: true);

        var profile = CaptureProfile.From(capture);
        Assert.Equal("game.exe", profile.Application);
        Assert.Equal(3000, profile.FrameCount);
        Assert.Equal(10, profile.DroppedFrames);
    }

    [Fact]
    public void Negative_counts_throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CaptureComparabilityGate.Evaluate(P("g", -1), P("g", 5000)));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CaptureComparabilityGate.Evaluate(P("g", 5000), P("g", 5000, dropped: -1)));
    }

    [Fact]
    public void Null_profiles_throw()
    {
        Assert.Throws<ArgumentNullException>(
            () => CaptureComparabilityGate.Evaluate((CaptureProfile)null!, P("g", 5000)));
        Assert.Throws<ArgumentNullException>(
            () => CaptureComparabilityGate.Evaluate((PresentMonCapture)null!, null!));
    }
}
