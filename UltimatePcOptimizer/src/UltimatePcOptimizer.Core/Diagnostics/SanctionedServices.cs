namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Liste blanche officielle des services Windows que l'assistant élevé est autorisé à MODIFIER
/// (changement de type de démarrage), appliquée à la frontière d'élévation par
/// <see cref="ElevatedServiceScreen"/>. Pendant exactement comme <see cref="SanctionedRegistryKeys"/>
/// pour le registre : défense en profondeur par liste blanche de noms.
///
/// <para><b>Honnêteté (fiche 00 / moindre privilège, fiche 102) :</b> REFUS PAR DÉFAUT. La liste est
/// VIDE aujourd'hui parce qu'AUCUNE règle du catalogue ne produit encore de changement de service
/// automatique (les actions sur les services restent guidées). Tant qu'elle est vide, l'assistant élevé
/// refuse TOUTE opération de service : on n'affiche donc aucune capacité de service comme opérationnelle
/// alors qu'elle ne l'est pas. Un nom n'entre ici que lorsqu'une règle revue en a réellement besoin —
/// la décision de SÛRETÉ d'une rétrogradation restant, elle, du ressort de
/// <see cref="ServiceDemotionGate"/> au moment de la planification.</para>
/// </summary>
public static class SanctionedServices
{
    /// <summary>
    /// Les noms de services sanctionnés (comparaison insensible à la casse). Vide : refus par défaut.
    /// </summary>
    public static readonly IReadOnlyList<string> All = new List<string>().AsReadOnly();
}
