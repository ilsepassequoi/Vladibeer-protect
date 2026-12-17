using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Decides which temp candidates are safe to clean (spec fiche 29). Pure and
/// conservative: anything locked/in use, or modified very recently (likely still in
/// use), is EXCLUDED with a reason rather than proposed for deletion. Unit-tested.
/// </summary>
public static class CleanupPlanner
{
    /// <summary>Files newer than this are treated as possibly in use and excluded.</summary>
    public const double MinAgeHours = 24;

    public static CleanupScan Plan(IEnumerable<CleanupCandidate> candidates)
    {
        var items = new List<CleanupItem>();
        foreach (var c in candidates)
        {
            string? reason = null;
            if (c.Locked) reason = "Verrouillé ou en cours d'utilisation";
            else if (c.AgeHours < MinAgeHours) reason = "Modifié récemment (possiblement en cours d'utilisation)";

            items.Add(new CleanupItem(c.Category, c.Description, c.SizeBytes, reason is not null, reason));
        }
        return new CleanupScan(items);
    }
}
