using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Per-area state for the dashboard (spec fiche 07). Always shown WITH a label, never colour alone (fiche 05/08).</summary>
public enum AreaState { Healthy, Attention, Problem }

/// <summary>One dashboard area and its worst current state.</summary>
public sealed record DashboardArea(string Name, AreaState State, int FindingCount);

/// <summary>
/// Groups the audit's findings into readable per-area statuses for the home page
/// (spec fiche 07). Deliberately NO opaque global score (fiche 07/28): just the worst
/// state per area and honest counts. Pure and unit-tested.
/// </summary>
public static class DashboardStatus
{
    public static IReadOnlyList<DashboardArea> From(AuditReport report)
    {
        return report.Findings
            .GroupBy(f => f.Category)
            .Select(g => new DashboardArea(AreaName(g.Key), WorstState(g), g.Count()))
            .OrderByDescending(a => a.State)   // problems first
            .ToList();
    }

    private static AreaState WorstState(IEnumerable<AuditFinding> findings)
    {
        var worst = AreaState.Healthy;
        foreach (var f in findings)
        {
            var s = f.Status switch
            {
                FindingStatus.Confirmed => AreaState.Problem,
                FindingStatus.Probable => AreaState.Attention,
                FindingStatus.ToVerify => AreaState.Attention,
                _ => AreaState.Healthy
            };
            if (s > worst) worst = s;
        }
        return worst;
    }

    private static string AreaName(FindingCategory category) => category switch
    {
        FindingCategory.Security => "Sécurité",
        FindingCategory.Stability => "Stabilité",
        FindingCategory.Bottleneck => "Goulots d'étranglement",
        FindingCategory.SafeTuning => "Réglages",
        _ => "Informations"
    };
}
