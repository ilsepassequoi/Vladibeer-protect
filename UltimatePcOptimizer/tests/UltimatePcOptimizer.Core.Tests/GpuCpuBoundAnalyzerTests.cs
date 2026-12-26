using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GpuCpuBoundAnalyzerTests
{
    [Theory]
    [InlineData(99, 99)]   // GPU saturé prime même si CPU occupé
    [InlineData(95, 50)]   // borne incluse
    public void Saturated_gpu_is_gpu_bound(double gpu, double cpu)
        => Assert.Equal(FrameBound.GpuBound, GpuCpuBoundAnalyzer.Assess(cpu, gpu).Bound);

    [Fact]
    public void High_cpu_with_unsaturated_gpu_is_cpu_bound()
        => Assert.Equal(FrameBound.CpuBound, GpuCpuBoundAnalyzer.Assess(cpuPercent: 90, gpuPercent: 70).Bound);

    [Fact]
    public void Pegged_cpu_is_cpu_bound_even_with_a_cap()
        => Assert.Equal(FrameBound.CpuBound, GpuCpuBoundAnalyzer.Assess(90, 70, fpsCapActive: true).Bound);

    [Fact]
    public void Low_use_with_a_cap_is_fps_capped()
        => Assert.Equal(FrameBound.FpsCapped, GpuCpuBoundAnalyzer.Assess(40, 60, fpsCapActive: true).Bound);

    [Fact]
    public void Low_use_without_a_cap_is_underutilized()
        => Assert.Equal(FrameBound.Underutilized, GpuCpuBoundAnalyzer.Assess(40, 60, fpsCapActive: false).Bound);

    [Theory]
    [InlineData(-1, 50)]
    [InlineData(50, 150)]
    [InlineData(double.NaN, 50)]
    public void Out_of_range_is_unknown(double cpu, double gpu)
        => Assert.Equal(FrameBound.Unknown, GpuCpuBoundAnalyzer.Assess(cpu, gpu).Bound);

    [Fact]
    public void Cpu_bound_note_warns_about_the_single_thread_caveat()
    {
        var a = GpuCpuBoundAnalyzer.Assess(90, 70);
        Assert.Contains("thread", a.Note);
    }

    [Fact]
    public void Reports_the_measured_percentages()
    {
        var a = GpuCpuBoundAnalyzer.Assess(55, 80);
        Assert.Equal(55, a.CpuPercent);
        Assert.Equal(80, a.GpuPercent);
    }

    [Theory]
    [InlineData(50, 99, false)]
    [InlineData(90, 70, false)]
    [InlineData(40, 60, true)]
    [InlineData(40, 60, false)]
    public void Never_promises_fps(double cpu, double gpu, bool cap)
    {
        var a = GpuCpuBoundAnalyzer.Assess(cpu, gpu, cap);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Note), a.Note);
        Assert.False(string.IsNullOrWhiteSpace(a.Note));
    }
}
