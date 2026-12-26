using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CompatibilityMatrixTests
{
    private static WindowsInfo Win(int? build) => new()
    {
        Edition = Build.Val("Windows 11 Pro"),
        DisplayVersion = Build.Val("23H2"),
        Build = build is { } b ? Build.Val(b) : Build.Missing<int>(),
        Architecture = Build.Val("x64"),
        IsElevated = Build.Val(false),
    };

    [Fact]
    public void Hags_requires_build_19041()
    {
        Assert.True(CompatibilityMatrix.SupportsHags(Win(22631)));
        Assert.False(CompatibilityMatrix.SupportsHags(Win(18363))); // 1909, too old
    }

    [Fact]
    public void Unknown_build_does_not_block()
    {
        Assert.True(CompatibilityMatrix.SupportsHags(Win(null)));
        Assert.True(CompatibilityMatrix.MeetsMinBuild(Win(null), 99999));
    }

    [Fact]
    public void Windows11_detection()
    {
        Assert.True(CompatibilityMatrix.IsWindows11(Win(22000)));
        Assert.False(CompatibilityMatrix.IsWindows11(Win(19045)));
    }

    [Fact]
    public void Hags_rule_skips_on_incompatible_build()
    {
        var inv = Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.Hags] = "1" }) with
        {
            Windows = Win(18363)
        };
        Assert.False(new HagsRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }

    [Fact]
    public void Hags_rule_applies_on_recent_build()
    {
        var inv = Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.Hags] = "1" }) with
        {
            Windows = Win(22631)
        };
        Assert.True(new HagsRule().Evaluate(new RuleContext(inv, UsageScenario.Competitive)).Applicable);
    }
}
