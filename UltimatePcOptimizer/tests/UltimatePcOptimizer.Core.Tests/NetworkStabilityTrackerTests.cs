using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NetworkStabilityTrackerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static LatencySample S(int seconds, double ms, bool timedOut = false) =>
        new(T0.AddSeconds(seconds), ms, timedOut);

    [Fact]
    public void Too_few_samples_is_insufficient_data()
    {
        var s = NetworkStabilityTracker.Analyze(new[] { S(0, 20), S(1, 21), S(2, 20) });
        Assert.Equal(NetworkStability.InsufficientData, s.Verdict);
    }

    [Fact]
    public void Steady_low_latency_is_stable()
    {
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(0, 20), S(1, 21), S(2, 19), S(3, 20), S(4, 22), S(5, 21),
        });
        Assert.Equal(NetworkStability.Stable, s.Verdict);
        Assert.Equal(0, s.SpikeCount);
        Assert.Equal(0, s.TimeoutCount);
    }

    [Fact]
    public void Single_spike_is_intermittent_not_degrading()
    {
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(0, 20), S(1, 20), S(2, 20), S(3, 200), S(4, 20), S(5, 20),
        });
        Assert.Equal(NetworkStability.Intermittent, s.Verdict);
        Assert.Equal(1, s.SpikeCount);
    }

    [Fact]
    public void Occasional_timeout_is_intermittent()
    {
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(0, 20), S(1, 21), S(2, 20), S(3, 0, timedOut: true),
            S(4, 20), S(5, 21), S(6, 20), S(7, 22), S(8, 20), S(9, 21),
            S(10, 20), S(11, 22), S(12, 20), S(13, 21), S(14, 20), S(15, 22),
            S(16, 20), S(17, 21), S(18, 20), S(19, 22), S(20, 20), S(21, 21),
            S(22, 20), S(23, 22),
        });
        // 1 timeout of 24 samples ≈ 4.2% — clearly under the 5% high-loss edge.
        Assert.True(s.LossPercent < NetworkStabilityTracker.HighLossPercent);
        Assert.Equal(NetworkStability.Intermittent, s.Verdict);
    }

    [Fact]
    public void High_loss_rate_is_degrading()
    {
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(0, 20), S(1, 0, timedOut: true), S(2, 20), S(3, 0, timedOut: true),
            S(4, 20), S(5, 0, timedOut: true),
        });
        Assert.True(s.LossPercent >= NetworkStabilityTracker.HighLossPercent);
        Assert.Equal(NetworkStability.Degrading, s.Verdict);
    }

    [Fact]
    public void Sustained_upward_trend_is_degrading()
    {
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(0, 20), S(1, 22), S(2, 21), S(3, 85), S(4, 90), S(5, 88),
        });
        Assert.Equal(NetworkStability.Degrading, s.Verdict);
    }

    [Fact]
    public void All_timeouts_is_degrading_with_full_loss()
    {
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(0, 0, true), S(1, 0, true), S(2, 0, true), S(3, 0, true), S(4, 0, true),
        });
        Assert.Equal(NetworkStability.Degrading, s.Verdict);
        Assert.Equal(100, s.LossPercent, 6);
        Assert.Equal(0, s.AverageMs);
    }

    [Fact]
    public void Average_ignores_timed_out_samples()
    {
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(0, 10), S(1, 20), S(2, 30), S(3, 0, timedOut: true), S(4, 40),
        });
        Assert.Equal(25, s.AverageMs, 6);   // (10+20+30+40)/4, timeout excluded
    }

    [Fact]
    public void Loss_percent_is_timeouts_over_samples()
    {
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(0, 20), S(1, 20), S(2, 0, timedOut: true), S(3, 20), S(4, 20),
        });
        Assert.Equal(20, s.LossPercent, 6);  // 1 of 5
    }

    [Fact]
    public void Max_is_highest_replying_sample()
    {
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(0, 20), S(1, 55), S(2, 20), S(3, 20), S(4, 20),
        });
        Assert.Equal(55, s.MaxMs, 6);
    }

    [Fact]
    public void Trend_is_detected_regardless_of_input_order()
    {
        // Same data as the upward-trend test, shuffled: sorting by time must restore it.
        var s = NetworkStabilityTracker.Analyze(new[]
        {
            S(5, 88), S(0, 20), S(4, 90), S(2, 21), S(3, 85), S(1, 22),
        });
        Assert.Equal(NetworkStability.Degrading, s.Verdict);
    }

    [Fact]
    public void Null_samples_throws()
    {
        Assert.Throws<ArgumentNullException>(() => NetworkStabilityTracker.Analyze(null!));
    }
}
