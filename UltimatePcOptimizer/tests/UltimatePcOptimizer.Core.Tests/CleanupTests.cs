using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CleanupTests
{
    private const long Gib = 1024L * 1024 * 1024;

    [Fact]
    public void Planner_excludes_locked_and_recent_counts_the_rest()
    {
        var scan = CleanupPlanner.Plan(new[]
        {
            new CleanupCandidate(CleanupCategory.UserTemp, "old junk", 2 * Gib, AgeHours: 100, Locked: false),
            new CleanupCandidate(CleanupCategory.UserTemp, "in use", 1 * Gib, AgeHours: 200, Locked: true),
            new CleanupCandidate(CleanupCategory.UserTemp, "fresh", 1 * Gib, AgeHours: 2, Locked: false),
        });

        Assert.Equal(2 * Gib, scan.RecoverableBytes);   // only the old, unlocked item
        Assert.Equal(2 * Gib, scan.ExcludedBytes);       // locked + recent
        Assert.Equal(4 * Gib, scan.TotalBytes);
    }

    [Fact]
    public void Recent_boundary_is_excluded()
    {
        var scan = CleanupPlanner.Plan(new[]
        {
            new CleanupCandidate(CleanupCategory.WindowsTemp, "x", Gib, AgeHours: CleanupPlanner.MinAgeHours - 0.1, Locked: false),
        });
        Assert.Equal(0, scan.RecoverableBytes);
    }

    [Fact]
    public void Rule_fires_above_threshold_and_is_preview_only()
    {
        var scan = new CleanupScan(new[]
        {
            new CleanupItem(CleanupCategory.UserTemp, "junk", 2 * Gib, Excluded: false, null),
        });
        var inv = Build.Inventory() with { Cleanup = scan };
        var r = new CleanupRule().Evaluate(new RuleContext(inv, UsageScenario.General));

        Assert.True(r.Applicable);
        Assert.Null(r.Recommendation!.Change);          // preview only, no auto-delete
        Assert.Contains("Gio", r.Finding!.Title);
    }

    [Fact]
    public void Rule_skips_below_threshold()
    {
        var scan = new CleanupScan(new[]
        {
            new CleanupItem(CleanupCategory.UserTemp, "small", 10 * 1024 * 1024, Excluded: false, null),
        });
        var inv = Build.Inventory() with { Cleanup = scan };
        Assert.False(new CleanupRule().Evaluate(new RuleContext(inv, UsageScenario.General)).Applicable);
    }
}
