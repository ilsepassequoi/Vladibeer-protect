using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CleanupConfirmationTests
{
    private const long Mib = 1024L * 1024;

    private static CleanupScan Scan() => new(new[]
    {
        new CleanupItem(CleanupCategory.UserTemp, "Temp utilisateur", 300 * Mib, Excluded: false, null),
        new CleanupItem(CleanupCategory.WindowsTemp, "Temp Windows", 200 * Mib, Excluded: false, null),
        new CleanupItem(CleanupCategory.UserTemp, "Fichier verrouillé", 500 * Mib, Excluded: true, "Verrouillé ou en cours d'utilisation"),
    });

    [Fact]
    public void Without_confirmation_nothing_is_deleted()
    {
        var plan = CleanupConfirmation.BuildPlan(Scan(), confirmed: false);

        Assert.False(plan.Confirmed);
        Assert.Empty(plan.ToDelete);
        Assert.Equal(0, plan.BytesToFree);
        Assert.Contains("irréversible", plan.Summary);
    }

    [Fact]
    public void Confirmed_plan_includes_only_non_excluded_items()
    {
        var plan = CleanupConfirmation.BuildPlan(Scan(), confirmed: true);

        Assert.True(plan.Confirmed);
        Assert.Equal(2, plan.ToDelete.Count);
        Assert.All(plan.ToDelete, i => Assert.False(i.Excluded));
        Assert.Equal((300 + 200) * Mib, plan.BytesToFree);
    }

    [Fact]
    public void Excluded_items_can_never_be_deleted()
    {
        var plan = CleanupConfirmation.BuildPlan(Scan(), confirmed: true);

        Assert.DoesNotContain(plan.ToDelete, i => i.Description == "Fichier verrouillé");
    }

    [Fact]
    public void Category_filter_restricts_the_plan()
    {
        var plan = CleanupConfirmation.BuildPlan(
            Scan(), confirmed: true, categories: new[] { CleanupCategory.UserTemp });

        Assert.True(plan.Confirmed);
        Assert.Single(plan.ToDelete); // only the non-excluded UserTemp item
        Assert.Equal(300 * Mib, plan.BytesToFree);
        Assert.All(plan.ToDelete, i => Assert.Equal(CleanupCategory.UserTemp, i.Category));
    }

    [Fact]
    public void Empty_category_selection_deletes_nothing()
    {
        var plan = CleanupConfirmation.BuildPlan(
            Scan(), confirmed: true, categories: System.Array.Empty<CleanupCategory>());

        Assert.False(plan.Confirmed);
        Assert.Empty(plan.ToDelete);
    }

    [Fact]
    public void All_excluded_scan_is_blocked_even_when_confirmed()
    {
        var scan = new CleanupScan(new[]
        {
            new CleanupItem(CleanupCategory.UserTemp, "Récent", 100 * Mib, Excluded: true, "Modifié récemment"),
        });

        var plan = CleanupConfirmation.BuildPlan(scan, confirmed: true);

        Assert.False(plan.Confirmed);
        Assert.Empty(plan.ToDelete);
        Assert.Contains("en toute sécurité", plan.Summary);
    }

    [Fact]
    public void Summary_reports_the_freed_size_in_readable_units()
    {
        // 300 + 200 = 500 MiB → stays under 1 GiB → reported in Mio.
        var plan = CleanupConfirmation.BuildPlan(Scan(), confirmed: true);
        Assert.Contains("500 Mio", plan.Summary);

        // A plan above 1 GiB is reported in Gio.
        var bigScan = new CleanupScan(new[]
        {
            new CleanupItem(CleanupCategory.UserTemp, "Gros", 3L * 1024 * Mib, Excluded: false, null),
        });
        var bigPlan = CleanupConfirmation.BuildPlan(bigScan, confirmed: true);
        Assert.Contains("3.0 Gio", bigPlan.Summary);
    }

    [Fact]
    public void Format_switches_units_at_one_gibibyte()
    {
        Assert.Equal("512 Mio", CleanupConfirmation.Format(512 * Mib));
        Assert.Equal("1.0 Gio", CleanupConfirmation.Format(1024 * Mib));
    }
}
