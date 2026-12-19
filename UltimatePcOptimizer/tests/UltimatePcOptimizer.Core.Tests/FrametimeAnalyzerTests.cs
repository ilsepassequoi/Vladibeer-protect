using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FrametimeAnalyzerTests
{
    [Fact]
    public void Empty_capture_yields_zeroed_result()
    {
        var stats = FrametimeAnalyzer.Analyze(Array.Empty<double>());

        Assert.Equal(0, stats.Count);
        Assert.Equal(0, stats.AverageFps);
        Assert.Equal(0, stats.OnePercentLowFps);
        Assert.False(stats.IsConclusive());
    }

    [Fact]
    public void Non_positive_frames_are_ignored()
    {
        // Two broken samples (0 and negative) plus two valid 10 ms frames.
        var stats = FrametimeAnalyzer.Analyze(new double[] { 0, -5, 10, 10 });

        Assert.Equal(2, stats.Count);
        Assert.Equal(100.0, stats.AverageFps);
    }

    [Fact]
    public void Steady_capture_gives_matching_fps_and_lows()
    {
        // 1000 frames all at exactly 10 ms → a perfectly steady 100 FPS.
        var frames = Enumerable.Repeat(10.0, 1000).ToList();

        var stats = FrametimeAnalyzer.Analyze(frames);

        Assert.Equal(1000, stats.Count);
        Assert.Equal(10.0, stats.MeanFrametimeMs);
        Assert.Equal(100.0, stats.AverageFps);
        Assert.Equal(100.0, stats.MinFps);
        Assert.Equal(100.0, stats.MaxFps);
        Assert.Equal(100.0, stats.OnePercentLowFps);
        Assert.Equal(100.0, stats.OnePercentLowAverageFps);
        // A flat capture has zero dispersion → conclusive.
        Assert.True(stats.IsConclusive());
    }

    [Fact]
    public void Single_spike_drags_down_the_one_percent_low_not_the_average()
    {
        // 99 fast frames (10 ms = 100 FPS) and one 100 ms stutter (10 FPS).
        var frames = Enumerable.Repeat(10.0, 99).Append(100.0).ToList();

        var stats = FrametimeAnalyzer.Analyze(frames);

        Assert.Equal(100, stats.Count);
        // mean = (99*10 + 100)/100 = 10.9 ms → ~91.7 FPS.
        Assert.Equal(10.9, stats.MeanFrametimeMs);
        Assert.Equal(91.7, stats.AverageFps);
        // The slowest single frame (1% of 100) sets both 1%-low definitions to 10 FPS.
        Assert.Equal(10.0, stats.OnePercentLowFps);
        Assert.Equal(10.0, stats.OnePercentLowAverageFps);
        Assert.Equal(10.0, stats.MinFps);
        Assert.Equal(100.0, stats.MaxFps);
        // 1% low (10) is far below the average (91.7): the spike is visible.
        Assert.True(stats.OnePercentLowFps < stats.AverageFps - 50);
    }

    [Fact]
    public void Erratic_capture_is_reported_as_not_conclusive()
    {
        // Alternating 5 ms and 50 ms frames: huge dispersion → cannot conclude (fiche 03).
        var frames = new List<double>();
        for (int i = 0; i < 1000; i++) frames.Add(i % 2 == 0 ? 5.0 : 50.0);

        var stats = FrametimeAnalyzer.Analyze(frames);

        Assert.Equal(1000, stats.Count);
        Assert.False(stats.IsConclusive());
        Assert.True(stats.FrametimeVariability.CoefficientOfVariation > 0.5);
    }

    [Fact]
    public void Too_few_frames_is_not_conclusive_even_when_steady()
    {
        var frames = Enumerable.Repeat(10.0, 100).ToList(); // steady but short

        var stats = FrametimeAnalyzer.Analyze(frames);

        Assert.False(stats.IsConclusive()); // default requires >= 1000 frames
        Assert.True(stats.IsConclusive(minFrames: 100)); // conclusive once the bar is lowered
    }

    [Fact]
    public void PercentileNearestRank_matches_known_values()
    {
        var asc = new double[] { 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 };

        Assert.Equal(10, FrametimeAnalyzer.PercentileNearestRank(asc, 1));   // rank 1
        Assert.Equal(50, FrametimeAnalyzer.PercentileNearestRank(asc, 50));  // rank 5
        Assert.Equal(100, FrametimeAnalyzer.PercentileNearestRank(asc, 100)); // rank 10
    }
}
