using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FrametimeComparerTests
{
    private static FrametimeStats Steady(double frametimeMs, int count = 1000) =>
        FrametimeAnalyzer.Analyze(Enumerable.Repeat(frametimeMs, count).ToList());

    private static FrametimeStats Jittery(double lowMs, double highMs, int count = 1000)
    {
        var frames = new List<double>(count);
        for (int i = 0; i < count; i++) frames.Add(i % 2 == 0 ? lowMs : highMs);
        return FrametimeAnalyzer.Analyze(frames);
    }

    [Fact]
    public void Short_capture_cannot_conclude()
    {
        var before = Steady(10.0, count: 100); // below the 1000-frame bar
        var after = Steady(9.0, count: 1000);

        var result = FrametimeComparer.Compare(before, after);

        Assert.Equal(FrametimeVerdict.NotEnoughData, result.Verdict);
    }

    [Fact]
    public void Clear_drop_in_frametime_is_an_improvement()
    {
        var before = Steady(10.0); // 100 FPS
        var after = Steady(9.0);   // ~111 FPS

        var result = FrametimeComparer.Compare(before, after);

        Assert.Equal(FrametimeVerdict.Improved, result.Verdict);
        Assert.True(result.AverageFpsDelta > 0);
        Assert.Contains("Gain réel", result.Explanation);
    }

    [Fact]
    public void Clear_rise_in_frametime_is_a_regression()
    {
        var before = Steady(9.0);
        var after = Steady(10.0);

        var result = FrametimeComparer.Compare(before, after);

        Assert.Equal(FrametimeVerdict.Regressed, result.Verdict);
        Assert.True(result.AverageFpsDelta < 0);
        Assert.Contains("Recul réel", result.Explanation);
    }

    [Fact]
    public void Identical_captures_are_inconclusive()
    {
        var before = Jittery(9.0, 11.0); // mean 10 ms, with real dispersion
        var after = Jittery(9.0, 11.0);

        var result = FrametimeComparer.Compare(before, after);

        Assert.Equal(FrametimeVerdict.Inconclusive, result.Verdict);
        Assert.Equal(0, result.AverageFpsDelta);
        Assert.Contains("marge de variabilité", result.Explanation);
    }

    [Fact]
    public void Tiny_shift_inside_the_noise_band_is_not_claimed_as_a_gain()
    {
        // Two noisy captures whose means differ by a hair (10.00 vs 10.02 ms) —
        // far smaller than the measurement spread, so no gain may be asserted.
        var before = Jittery(8.0, 12.0);    // mean 10.00 ms, stddev 2 ms
        var after = Jittery(8.02, 12.02);   // mean 10.02 ms, same spread

        var result = FrametimeComparer.Compare(before, after);

        Assert.Equal(FrametimeVerdict.Inconclusive, result.Verdict);
    }

    [Fact]
    public void Deltas_are_reported_even_when_inconclusive()
    {
        var before = Jittery(8.0, 12.0);
        var after = Jittery(8.0, 12.0);

        var result = FrametimeComparer.Compare(before, after);

        // Verdict withholds a claim, but the raw deltas are still exposed for display.
        Assert.Equal(FrametimeVerdict.Inconclusive, result.Verdict);
        Assert.Equal(before.AverageFps, after.AverageFps);
    }

    [Fact]
    public void StandardError_shrinks_with_more_samples()
    {
        var few = MeasurementStats.From(new double[] { 8, 12 });            // n=2
        var many = MeasurementStats.From(Enumerable.Range(0, 1000)
            .Select(i => i % 2 == 0 ? 8.0 : 12.0).ToList());                // n=1000, same spread

        double semFew = FrametimeComparer.StandardError(few);
        double semMany = FrametimeComparer.StandardError(many);

        Assert.True(semMany < semFew);
    }
}
