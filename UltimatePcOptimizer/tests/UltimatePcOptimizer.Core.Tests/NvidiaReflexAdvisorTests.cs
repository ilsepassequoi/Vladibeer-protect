using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NvidiaReflexAdvisorTests
{
    private static GpuInfo Gpu(string manufacturer, string model) => new()
    {
        Manufacturer = Build.Val(manufacturer),
        Model = Build.Val(model),
        VideoMemoryBytes = Build.Missing<long>(),
        DriverVersion = Build.Val("551.23"),
        DriverDate = Build.Missing<DateTimeOffset>(),
    };

    private static HardwareInventory WithGpu(GpuInfo gpu) => Build.Inventory(gpus: new[] { gpu });

    [Fact]
    public void Advises_reflex_for_competitive_with_nvidia()
    {
        var r = new NvidiaReflexAdvisorRule().Evaluate(
            new RuleContext(WithGpu(Gpu("NVIDIA", "GeForce RTX 4070")), UsageScenario.Competitive));

        Assert.True(r.Applicable);
        Assert.NotNull(r.Recommendation);
        Assert.Null(r.Recommendation!.Change);                 // guided only
        Assert.Equal(RiskLevel.None, r.Recommendation.Risk);
        Assert.Equal("GPU.NVIDIA_REFLEX_ADVICE", r.Recommendation.RuleId);
        Assert.Contains("Reflex", r.Recommendation.Explanation);
        Assert.Contains("GeForce RTX 4070", r.Recommendation.Explanation);
    }

    [Fact]
    public void Also_applies_to_mixed_scenario()
    {
        var r = new NvidiaReflexAdvisorRule().Evaluate(
            new RuleContext(WithGpu(Gpu("NVIDIA", "RTX 3060")), UsageScenario.Mixed));
        Assert.True(r.Applicable);
    }

    [Fact]
    public void Skips_for_general_scenario()
    {
        var r = new NvidiaReflexAdvisorRule().Evaluate(
            new RuleContext(WithGpu(Gpu("NVIDIA", "RTX 4070")), UsageScenario.General));
        Assert.False(r.Applicable);
    }

    [Fact]
    public void Skips_when_no_nvidia_gpu()
    {
        var r = new NvidiaReflexAdvisorRule().Evaluate(
            new RuleContext(WithGpu(Gpu("AMD", "Radeon RX 7800 XT")), UsageScenario.Competitive));
        Assert.False(r.Applicable);
    }

    [Fact]
    public void Skips_when_no_gpu_at_all()
    {
        var r = new NvidiaReflexAdvisorRule().Evaluate(
            new RuleContext(Build.Inventory(), UsageScenario.Competitive));
        Assert.False(r.Applicable);
    }
}
