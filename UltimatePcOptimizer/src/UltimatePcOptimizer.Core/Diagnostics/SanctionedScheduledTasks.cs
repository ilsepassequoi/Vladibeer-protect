namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Liste blanche officielle des tâches planifiées Windows que l'assistant élevé est autorisé à ACTIVER
/// ou DÉSACTIVER (opérations <see cref="UltimatePcOptimizer.Core.Models.ChangeKind.ScheduledTaskEnabled"/>),
/// appliquée à la frontière d'élévation par <see cref="ElevatedScheduledTaskScreen"/>. Pendant exact de
/// <see cref="SanctionedServices"/> et <see cref="SanctionedRegistryKeys"/> : défense en profondeur par
/// liste blanche de chemins de tâches.
///
/// <para><b>Honnêteté (fiche 00 / moindre privilège, fiche 102) :</b> REFUS PAR DÉFAUT. La liste est VIDE
/// aujourd'hui parce qu'AUCUNE règle du catalogue ne produit encore de bascule automatique de tâche
/// planifiée (ces actions restent guidées). Tant qu'elle est vide, l'assistant élevé refuse TOUTE opération
/// de tâche planifiée : on n'affiche donc aucune capacité comme opérationnelle alors qu'elle ne l'est pas.
/// Un chemin de tâche n'entre ici que lorsqu'une règle revue en a réellement besoin.</para>
/// </summary>
public static class SanctionedScheduledTasks
{
    /// <summary>
    /// Les chemins de tâches planifiées sanctionnés (comparaison insensible à la casse). Vide : refus par défaut.
    /// </summary>
    public static readonly IReadOnlyList<string> All = new List<string>().AsReadOnly();
}
