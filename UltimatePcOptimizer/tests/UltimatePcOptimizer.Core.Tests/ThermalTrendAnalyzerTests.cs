using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ThermalTrendAnalyzerTests
{
    private static IEnumerable<TemperatureSample> Series(params double[] temps)
    {
        var t0 = DateTimeOffset.UnixEpoch;
        return temps.Select((c, i) => new TemperatureSample(t0.AddSeconds(i), c));
    }

    [Fact]
    public void Too_few_samples_is_insufficient()
    {
        var s = ThermalTrendAnalyzer.Analyze(Series(60, 61, 62, 63), 90);
        Assert.Equal(ThermalTrend.InsufficientData, s.Trend);
        Assert.Equal(4, s.Samples);
    }

    [Fact]
    public void Steady_cool_window_is_stable()
    {
        var s = ThermalTrendAnalyzer.Analyze(Series(60, 61, 62, 61, 60), 90);
        Assert.Equal(ThermalTrend.StableCool, s.Trend);
        Assert.Equal(0, s.HotSamples);
        Assert.Equal(0, s.ThrottlingSamples);
    }

    [Fact]
    public void Sustained_throttling_is_flagged()
    {
        // 3 mesures sur 6 au throttling → ratio 0,5 ≥ 0,2.
        var s = ThermalTrendAnalyzer.Analyze(Series(70, 90, 91, 92, 70, 71), 90);
        Assert.Equal(ThermalTrend.Throttling, s.Trend);
        Assert.Equal(3, s.ThrottlingSamples);
    }

    [Fact]
    public void Brief_throttle_spike_is_only_occasional()
    {
        // 1 mesure sur 8 au throttling → ratio 0,125 < 0,2 ; le reste froid.
        var s = ThermalTrendAnalyzer.Analyze(Series(60, 61, 95, 60, 62, 61, 60, 61), 90);
        Assert.Equal(ThermalTrend.OccasionalSpikes, s.Trend);
        Assert.Equal(1, s.ThrottlingSamples);
    }

    [Fact]
    public void Many_hot_samples_are_sustained_hot()
    {
        // throttle 90, marge chaude 5 °C → chaud si T ∈ [85,90[ ; 3 sur 6 → 0,5 ≥ 0,2.
        var s = ThermalTrendAnalyzer.Analyze(Series(86, 87, 88, 70, 71, 72), 90);
        Assert.Equal(ThermalTrend.SustainedHot, s.Trend);
        Assert.True(s.HotSamples >= 3);
        Assert.Equal(0, s.ThrottlingSamples);
    }

    [Fact]
    public void Rising_trend_with_any_hot_sample_is_sustained_hot()
    {
        // throttle 88 ; chaud si T ≥ 83. 1 seul chaud (84), mais forte hausse 1ʳᵉ→2ᵉ moitié.
        var s = ThermalTrendAnalyzer.Analyze(Series(60, 61, 62, 80, 82, 84), 88);
        Assert.True(s.Rising);
        Assert.Equal(ThermalTrend.SustainedHot, s.Trend);
    }

    [Fact]
    public void A_single_hot_sample_without_rise_is_occasional()
    {
        var s = ThermalTrendAnalyzer.Analyze(Series(60, 86, 61, 62, 60, 61), 90);
        Assert.Equal(ThermalTrend.OccasionalSpikes, s.Trend);
        Assert.False(s.Rising);
    }

    [Fact]
    public void Reports_median_peak_and_min_headroom()
    {
        var s = ThermalTrendAnalyzer.Analyze(Series(70, 72, 74, 76, 78), 100);
        Assert.Equal(74, s.MedianTempC);
        Assert.Equal(78, s.PeakTempC);
        Assert.Equal(22, s.MinHeadroomC); // 100 - 78
    }

    [Theory]
    [InlineData(90)]
    [InlineData(88)]
    public void Never_promises_fps(double throttle)
    {
        foreach (var s in new[]
        {
            ThermalTrendAnalyzer.Analyze(Series(60, 61, 62, 61, 60), throttle),
            ThermalTrendAnalyzer.Analyze(Series(86, 87, 88, 89, 90, 91), throttle),
        })
            Assert.False(FpsClaimDetector.ContainsClaim(s.Note), s.Note);
    }

    [Fact]
    public void Invalid_throttle_throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => ThermalTrendAnalyzer.Analyze(Series(60, 61, 62, 63, 64), 0));

    [Fact]
    public void Non_finite_sample_throws()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => ThermalTrendAnalyzer.Analyze(Series(60, 61, double.NaN, 63, 64), 90));

    [Fact]
    public void Null_samples_throw()
        => Assert.Throws<ArgumentNullException>(() => ThermalTrendAnalyzer.Analyze(null!, 90));
}
