using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DashboardStatusTests
{
    private static AuditFinding F(FindingCategory cat, FindingStatus status) =>
        new($"{cat}.{status}", "t", "", status, cat, System.Array.Empty<string>());

    private static AuditReport Report(params AuditFinding[] findings) =>
        new(System.Guid.NewGuid(), System.DateTimeOffset.UnixEpoch, Build.Inventory(),
            findings, System.Array.Empty<Recommendation>());

    [Fact]
    public void Groups_by_area_with_worst_state()
    {
        var areas = DashboardStatus.From(Report(
            F(FindingCategory.Stability, FindingStatus.Normal),
            F(FindingCategory.Stability, FindingStatus.Confirmed),  // worst for Stability -> Problem
            F(FindingCategory.SafeTuning, FindingStatus.ToVerify)));

        var stability = Assert.Single(areas, a => a.Name == "Stabilité");
        Assert.Equal(AreaState.Problem, stability.State);
        Assert.Equal(2, stability.FindingCount);

        var tuning = Assert.Single(areas, a => a.Name == "Réglages");
        Assert.Equal(AreaState.Attention, tuning.State);
    }

    [Fact]
    public void Problems_are_ordered_first()
    {
        var areas = DashboardStatus.From(Report(
            F(FindingCategory.Informational, FindingStatus.Normal),
            F(FindingCategory.Security, FindingStatus.Confirmed)));
        Assert.Equal(AreaState.Problem, areas[0].State); // security problem first
    }

    [Fact]
    public void Empty_report_has_no_areas()
        => Assert.Empty(DashboardStatus.From(Report()));
}
