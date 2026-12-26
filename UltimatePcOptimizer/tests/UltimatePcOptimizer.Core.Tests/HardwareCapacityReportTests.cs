using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class HardwareCapacityReportTests
{
    private static MemoryCapacityAssessment Mem(MemoryCapacityVerdict v) => new(v, 16, "x");
    private static CpuCoreAssessment Cpu(CpuCoreAdequacy v) => new(v, 6, 12, "x");
    private static VramCapacityAssessment Vram(VramCapacityVerdict v) => new(v, 8, TargetResolution.P1080, "x");

    [Fact]
    public void All_comfortable_is_ready_with_no_weak_link()
    {
        var s = HardwareCapacityReport.Evaluate(
            Mem(MemoryCapacityVerdict.Comfortable), Cpu(CpuCoreAdequacy.Ample), Vram(VramCapacityVerdict.Comfortable));
        Assert.Equal(HardwareCapacityVerdict.Ready, s.Overall);
        Assert.Equal(string.Empty, s.WeakestLink);
    }

    [Fact]
    public void One_adequate_axis_makes_it_usable_and_names_it()
    {
        var s = HardwareCapacityReport.Evaluate(
            Mem(MemoryCapacityVerdict.Ample), Cpu(CpuCoreAdequacy.Adequate), Vram(VramCapacityVerdict.Comfortable));
        Assert.Equal(HardwareCapacityVerdict.Usable, s.Overall);
        Assert.Equal("processeur (cœurs)", s.WeakestLink);
    }

    [Fact]
    public void The_tightest_axis_drives_a_marginal_verdict()
    {
        var s = HardwareCapacityReport.Evaluate(
            Mem(MemoryCapacityVerdict.Ample), Cpu(CpuCoreAdequacy.Comfortable), Vram(VramCapacityVerdict.Tight));
        Assert.Equal(HardwareCapacityVerdict.Marginal, s.Overall);
        Assert.Equal("VRAM", s.WeakestLink);
    }

    [Fact]
    public void Ties_at_the_worst_rank_list_every_axis()
    {
        var s = HardwareCapacityReport.Evaluate(
            Mem(MemoryCapacityVerdict.Tight), Cpu(CpuCoreAdequacy.Tight), Vram(VramCapacityVerdict.Comfortable));
        Assert.Equal(HardwareCapacityVerdict.Marginal, s.Overall);
        Assert.Contains("mémoire", s.WeakestLink);
        Assert.Contains("processeur", s.WeakestLink);
    }

    [Fact]
    public void All_unknown_is_undetermined()
    {
        var s = HardwareCapacityReport.Evaluate(
            Mem(MemoryCapacityVerdict.Unknown), Cpu(CpuCoreAdequacy.Unknown), Vram(VramCapacityVerdict.Unknown));
        Assert.Equal(HardwareCapacityVerdict.Undetermined, s.Overall);
    }

    [Fact]
    public void An_unknown_axis_is_noted_but_the_known_ones_still_decide()
    {
        var s = HardwareCapacityReport.Evaluate(
            Mem(MemoryCapacityVerdict.Comfortable), Cpu(CpuCoreAdequacy.Comfortable), Vram(VramCapacityVerdict.Unknown));
        Assert.Equal(HardwareCapacityVerdict.Ready, s.Overall);
        Assert.Contains("non évalué", s.Summary);
        Assert.Contains("VRAM", s.Summary);
    }

    [Fact]
    public void Passes_through_each_axis_verdict()
    {
        var s = HardwareCapacityReport.Evaluate(
            Mem(MemoryCapacityVerdict.Tight), Cpu(CpuCoreAdequacy.Adequate), Vram(VramCapacityVerdict.Ample));
        Assert.Equal(MemoryCapacityVerdict.Tight, s.Memory);
        Assert.Equal(CpuCoreAdequacy.Adequate, s.Cpu);
        Assert.Equal(VramCapacityVerdict.Ample, s.Vram);
    }

    [Theory]
    [InlineData(MemoryCapacityVerdict.Tight, CpuCoreAdequacy.Tight, VramCapacityVerdict.Tight)]
    [InlineData(MemoryCapacityVerdict.Comfortable, CpuCoreAdequacy.Adequate, VramCapacityVerdict.Ample)]
    [InlineData(MemoryCapacityVerdict.Unknown, CpuCoreAdequacy.Comfortable, VramCapacityVerdict.Tight)]
    public void Never_promises_fps(MemoryCapacityVerdict m, CpuCoreAdequacy c, VramCapacityVerdict v)
    {
        var s = HardwareCapacityReport.Evaluate(Mem(m), Cpu(c), Vram(v));
        Assert.False(FpsClaimDetector.ContainsClaim(s.Summary), s.Summary);
        Assert.False(string.IsNullOrWhiteSpace(s.Summary));
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() =>
            HardwareCapacityReport.Evaluate(null!, Cpu(CpuCoreAdequacy.Ample), Vram(VramCapacityVerdict.Ample)));
    }
}
