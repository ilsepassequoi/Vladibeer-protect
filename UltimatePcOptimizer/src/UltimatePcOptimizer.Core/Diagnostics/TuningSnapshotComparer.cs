using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Nature d'un changement entre deux instantanés de réglages.</summary>
public enum TuningChangeKind
{
    /// <summary>La valeur existait avant et après, mais a changé.</summary>
    Modified,

    /// <summary>La valeur n'était pas lisible avant (absente ou nulle) et l'est maintenant.</summary>
    Appeared,

    /// <summary>La valeur était lisible avant et ne l'est plus (absente ou nulle).</summary>
    Disappeared
}

/// <summary>Un changement sur une clé de réglage entre deux instantanés.</summary>
/// <param name="Key">Clé logique (<see cref="TuningKeys"/>).</param>
/// <param name="Before">Valeur avant (null = non lisible/absente).</param>
/// <param name="After">Valeur après (null = non lisible/absente).</param>
/// <param name="Kind">Modifiée / Apparue / Disparue.</param>
public sealed record TuningChange(string Key, string? Before, string? After, TuningChangeKind Kind);

/// <summary>Résultat de <see cref="TuningSnapshotComparer.Compare"/>.</summary>
/// <param name="Changes">Clés dont la valeur diffère, triées par clé (ordre stable).</param>
/// <param name="UnchangedCount">Nombre de clés identiques entre les deux instantanés.</param>
public sealed record TuningSnapshotComparison(IReadOnlyList<TuningChange> Changes, int UnchangedCount)
{
    /// <summary>Vrai si au moins une clé a changé.</summary>
    public bool HasChanges => Changes.Count > 0;
}

/// <summary>
/// Compare deux <see cref="TuningSnapshot"/> et liste exactement ce qui a changé, clé par clé.
/// Sert le principe de vérité (fiche 00) : montrer précisément « avant → après » d'un lot
/// d'optimisations, et vérifier qu'une restauration a bien remis les valeurs d'origine (fiche 101).
///
/// <para>Logique pure et déterministe : aucune lecture ni écriture du système, uniquement une
/// comparaison des instantanés produits ailleurs. Elle n'interprète pas et ne juge pas les valeurs ;
/// elle rapporte les écarts. L'union des clés des deux instantanés est prise en compte.</para>
/// </summary>
public static class TuningSnapshotComparer
{
    /// <summary>Compare <paramref name="before"/> à <paramref name="after"/>.</summary>
    public static TuningSnapshotComparison Compare(TuningSnapshot before, TuningSnapshot after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);

        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var k in before.Settings.Keys) keys.Add(k);
        foreach (var k in after.Settings.Keys) keys.Add(k);

        var changes = new List<TuningChange>();
        int unchanged = 0;

        foreach (var key in keys)
        {
            string? b = before.Get(key);
            string? a = after.Get(key);

            if (string.Equals(b, a, StringComparison.Ordinal))
            {
                unchanged++;
                continue;
            }

            TuningChangeKind kind =
                b is null ? TuningChangeKind.Appeared
                : a is null ? TuningChangeKind.Disappeared
                : TuningChangeKind.Modified;

            changes.Add(new TuningChange(key, b, a, kind));
        }

        return new TuningSnapshotComparison(changes, unchanged);
    }
}
