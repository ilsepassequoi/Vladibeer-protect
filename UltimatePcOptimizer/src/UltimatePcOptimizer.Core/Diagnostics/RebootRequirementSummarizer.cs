using UltimatePcOptimizer.Core.Abstractions;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État d'effet d'un changement une fois l'application tentée.</summary>
public enum RebootEffectState
{
    /// <summary>Appliqué (ou déjà à la valeur voulue) et sans redémarrage : effet immédiat.</summary>
    EffectiveNow,
    /// <summary>Appliqué mais nécessite un redémarrage : PAS encore en effet.</summary>
    PendingReboot,
    /// <summary>Non appliqué (échec, refus, précondition non remplie, non pris en charge).</summary>
    NotApplied,
    /// <summary>Appliqué mais l'exigence de redémarrage est inconnue (règle absente de la table).</summary>
    RebootUnknown
}

/// <summary>Classement d'un résultat de changement vis-à-vis du redémarrage.</summary>
public sealed record ChangeRebootState(string RuleId, ChangeOutcome Outcome, RebootEffectState State);

/// <summary>
/// Bilan de redémarrage après application. Les quatre compteurs se somment au nombre de lignes.
/// </summary>
public sealed record RebootRequirementSummary(
    IReadOnlyList<ChangeRebootState> Items,
    int EffectiveNowCount,
    int PendingRebootCount,
    int NotAppliedCount,
    int RebootUnknownCount)
{
    /// <summary>Vrai si au moins un changement appliqué attend un redémarrage pour prendre effet.</summary>
    public bool RebootRecommended => PendingRebootCount > 0;

    /// <summary>Vrai si l'exigence de redémarrage d'au moins un changement appliqué est indéterminée.</summary>
    public bool HasUndetermined => RebootUnknownCount > 0;
}

/// <summary>
/// Agrège PUREMENT l'état de redémarrage après une tentative d'application (spec fiches 04/10/14).
/// Garde-fou d'honnêteté (fiche 00) : un changement qui exige un redémarrage et vient d'être appliqué
/// n'est PAS encore en effet — il ne doit jamais être présenté comme « actif » tant que la machine
/// n'a pas redémarré (cas typique : HAGS, HKLM + redémarrage). Ne redémarre rien et ne mesure rien ;
/// l'application réelle et le redémarrage sont des étapes Windows 🔲.
///
/// <para>Un changement non appliqué (échec, refus, précondition, non pris en charge) n'attend aucun
/// redémarrage : il n'a rien produit. Une règle absente de la table d'exigence est classée
/// « indéterminée » plutôt que supposée sans redémarrage — dans le doute, on ne minimise pas.</para>
/// </summary>
public static class RebootRequirementSummarizer
{
    public static RebootRequirementSummary Summarize(
        IReadOnlyList<ChangeResult> results,
        IReadOnlyDictionary<string, bool> requiresRebootByRuleId)
    {
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(requiresRebootByRuleId);

        var items = new List<ChangeRebootState>();
        int effectiveNow = 0, pending = 0, notApplied = 0, unknown = 0;

        foreach (var r in results)
        {
            RebootEffectState state;

            if (!IsApplied(r.Outcome))
            {
                state = RebootEffectState.NotApplied;
                notApplied++;
            }
            else if (!requiresRebootByRuleId.TryGetValue(r.RuleId, out var needsReboot))
            {
                state = RebootEffectState.RebootUnknown;
                unknown++;
            }
            else if (needsReboot && r.Outcome == ChangeOutcome.Applied)
            {
                // Déjà à la valeur voulue = rien n'a changé, donc aucun redémarrage requis même
                // si la règle le demanderait pour un vrai changement : seul « Applied » attend.
                state = RebootEffectState.PendingReboot;
                pending++;
            }
            else
            {
                state = RebootEffectState.EffectiveNow;
                effectiveNow++;
            }

            items.Add(new ChangeRebootState(r.RuleId, r.Outcome, state));
        }

        return new RebootRequirementSummary(items, effectiveNow, pending, notApplied, unknown);
    }

    private static bool IsApplied(ChangeOutcome outcome) =>
        outcome is ChangeOutcome.Applied or ChangeOutcome.AlreadyAtDesiredValue;
}
