using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ConnectionQualityGraderTests
{
    [Theory]
    [InlineData(20, ConnectionQuality.Excellent)]
    [InlineData(40, ConnectionQuality.Good)]   // == excellent edge → Good
    [InlineData(79, ConnectionQuality.Good)]
    [InlineData(80, ConnectionQuality.Fair)]   // == finding threshold → Fair
    [InlineData(150, ConnectionQuality.Poor)]
    public void Latency_grade_boundaries(double avg, ConnectionQuality expected)
        => Assert.Equal(expected, ConnectionQualityGrader.GradeLatency(avg));

    [Theory]
    [InlineData(2, ConnectionQuality.Excellent)]
    [InlineData(7, ConnectionQuality.Good)]
    [InlineData(12, ConnectionQuality.Fair)]
    [InlineData(15, ConnectionQuality.Poor)]   // == finding threshold → Poor
    public void Jitter_grade_boundaries(double jitter, ConnectionQuality expected)
        => Assert.Equal(expected, ConnectionQualityGrader.GradeJitter(jitter));

    [Theory]
    [InlineData(0, ConnectionQuality.Excellent)]
    [InlineData(0.5, ConnectionQuality.Good)]
    [InlineData(1.5, ConnectionQuality.Fair)]
    [InlineData(2, ConnectionQuality.Poor)]    // == finding threshold → Poor
    public void Loss_grade_boundaries(double loss, ConnectionQuality expected)
        => Assert.Equal(expected, ConnectionQualityGrader.GradeLoss(loss));

    [Fact]
    public void Excellent_when_all_three_are_good()
    {
        var r = ConnectionQualityGrader.Grade(avgMs: 20, jitterMs: 2, lossPercent: 0);
        Assert.Equal(ConnectionQuality.Excellent, r.Overall);
        Assert.Contains("Excellente", r.Summary);
    }

    [Fact]
    public void Packet_loss_sinks_an_otherwise_perfect_connection()
    {
        var r = ConnectionQualityGrader.Grade(avgMs: 15, jitterMs: 1, lossPercent: 5);
        Assert.Equal(ConnectionQuality.Poor, r.Overall);
        Assert.Equal(ConnectionQuality.Excellent, r.Latency);
        Assert.Contains("pertes de paquets", r.Summary);
    }

    [Fact]
    public void Overall_is_the_worst_dimension()
    {
        // latency Good, jitter Fair, loss Excellent → overall Fair, factor = jitter.
        var r = ConnectionQualityGrader.Grade(avgMs: 60, jitterMs: 12, lossPercent: 0);
        Assert.Equal(ConnectionQuality.Fair, r.Overall);
        Assert.Contains("gigue", r.Summary);
    }

    [Fact]
    public void High_latency_alone_governs_the_verdict()
    {
        var r = ConnectionQualityGrader.Grade(avgMs: 150, jitterMs: 2, lossPercent: 0);
        Assert.Equal(ConnectionQuality.Poor, r.Overall);
        Assert.Contains("latence", r.Summary);
    }

    [Fact]
    public void PingResult_overload_matches_the_scalar_overload()
    {
        var ping = new PingResult("1.1.1.1", Sent: 10, Received: 10,
            RttsMs: new double[] { 20, 21, 20, 22, 21, 20, 21, 20, 22, 21 });

        var viaPing = ConnectionQualityGrader.Grade(ping);
        var viaScalars = ConnectionQualityGrader.Grade(ping.AverageMs, ping.JitterMs, ping.LossPercent);

        Assert.Equal(viaScalars.Overall, viaPing.Overall);
        Assert.Equal(viaScalars.Summary, viaPing.Summary);
    }
}
