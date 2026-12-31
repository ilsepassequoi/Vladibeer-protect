namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Liste blanche officielle des plans d'alimentation (GUID ou nom de schéma) que l'assistant élevé est
/// autorisé à ACTIVER (opérations <see cref="UltimatePcOptimizer.Core.Models.ChangeKind.PowerPlan"/>),
/// appliquée à la frontière d'élévation par <see cref="ElevatedPowerPlanScreen"/>. Pendant exact de
/// <see cref="SanctionedServices"/>, <see cref="SanctionedScheduledTasks"/>,
/// <see cref="SanctionedStartupItems"/> et <see cref="SanctionedRegistryKeys"/> : défense en profondeur par
/// liste blanche.
///
/// <para><b>Honnêteté (fiche 00 / moindre privilège, fiche 102) :</b> REFUS PAR DÉFAUT. La liste est VIDE
/// aujourd'hui parce qu'AUCUNE règle du catalogue ne produit encore de changement automatique de plan
/// d'alimentation (le conseil d'alimentation — `PowerPlanAdvisor` / `PowerSourceAdvisor` — reste guidé,
/// l'utilisateur garde la main). Tant qu'elle est vide, l'assistant élevé refuse TOUTE opération de plan
/// d'alimentation : on n'affiche donc aucune capacité comme opérationnelle alors qu'elle ne l'est pas. Un
/// identifiant n'entre ici que lorsqu'une règle revue en a réellement besoin.</para>
/// </summary>
public static class SanctionedPowerPlans
{
    /// <summary>
    /// Les identifiants de plans d'alimentation sanctionnés (comparaison insensible à la casse). Vide : refus par défaut.
    /// </summary>
    public static readonly IReadOnlyList<string> All = new List<string>().AsReadOnly();
}
