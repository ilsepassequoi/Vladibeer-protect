using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MemoryChannelTests
{
    private static HardwareInventory WithModules(SourcedValue<int> moduleCount)
    {
        var mem = new MemoryInfo
        {
            TotalBytes = Build.Val(16L * 1024 * 1024 * 1024),
            AvailableBytes = Build.Val(8L * 1024 * 1024 * 1024),
            CommittedBytes = Build.Missing<long>(),
            ConfiguredSpeedMts = Build.Missing<int>(),
            ModuleCount = moduleCount,
        };
        return Build.Inventory(memory: mem);
    }

    [Fact]
    public void Flags_single_module_as_single_channel()
    {
        var r = new MemoryChannelRule().Evaluate(
            new RuleContext(WithModules(Build.Val(1)), UsageScenario.General));

        Assert.True(r.Applicable);
        Assert.NotNull(r.Finding);
        Assert.Contains("simple canal", r.Finding!.Title);
        Assert.NotNull(r.Recommendation);
        Assert.Null(r.Recommendation!.Change);                  // guided only, hardware
        Assert.Equal(RiskLevel.None, r.Recommendation.Risk);
        Assert.Contains("double canal", r.Recommendation.Title);
        Assert.False(string.IsNullOrWhiteSpace(r.Recommendation.RollbackPlan));
    }

    [Fact]
    public void Skips_when_two_modules()
        => Assert.False(new MemoryChannelRule()
            .Evaluate(new RuleContext(WithModules(Build.Val(2)), UsageScenario.General)).Applicable);

    [Fact]
    public void Skips_when_four_modules()
        => Assert.False(new MemoryChannelRule()
            .Evaluate(new RuleContext(WithModules(Build.Val(4)), UsageScenario.Competitive)).Applicable);

    [Fact]
    public void Skips_when_module_count_unknown()
        => Assert.False(new MemoryChannelRule()
            .Evaluate(new RuleContext(WithModules(Build.Missing<int>()), UsageScenario.General)).Applicable);

    [Fact]
    public void Skips_when_module_count_invalid()
        => Assert.False(new MemoryChannelRule()
            .Evaluate(new RuleContext(WithModules(Build.Val(0)), UsageScenario.General)).Applicable);

    [Fact]
    public void Evidence_cites_the_module_count_source()
    {
        var r = new MemoryChannelRule().Evaluate(
            new RuleContext(WithModules(Build.Val(1)), UsageScenario.General));
        Assert.NotEmpty(r.Finding!.EvidenceSources);
        Assert.NotEmpty(r.Recommendation!.EvidenceSources);
    }
}
