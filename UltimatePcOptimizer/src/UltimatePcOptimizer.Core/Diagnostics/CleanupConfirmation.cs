using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Builds the confirmed deletion plan for a temporary-file cleanup (spec fiche 29).
/// <para>
/// Deleting temp files is the app's one <b>irreversible</b> action, so the safety contract
/// lives here and is unit-tested:
/// <list type="bullet">
///   <item>nothing is ever deleted without an explicit <c>confirmed</c> flag;</item>
///   <item>items the scan excluded (locked or recently modified) can <b>never</b> enter the
///   plan, whatever is confirmed — the hard invariant of fiche 29;</item>
///   <item>the caller may restrict the plan to chosen categories; an empty selection
///   deletes nothing.</item>
/// </list>
/// The returned plan is a pure description; performing the deletion is a separate Windows
/// step (shown honestly as "à venir", fiche 00). The summary is log-safe (counts and sizes
/// only, no file paths or user names — fiche 14).
/// </para>
/// </summary>
public static class CleanupConfirmation
{
    /// <summary>
    /// Produces the set of items that may be deleted. Returns a blocked plan (nothing to
    /// delete, with a reason) when not confirmed or when nothing is safely deletable.
    /// </summary>
    /// <param name="scan">The read-only cleanup scan.</param>
    /// <param name="confirmed">The user's explicit confirmation of this irreversible action.</param>
    /// <param name="categories">
    /// Optional category filter. <c>null</c> means every category; an empty collection means
    /// none, so nothing is deleted.
    /// </param>
    public static CleanupDeletionPlan BuildPlan(
        CleanupScan scan,
        bool confirmed,
        IReadOnlyCollection<CleanupCategory>? categories = null)
    {
        if (scan is null) throw new ArgumentNullException(nameof(scan));

        // Hard safety invariant: excluded items are never deletable, period.
        IEnumerable<CleanupItem> query = scan.Items.Where(i => !i.Excluded);
        if (categories is not null)
            query = query.Where(i => categories.Contains(i.Category));
        var deletable = query.ToList();

        if (!confirmed)
            return CleanupDeletionPlan.Blocked(
                "Suppression non confirmée : aucun fichier supprimé. La suppression des fichiers " +
                "temporaires est irréversible ; confirmez explicitement pour libérer l'espace.");

        if (deletable.Count == 0)
            return CleanupDeletionPlan.Blocked(
                "Aucun élément supprimable en toute sécurité : tout est exclu (verrouillé ou récent) " +
                "ou hors des catégories choisies.");

        long bytes = deletable.Sum(i => i.SizeBytes);
        string summary = $"{deletable.Count} élément(s) temporaire(s) à supprimer, {Format(bytes)} à libérer. " +
                         "Action irréversible.";
        return new CleanupDeletionPlan(true, deletable, bytes, summary);
    }

    /// <summary>Human-readable size in GiO/MiO, matching the wording used by CleanupRule.</summary>
    internal static string Format(long bytes)
    {
        const long GiB = 1024L * 1024 * 1024;
        const long MiB = 1024L * 1024;
        return bytes >= GiB
            ? $"{bytes / (double)GiB:F1} Gio"
            : $"{bytes / (double)MiB:F0} Mio";
    }
}

/// <summary>
/// The outcome of <see cref="CleanupConfirmation.BuildPlan"/>. When <see cref="Confirmed"/>
/// is false, <see cref="ToDelete"/> is empty and <see cref="Summary"/> explains why nothing
/// will be removed. <see cref="ToDelete"/> never contains an excluded item.
/// </summary>
public sealed record CleanupDeletionPlan(
    bool Confirmed,
    IReadOnlyList<CleanupItem> ToDelete,
    long BytesToFree,
    string Summary)
{
    public static CleanupDeletionPlan Blocked(string reason) =>
        new(false, Array.Empty<CleanupItem>(), 0, reason);
}
