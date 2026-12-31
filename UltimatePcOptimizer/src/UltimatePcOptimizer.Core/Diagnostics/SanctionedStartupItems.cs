namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Liste blanche officielle des éléments de démarrage que l'assistant élevé est autorisé à ACTIVER ou
/// DÉSACTIVER (opérations <see cref="UltimatePcOptimizer.Core.Models.ChangeKind.StartupItemEnabled"/>),
/// appliquée à la frontière d'élévation par <see cref="ElevatedStartupItemScreen"/>. Pendant exact de
/// <see cref="SanctionedServices"/>, <see cref="SanctionedScheduledTasks"/> et
/// <see cref="SanctionedRegistryKeys"/> : défense en profondeur par liste blanche d'identifiants d'éléments
/// de démarrage.
///
/// <para><b>Honnêteté (fiche 00 / moindre privilège, fiche 102) :</b> REFUS PAR DÉFAUT. La liste est VIDE
/// aujourd'hui parce qu'AUCUNE règle du catalogue ne produit encore de bascule automatique d'élément de
/// démarrage (le tri du démarrage reste guidé — l'utilisateur garde la main, les éléments éditeur/pilote
/// n'étant jamais touchés d'office). Tant qu'elle est vide, l'assistant élevé refuse TOUTE opération
/// d'élément de démarrage : on n'affiche donc aucune capacité comme opérationnelle alors qu'elle ne l'est
/// pas. Un identifiant n'entre ici que lorsqu'une règle revue en a réellement besoin.</para>
/// </summary>
public static class SanctionedStartupItems
{
    /// <summary>
    /// Les identifiants d'éléments de démarrage sanctionnés (comparaison insensible à la casse). Vide : refus par défaut.
    /// </summary>
    public static readonly IReadOnlyList<string> All = new List<string>().AsReadOnly();
}
