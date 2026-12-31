using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StutterAnalyzerTests
{
    // n frames at baseMs, then `spikes` frames at spikeMs.
    private static List<double> Build(int baseline, double baseMs, int spikes, double spikeMs)
    {
        var list = new List<double>(Enumerable.Repeat(baseMs, baseline));
        list.AddRange(Enumerable.Repeat(spikeMs, spikes));
        return list;
    }

    [Fact]
    public void Steady_capture_is_smooth()
    {
        var r = StutterAnalyzer.Analyze(Enumerable.Repeat(10.0, 1000).ToList());
        Assert.Equal(StutterVerdict.Smooth, r.Verdict);
        Assert.Equal(0, r.SpikeCount);
        Assert.Equal(10.0, r.MedianFrametimeMs);
        Assert.Equal(20.0, r.SpikeThresholdMs); // median * 2
    }

    [Fact]
    public void One_spike_in_a_thousand_is_still_smooth_at_the_boundary()
    {
        var r = StutterAnalyzer.Analyze(Build(999, 10.0, 1, 50.0));
        Assert.Equal(1, r.SpikeCount);
        Assert.Equal(0.001, r.SpikeRatio, 6);
        Assert.Equal(StutterVerdict.Smooth, r.Verdict);
        Assert.Equal(50.0, r.WorstFrametimeMs);
    }

    [Fact]
    public void A_handful_of_spikes_is_occasional()
    {
        var r = StutterAnalyzer.Analyze(Build(995, 10.0, 5, 40.0));
        Assert.Equal(5, r.SpikeCount);
        Assert.Equal(0.005, r.SpikeRatio, 6);
        Assert.Equal(StutterVerdict.Occasional, r.Verdict);
    }

    [Fact]
    public void Many_spikes_are_frequent()
    {
        var r = StutterAnalyzer.Analyze(Build(950, 10.0, 50, 40.0));
        Assert.Equal(50, r.SpikeCount);
        Assert.Equal(0.05, r.SpikeRatio, 6);
        Assert.Equal(StutterVerdict.Frequent, r.Verdict);
    }

    [Fact]
    public void A_frame_exactly_at_the_threshold_is_not_a_spike()
    {
        // median 10 -> threshold 20; frames at exactly 20 must not count.
        var list = Build(999, 10.0, 1, 20.0);
        var r = StutterAnalyzer.Analyze(list);
        Assert.Equal(0, r.SpikeCount);
    }

    [Fact]
    public void Too_few_frames_is_insufficient()
    {
        var r = StutterAnalyzer.Analyze(Enumerable.Repeat(10.0, 50).ToList(), minFrames: 100);
        Assert.Equal(StutterVerdict.Insufficient, r.Verdict);
        Assert.Equal(50, r.Count);
    }

    [Fact]
    public void Empty_is_insufficient_with_zero_count()
    {
        var r = StutterAnalyzer.Analyze(Array.Empty<double>());
        Assert.Equal(StutterVerdict.Insufficient, r.Verdict);
        Assert.Equal(0, r.Count);
    }

    [Fact]
    public void Invalid_frames_are_ignored()
    {
        var list = new List<double> { 10, 10, -5, 0, double.NaN, double.PositiveInfinity, 10 };
        var r = StutterAnalyzer.Analyze(list, minFrames: 1);
        Assert.Equal(3, r.Count); // only the three 10s
        Assert.Equal(10.0, r.MedianFrametimeMs);
    }

    [Fact]
    public void Median_of_even_count_averages_the_two_middle_values()
    {
        // 10,10,20,20 -> median (10+20)/2 = 15
        var r = StutterAnalyzer.Analyze(new List<double> { 20, 10, 20, 10 }, minFrames: 1);
        Assert.Equal(15.0, r.MedianFrametimeMs);
    }

    [Fact]
    public void Spike_factor_must_exceed_one()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => StutterAnalyzer.Analyze(new List<double> { 10, 10 }, spikeFactor: 1.0));

    [Fact]
    public void Null_input_throws()
        => Assert.Throws<ArgumentNullException>(() => StutterAnalyzer.Analyze(null!));
}
