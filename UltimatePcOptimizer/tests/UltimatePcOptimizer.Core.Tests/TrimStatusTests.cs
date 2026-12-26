using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class TrimStatusTests
{
    private static RuleContext Ctx(string? trimDisabled) =>
        new(Build.Inventory(tuning: new Dictionary<string, string?> { [TuningKeys.TrimDisabled] = trimDisabled }),
            UsageScenario.General);

    [Fact]
    public void Flags_when_trim_disabled()
    {
        var r = new TrimStatusRule().Evaluate(Ctx("1"));
        Assert.True(r.Applicable);
        Assert.Equal(FindingStatus.Probable, r.Finding!.Status);
        Assert.Null(r.Recommendation!.Change);          // guided (fsutil, elevated)
        Assert.True(r.Recommendation.RequiresElevation);
    }

    [Fact]
    public void Skips_when_trim_active()
        => Assert.False(new TrimStatusRule().Evaluate(Ctx("0")).Applicable);

    [Fact]
    public void Skips_when_unknown()
        => Assert.False(new TrimStatusRule().Evaluate(Ctx(null)).Applicable);
}
