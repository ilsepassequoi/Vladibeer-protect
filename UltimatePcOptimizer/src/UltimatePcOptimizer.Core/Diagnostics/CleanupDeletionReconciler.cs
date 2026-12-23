namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Issue réelle de la suppression d'un élément temporaire (fiche 29/14).</summary>
public enum CleanupItemOutcome
{
    /// <summary>Supprimé avec succès ; son espace est réellement libéré.</summary>
    Deleted,
    /// <summary>Échec (verrouillé/en cours d'utilisation au moment de la suppression) ; espace non libéré.</summary>
    Failed,
    /// <summary>Ni supprimé ni en échec (déjà disparu, ou opération interrompue) ; espace non libéré.</summary>
    Skipped
}

/// <summary>
/// Bilan honnête d'une suppression de fichiers temporaires effectuée. <see cref="BytesFreed"/> ne
/// compte QUE les éléments réellement supprimés — jamais le total planifié —, pour ne pas annoncer un
/// espace libéré qui ne l'a pas été (fiche 00/14). <see cref="CountMismatch"/> signale que le nombre
/// d'issues rapportées ne correspond pas au plan (rapport incomplet ou incohérent).
/// </summary>
public sealed record CleanupDeletionReport(
    int DeletedCount,
    int FailedCount,
    int SkippedCount,
    long BytesFreed,
    long BytesPlanned,
    bool CountMismatch,
    string Summary)
{
    /// <summary>Vrai seulement si tout le plan a été supprimé, sans échec, saut ni incohérence.</summary>
    public bool AllDeleted =>
        !CountMismatch && DeletedCount > 0 && FailedCount == 0 && SkippedCount == 0;
}

/// <summary>
/// Rapproche PUREMENT ce qui a été réellement supprimé du plan de suppression confirmé
/// (<see cref="CleanupDeletionPlan"/>), pour que l'application dise la vérité sur l'espace libéré :
/// seuls les éléments confirmés supprimés comptent, un échec ou un saut n'est jamais présenté comme
/// un gain (fiche 29/14).
///
/// <para>Les issues sont fournies dans le même ordre que <see cref="CleanupDeletionPlan.ToDelete"/>
/// (le composant Windows parcourt le plan et rapporte une issue par élément). Cette classe ne supprime
/// rien : la suppression elle-même reste une étape Windows 🔲.</para>
/// </summary>
public static class CleanupDeletionReconciler
{
    public static CleanupDeletionReport Reconcile(
        CleanupDeletionPlan plan, IReadOnlyList<CleanupItemOutcome> outcomes)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(outcomes);

        bool countMismatch = outcomes.Count != plan.ToDelete.Count;
        int pairCount = Math.Min(outcomes.Count, plan.ToDelete.Count);

        int deleted = 0, failed = 0, skipped = 0;
        long bytesFreed = 0;

        for (int i = 0; i < pairCount; i++)
        {
            switch (outcomes[i])
            {
                case CleanupItemOutcome.Deleted:
                    deleted++;
                    bytesFreed += plan.ToDelete[i].SizeBytes;
                    break;
                case CleanupItemOutcome.Failed:
                    failed++;
                    break;
                default:
                    skipped++;
                    break;
            }
        }

        var summary = BuildSummary(deleted, failed, skipped, bytesFreed, plan.BytesToFree, countMismatch);
        return new CleanupDeletionReport(deleted, failed, skipped, bytesFreed, plan.BytesToFree, countMismatch, summary);
    }

    private static string BuildSummary(
        int deleted, int failed, int skipped, long bytesFreed, long bytesPlanned, bool countMismatch)
    {
        var parts = new List<string>
        {
            $"{deleted} élément(s) supprimé(s), {CleanupConfirmation.Format(bytesFreed)} libéré(s) " +
            $"sur {CleanupConfirmation.Format(bytesPlanned)} prévu(s)."
        };

        if (failed > 0)
            parts.Add($"{failed} en échec (verrouillé ou en cours d'utilisation).");
        if (skipped > 0)
            parts.Add($"{skipped} ignoré(s).");
        if (countMismatch)
            parts.Add("Rapport incomplet : le nombre d'issues ne correspond pas au plan.");

        return string.Join(" ", parts);
    }
}
