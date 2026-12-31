using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NvidiaPowerModeRuleTests
{
    private static GpuInfo Gpu(string manufacturer, string model) => new()
    {
        Manufacturer = Build.Val(manufacturer),
        Model = Build.Val(model),
        VideoMemoryBytes = Build.Missing<long>(),
        DriverVersion = Build.Val("551.23"),
        DriverDate = Build.Missing<DateTimeOffset>(),
    };

    private static RuleContext Ctx(GpuInfo gpu, UsageScenario scenario) =>
        new(Build.Inventory(gpus: new[] { gpu }), scenario);

    [Fact]
    public void Advises_max_performance_for_competitive_with_nvidia()
    {
        var r = new NvidiaPowerModeRule().Evaluate(Ctx(Gpu("NVIDIA", "GeForce RTX 4070"), UsageScenario.Competitive));

        Assert.True(r.Applicable);
        Assert.NotNull(r.Recommendation);
        Assert.Null(r.Recommendation!.Change);               // guidé uniquement
        Assert.Equal("GPU.NVIDIA_POWER_MODE", r.Recommendation.RuleId);
        Assert.Equal(RiskLevel.Low, r.Recommendation.Risk);  // coût réel : conso/chaleur
        Assert.Contains("performance maximale", r.Recommendation.Explanation);
        Assert.Contains("GeForce RTX 4070", r.Recommendation.Explanation);
    }

    [Fact]
    public void Also_applies_to_mixed()
    {
        var r = new NvidiaPowerModeRule().Evaluate(Ctx(Gpu("NVIDIA", "RTX 3060"), UsageScenario.Mixed));
        Assert.True(r.Applicable);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Skips_for_non_competitive_scenarios(UsageScenario scenario)
    {
        var r = new NvidiaPowerModeRule().Evaluate(Ctx(Gpu("NVIDIA", "RTX 4070"), scenario));
        Assert.False(r.Applicable);
    }

    [Fact]
    public void Skips_when_no_nvidia_gpu()
    {
        var r = new NvidiaPowerModeRule().Evaluate(Ctx(Gpu("AMD", "Radeon RX 7800 XT"), UsageScenario.Competitive));
        Assert.False(r.Applicable);
    }

    [Fact]
    public void Skips_when_no_gpu_at_all()
    {
        var r = new NvidiaPowerModeRule().Evaluate(new RuleContext(Build.Inventory(), UsageScenario.Competitive));
        Assert.False(r.Applicable);
    }

    [Fact]
    public void Mentions_the_honest_cost_and_promises_no_fps()
    {
        var rec = new NvidiaPowerModeRule()
            .Evaluate(Ctx(Gpu("NVIDIA", "RTX 4070"), UsageScenario.Competitive)).Recommendation!;

        Assert.Contains("consommation", rec.ExpectedEffect);
        Assert.False(FpsClaimDetector.ContainsClaim(rec.ExpectedEffect));
        Assert.False(FpsClaimDetector.ContainsClaim(rec.Explanation));
    }

    [Fact]
    public void Is_registered_in_the_default_catalog()
        => Assert.Contains(RuleCatalog.Default(), r => r.Id == "GPU.NVIDIA_POWER_MODE");
}
