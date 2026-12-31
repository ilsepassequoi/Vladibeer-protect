using System.Linq;

namespace UltimatePcOptimizer.Core.Backup;

/// <summary>Nature d'une opération de restauration pour une clé.</summary>
public enum RestoreOperationKind
{
    /// <summary>Réécrire la valeur d'origine.</summary>
    SetValue,
    /// <summary>Supprimer la clé : elle n'existait pas avant le changement.</summary>
    DeleteValue
}

/// <summary>Une opération de restauration, pour une clé, vers son état d'origine.</summary>
public sealed record RestoreOperation(
    string BackupKey,
    RestoreOperationKind Kind,
    string? ValueToRestore,
    string OriginRuleId,
    DateTimeOffset OriginalCapturedAt);

/// <summary>
/// Plan de restauration. <see cref="Operations"/> contient une opération par clé distincte ;
/// <see cref="SupersededEntriesIgnored"/> compte les sauvegardes plus récentes de ces mêmes clés
/// qui ne sont PAS utilisées (on restaure l'origine, pas un état intermédiaire).
/// </summary>
public sealed record RestorePlan(
    IReadOnlyList<RestoreOperation> Operations,
    int DistinctKeys,
    int SupersededEntriesIgnored);

/// <summary>
/// Construit PUREMENT un plan de restauration à partir d'un ensemble de sauvegardes
/// (spec fiches 99/101, « restauration sélective » ; alimente le bouton « Restaurer les réglages
/// de &lt;jeu&gt; » de la fiche 69 via <see cref="UltimatePcOptimizer.Core.Diagnostics.GameProfileScope"/>).
///
/// <para>Sémantique d'annulation honnête : une sauvegarde est enregistrée AVANT d'appliquer un
/// changement (cf. <see cref="IBackupStore"/>), donc la PREMIÈRE sauvegarde d'une clé contient sa
/// valeur d'origine, avant toute intervention. Quand une clé a plusieurs sauvegardes (réapplications
/// successives), on restaure la valeur de la sauvegarde la plus ANCIENNE — jamais un état
/// intermédiaire — et on n'émet qu'une seule opération par clé. Si cette origine est « valeur absente »
/// (<see cref="BackupEntry.PriorValue"/> nul), la restauration est une SUPPRESSION.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> ce plan décrit l'intention. L'écriture réelle dans le registre /
/// les services, puis la confirmation par <see cref="RestoreVerifier"/>, sont des étapes Windows 🔲.
/// Rien n'est présenté comme restauré tant que la vérification ne l'a pas confirmé.</para>
/// </summary>
public static class RestorePlanner
{
    public static RestorePlan Plan(IEnumerable<BackupEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var list = entries.ToList();
        var operations = new List<RestoreOperation>();
        int superseded = 0;

        foreach (var group in list.GroupBy(e => e.BackupKey, StringComparer.Ordinal))
        {
            // La plus ancienne capture détient l'état d'origine (ordre déterministe en cas d'égalité).
            var original = group
                .OrderBy(e => e.CapturedAt)
                .ThenBy(e => e.RuleId, StringComparer.Ordinal)
                .ThenBy(e => e.AppliedValue, StringComparer.Ordinal)
                .First();

            superseded += group.Count() - 1;

            operations.Add(new RestoreOperation(
                original.BackupKey,
                original.PriorValue is null ? RestoreOperationKind.DeleteValue : RestoreOperationKind.SetValue,
                original.PriorValue,
                original.RuleId,
                original.CapturedAt));
        }

        // Sortie déterministe, triée par clé.
        operations.Sort((a, b) => string.CompareOrdinal(a.BackupKey, b.BackupKey));

        return new RestorePlan(operations, operations.Count, superseded);
    }
}
