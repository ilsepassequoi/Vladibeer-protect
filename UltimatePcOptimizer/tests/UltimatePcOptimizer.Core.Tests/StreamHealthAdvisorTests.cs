using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamHealthAdvisorTests
{
    private static StreamHealthAssessment Assess(long total, long render, long encode, long network)
        => StreamHealthAdvisor.Assess(new StreamFrameStats(total, render, encode, network));

    [Fact]
    public void No_frames_is_undetermined()
    {
        var a = Assess(0, 0, 0, 0);
        Assert.Equal(StreamHealthBottleneck.Undetermined, a.Bottleneck);
    }

    [Fact]
    public void Clean_stream_is_healthy()
    {
        var a = Assess(100_000, 50, 50, 50); // 0,05 % chacun, sous le seuil
        Assert.Equal(StreamHealthBottleneck.Healthy, a.Bottleneck);
        Assert.Equal(StreamHealthSeverity.None, a.Severity);
    }

    [Fact]
    public void Network_drops_point_to_bitrate_and_connection()
    {
        var a = Assess(10_000, 0, 0, 800); // 8 % réseau
        Assert.Equal(StreamHealthBottleneck.Network, a.Bottleneck);
        Assert.Equal(StreamHealthSeverity.Serious, a.Severity);
        Assert.Equal(8.0, a.NetworkDroppedPercent);
        Assert.Contains("débit", a.Guidance, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Encoding_lag_points_to_hardware_encoder()
    {
        var a = Assess(10_000, 0, 300, 0); // 3 % encodage
        Assert.Equal(StreamHealthBottleneck.Encoding, a.Bottleneck);
        Assert.Equal(StreamHealthSeverity.Warning, a.Severity);
        Assert.Contains("NVENC", a.Guidance, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Rendering_lag_points_to_gpu()
    {
        var a = Assess(10_000, 250, 0, 0); // 2,5 % rendu
        Assert.Equal(StreamHealthBottleneck.Rendering, a.Bottleneck);
        Assert.Equal(StreamHealthSeverity.Warning, a.Severity);
        Assert.Contains("GPU", a.Guidance, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Several_bottlenecks_report_multiple_with_worst_severity()
    {
        var a = Assess(10_000, 200, 700, 0); // rendu 2 % (warning) + encodage 7 % (serious)
        Assert.Equal(StreamHealthBottleneck.Multiple, a.Bottleneck);
        Assert.Equal(StreamHealthSeverity.Serious, a.Severity);
    }

    [Fact]
    public void Just_under_threshold_stays_healthy()
    {
        var a = Assess(10_000, 99, 99, 99); // 0,99 % chacun < 1 %
        Assert.Equal(StreamHealthBottleneck.Healthy, a.Bottleneck);
    }

    [Fact]
    public void At_one_percent_exactly_is_flagged()
    {
        var a = Assess(10_000, 0, 0, 100); // 1,00 % réseau
        Assert.Equal(StreamHealthBottleneck.Network, a.Bottleneck);
        Assert.Equal(StreamHealthSeverity.Warning, a.Severity);
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(10_000, 800, 0, 0)]
    [InlineData(10_000, 0, 300, 0)]
    [InlineData(10_000, 0, 0, 800)]
    [InlineData(10_000, 200, 700, 300)]
    public void Never_promises_fps(long total, long render, long encode, long network)
    {
        var a = Assess(total, render, encode, network);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Percentages_are_reported_rounded()
    {
        var a = Assess(30_000, 100, 0, 0); // 0,333... % → 0,33
        Assert.Equal(0.33, a.RenderLaggedPercent);
    }

    [Fact]
    public void Null_stats_throws()
        => Assert.Throws<ArgumentNullException>(() => StreamHealthAdvisor.Assess(null!));
}
