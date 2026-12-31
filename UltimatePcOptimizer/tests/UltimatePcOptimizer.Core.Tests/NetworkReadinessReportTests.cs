using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NetworkReadinessReportTests
{
    private static ConnectionQualityResult Quality(
        ConnectionQuality overall, ConnectionQuality latency, ConnectionQuality jitter, ConnectionQuality loss)
        => new(overall, latency, jitter, loss, "test");

    private static BufferbloatResult Bufferbloat(BufferbloatGrade grade)
        => new(20, 20, 0, grade);

    [Fact]
    public void All_green_is_ready_with_no_essential_step()
    {
        var r = NetworkReadinessReport.Evaluate(
            Quality(ConnectionQuality.Excellent, ConnectionQuality.Excellent, ConnectionQuality.Excellent, ConnectionQuality.Excellent),
            Bufferbloat(BufferbloatGrade.A), UsageScenario.General);
        Assert.Equal(NetworkReadiness.Ready, r.Readiness);
        Assert.Contains("Rien d'essentiel", r.PrimaryStep);
    }

    [Fact]
    public void Worst_axis_dominates_bufferbloat_sinks_a_great_ping()
    {
        var r = NetworkReadinessReport.Evaluate(
            Quality(ConnectionQuality.Excellent, ConnectionQuality.Excellent, ConnectionQuality.Excellent, ConnectionQuality.Excellent),
            Bufferbloat(BufferbloatGrade.F), UsageScenario.Competitive);
        Assert.Equal(NetworkReadiness.NotReady, r.Readiness);
        Assert.Contains("bufferbloat", r.PrimaryStep, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Poor_quality_with_good_bufferbloat_points_at_quality()
    {
        var r = NetworkReadinessReport.Evaluate(
            Quality(ConnectionQuality.Poor, ConnectionQuality.Poor, ConnectionQuality.Good, ConnectionQuality.Good),
            Bufferbloat(BufferbloatGrade.A), UsageScenario.General);
        Assert.Equal(NetworkReadiness.NotReady, r.Readiness);
        Assert.Contains("Latence élevée", r.PrimaryStep);
    }

    [Fact]
    public void Tie_prefers_bufferbloat_for_competitive_quality_otherwise()
    {
        var fairC = (
            Quality(ConnectionQuality.Fair, ConnectionQuality.Fair, ConnectionQuality.Good, ConnectionQuality.Good),
            Bufferbloat(BufferbloatGrade.C));

        var competitive = NetworkReadinessReport.Evaluate(fairC.Item1, fairC.Item2, UsageScenario.Competitive);
        Assert.Contains("bufferbloat", competitive.PrimaryStep, StringComparison.OrdinalIgnoreCase);

        var general = NetworkReadinessReport.Evaluate(fairC.Item1, fairC.Item2, UsageScenario.General);
        Assert.DoesNotContain("bufferbloat", general.PrimaryStep, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(NetworkReadiness.Marginal, general.Readiness);
    }

    [Fact]
    public void Quality_step_prioritises_packet_loss()
    {
        var r = NetworkReadinessReport.Evaluate(
            Quality(ConnectionQuality.Poor, ConnectionQuality.Good, ConnectionQuality.Good, ConnectionQuality.Poor),
            Bufferbloat(BufferbloatGrade.A), UsageScenario.General);
        Assert.Contains("Pertes de paquets", r.PrimaryStep);
    }

    [Fact]
    public void Quality_step_flags_jitter_when_it_is_the_worst()
    {
        var r = NetworkReadinessReport.Evaluate(
            Quality(ConnectionQuality.Fair, ConnectionQuality.Good, ConnectionQuality.Fair, ConnectionQuality.Excellent),
            Bufferbloat(BufferbloatGrade.A), UsageScenario.General);
        Assert.Contains("Gigue", r.PrimaryStep);
    }

    [Fact]
    public void Quality_step_falls_back_to_latency()
    {
        var r = NetworkReadinessReport.Evaluate(
            Quality(ConnectionQuality.Poor, ConnectionQuality.Poor, ConnectionQuality.Good, ConnectionQuality.Excellent),
            Bufferbloat(BufferbloatGrade.A), UsageScenario.General);
        Assert.Contains("Latence élevée", r.PrimaryStep);
    }

    [Fact]
    public void Good_and_b_is_usable()
    {
        var r = NetworkReadinessReport.Evaluate(
            Quality(ConnectionQuality.Good, ConnectionQuality.Good, ConnectionQuality.Good, ConnectionQuality.Good),
            Bufferbloat(BufferbloatGrade.B), UsageScenario.General);
        Assert.Equal(NetworkReadiness.Usable, r.Readiness);
    }

    [Fact]
    public void Summary_adds_scenario_focus()
    {
        var comp = NetworkReadinessReport.Evaluate(
            Quality(ConnectionQuality.Good, ConnectionQuality.Good, ConnectionQuality.Good, ConnectionQuality.Good),
            Bufferbloat(BufferbloatGrade.B), UsageScenario.Competitive);
        Assert.Contains("compétition", comp.Summary, StringComparison.OrdinalIgnoreCase);

        var stream = NetworkReadinessReport.Evaluate(
            Quality(ConnectionQuality.Good, ConnectionQuality.Good, ConnectionQuality.Good, ConnectionQuality.Good),
            Bufferbloat(BufferbloatGrade.B), UsageScenario.Streaming);
        Assert.Contains("streaming", stream.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(ConnectionQuality.Excellent, BufferbloatGrade.A)]
    [InlineData(ConnectionQuality.Poor, BufferbloatGrade.A)]
    [InlineData(ConnectionQuality.Excellent, BufferbloatGrade.F)]
    [InlineData(ConnectionQuality.Fair, BufferbloatGrade.C)]
    public void Never_promises_fps(ConnectionQuality q, BufferbloatGrade b)
    {
        var r = NetworkReadinessReport.Evaluate(Quality(q, q, q, q), Bufferbloat(b), UsageScenario.Competitive);
        Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), r.PrimaryStep);
        Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), r.Summary);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() =>
            NetworkReadinessReport.Evaluate(null!, Bufferbloat(BufferbloatGrade.A), UsageScenario.General));
        Assert.Throws<ArgumentNullException>(() =>
            NetworkReadinessReport.Evaluate(
                Quality(ConnectionQuality.Good, ConnectionQuality.Good, ConnectionQuality.Good, ConnectionQuality.Good),
                null!, UsageScenario.General));
    }
}
