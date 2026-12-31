namespace UltimatePcOptimizer.Core.Backup;

/// <summary>Décision de rétention des sauvegardes : ce qu'on garde, ce qu'on peut purger.</summary>
/// <param name="Keep">Sauvegardes conservées.</param>
/// <param name="Prune">Sauvegardes historiques superflues, purgeables sans perdre de point de restauration.</param>
public sealed record BackupRetentionPlan(IReadOnlyList<BackupEntry> Keep, IReadOnlyList<BackupEntry> Prune);

/// <summary>
/// Planifie la purge des sauvegardes <b>sans jamais mettre en danger la réversibilité</b>
/// (fiches 99/101). Contrairement à une purge « garder les N plus récentes » appliquée à plat —
/// qui peut supprimer l'unique sauvegarde permettant d'annuler un changement encore appliqué pour
/// une clé donnée — ce planificateur raisonne <b>par clé de sauvegarde</b> (<see cref="BackupEntry.BackupKey"/>) :
///
/// <list type="bullet">
/// <item>la sauvegarde la plus récente de chaque clé est <b>toujours</b> conservée (c'est le point
/// de restauration de l'état actuellement appliqué) ;</item>
/// <item>on garde jusqu'à <c>keepHistoryPerKey</c> sauvegardes par clé (les plus récentes) ;</item>
/// <item>seules les sauvegardes plus anciennes et supplantées, au-delà de cette limite, sont proposées à la purge.</item>
/// </list>
///
/// <para>Logique pure et déterministe : elle ne supprime rien elle-même, elle propose un plan que
/// l'appelant exécute (via <see cref="IBackupStore.RemoveAsync"/>). En cas d'horodatage identique,
/// l'ordre d'entrée sert de départage stable.</para>
/// </summary>
public static class BackupRetentionPlanner
{
    /// <summary>Construit un plan de rétention.</summary>
    /// <param name="entries">Les sauvegardes existantes.</param>
    /// <param name="keepHistoryPerKey">Nombre de sauvegardes à garder par clé (≥ 1 ; la plus récente est toujours gardée).</param>
    public static BackupRetentionPlan Plan(IEnumerable<BackupEntry> entries, int keepHistoryPerKey)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (keepHistoryPerKey < 1)
            throw new ArgumentOutOfRangeException(nameof(keepHistoryPerKey), "Il faut garder au moins la sauvegarde la plus récente par clé (≥ 1).");

        var keep = new List<BackupEntry>();
        var prune = new List<BackupEntry>();

        var indexed = entries.Select((entry, index) => (entry, index)).ToList();

        foreach (var group in indexed.GroupBy(x => x.entry.BackupKey, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            // Plus récente d'abord ; l'ordre d'entrée départage les horodatages égaux.
            var ordered = group
                .OrderByDescending(x => x.entry.CapturedAt)
                .ThenBy(x => x.index)
                .Select(x => x.entry)
                .ToList();

            for (int i = 0; i < ordered.Count; i++)
            {
                if (i < keepHistoryPerKey) keep.Add(ordered[i]);
                else prune.Add(ordered[i]);
            }
        }

        return new BackupRetentionPlan(keep, prune);
    }
}
