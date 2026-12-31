using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class LiveSessionDiagnosticTests
{
    [Fact]
    public void Smooth_frametimes_are_a_healthy_session()
    {
        // 1% low proche de la moyenne (ratio 0.90) → fluide
        var a = LiveSessionDiagnostic.Assess(averageFps: 200, onePercentLowFps: 180, cpuPercent: 50, gpuPercent: 99);
        Assert.Equal(SessionHealth.Healthy, a.Health);
        Assert.Equal(FrameConsistency.Smooth, a.Consistency);
        Assert.Equal(FrameBound.GpuBound, a.Bound);
    }

    [Fact]
    public void A_big_one_percent_low_drop_is_stuttering()
    {
        // ratio 0.40 → très incohérent, malgré une moyenne élevée
        var a = LiveSessionDiagnostic.Assess(240, 96, cpuPercent: 90, gpuPercent: 70);
        Assert.Equal(SessionHealth.Stuttering, a.Health);
        Assert.Equal(FrameBound.CpuBound, a.Bound);
    }

    [Fact]
    public void Stutter_observation_explains_via_the_bottleneck()
    {
        var a = LiveSessionDiagnostic.Assess(240, 96, cpuPercent: 90, gpuPercent: 70);
        Assert.Contains("CPU", a.Observation);
        Assert.Contains("thread", a.Observation);
    }

    [Fact]
    public void Acceptable_consistency_is_a_minor_stutter()
    {
        // ratio 0.70 → acceptable
        var a = LiveSessionDiagnostic.Assess(100, 70, cpuPercent: 40, gpuPercent: 60);
        Assert.Equal(SessionHealth.MinorStutter, a.Health);
    }

    [Fact]
    public void Incoherent_frame_data_is_undetermined_but_still_reads_the_bottleneck()
    {
        // 1% low > moyenne → cadence incohérente ; le goulot reste lisible
        var a = LiveSessionDiagnostic.Assess(60, 120, cpuPercent: 50, gpuPercent: 99);
        Assert.Equal(SessionHealth.Undetermined, a.Health);
        Assert.Equal(FrameConsistency.Unknown, a.Consistency);
        Assert.Equal(FrameBound.GpuBound, a.Bound);
    }

    [Fact]
    public void Capped_session_mentions_the_limit_in_the_observation()
    {
        var a = LiveSessionDiagnostic.Assess(144, 100, cpuPercent: 40, gpuPercent: 60, fpsCapActive: true);
        Assert.Equal(FrameBound.FpsCapped, a.Bound);
        Assert.Contains("limite", a.Observation);
    }

    [Fact]
    public void Both_subverdicts_are_preserved_without_masking()
    {
        var a = LiveSessionDiagnostic.Assess(240, 96, cpuPercent: 90, gpuPercent: 70);
        Assert.Equal(FrameConsistency.VeryInconsistent, a.Consistency);
        Assert.Equal(FrameBound.CpuBound, a.Bound);
    }

    [Fact]
    public void Observation_is_never_empty()
    {
        var cases = new[]
        {
            (200.0, 180.0, 50.0, 99.0, false),
            (240.0, 96.0, 90.0, 70.0, false),
            (60.0, 120.0, 50.0, 99.0, false),
            (144.0, 100.0, 40.0, 60.0, true)
        };
        foreach (var (avg, low, cpu, gpu, cap) in cases)
        {
            var a = LiveSessionDiagnostic.Assess(avg, low, cpu, gpu, cap);
            Assert.False(string.IsNullOrWhiteSpace(a.Observation));
        }
    }
}
