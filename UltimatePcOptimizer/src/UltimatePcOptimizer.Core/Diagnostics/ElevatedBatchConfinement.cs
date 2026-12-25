using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Point d'entrée UNIQUE du confinement à la frontière d'élévation (fiches 09/10, moindre privilège) :
/// compose les cinq gardes par type de changement — <see cref="ElevatedRegistryScreen"/>,
/// <see cref="ElevatedServiceScreen"/>, <see cref="ElevatedScheduledTaskScreen"/>,
/// <see cref="ElevatedStartupItemScreen"/> et <see cref="ElevatedPowerPlanScreen"/> — de sorte que CHAQUE
/// opération du lot est jugée par la garde de SON type, et aucune ne traverse sans contrôle. C'est le lot
/// sûr (`Confine`) à transmettre à l'assistant élevé.
///
/// <para><b>Couverture totale, future-proof :</b> le branchement se fait sur <see cref="ChangeKind"/> ; tout
/// type de changement qui ne correspond à AUCUNE garde (par exemple un nouveau <see cref="ChangeKind"/>
/// ajouté plus tard sans garde associée) est REFUSÉ par défaut (<see cref="ElevatedScreenDecision.RefuseUnknownChangeKind"/>),
/// jamais accepté silencieusement. Un test d'invariant vérifie que tous les <see cref="ChangeKind"/> connus
/// sont bien couverts, pour qu'un ajout futur sans garde fasse échouer la suite plutôt que d'ouvrir une faille.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> ne touche rien ; décide seulement ce que l'assistant élevé est
/// autorisé à appliquer. Comme toutes les listes blanches sont vides aujourd'hui, le confinement par défaut
/// écarte TOUTES les opérations (refus par défaut) — rien n'est appliqué dans le Core.</para>
/// </summary>
public static class ElevatedBatchConfinement
{
    /// <summary>Filtre un lot contre les listes blanches officielles de chaque type de changement.</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request)
        => Screen(request,
            SanctionedRegistryKeys.All,
            SanctionedServices.All,
            SanctionedScheduledTasks.All,
            SanctionedStartupItems.All,
            SanctionedPowerPlans.All);

    /// <summary>Filtre un lot contre des listes blanches fournies, une par type de changement.</summary>
    public static ElevatedBatchScreen Screen(
        ElevatedBatchRequest request,
        IReadOnlyList<string> sanctionedRegistryKeys,
        IReadOnlyList<string> sanctionedServices,
        IReadOnlyList<string> sanctionedScheduledTasks,
        IReadOnlyList<string> sanctionedStartupItems,
        IReadOnlyList<string> sanctionedPowerPlans)
    {
        ArgumentNullException.ThrowIfNull(request);

        var screens = new List<ElevatedOpScreen>();
        var accepted = new List<ElevatedChangeRequest>();
        var refused = new List<ElevatedChangeRequest>();

        foreach (var op in request.Operations)
        {
            var one = request with { Operations = new[] { op } };
            var opScreen = op.Kind switch
            {
                ChangeKind.RegistryValue => ElevatedRegistryScreen.Screen(one, sanctionedRegistryKeys).Screens[0],
                ChangeKind.ServiceStartType => ElevatedServiceScreen.Screen(one, sanctionedServices).Screens[0],
                ChangeKind.ScheduledTaskEnabled => ElevatedScheduledTaskScreen.Screen(one, sanctionedScheduledTasks).Screens[0],
                ChangeKind.StartupItemEnabled => ElevatedStartupItemScreen.Screen(one, sanctionedStartupItems).Screens[0],
                ChangeKind.PowerPlan => ElevatedPowerPlanScreen.Screen(one, sanctionedPowerPlans).Screens[0],
                _ => new ElevatedOpScreen(op, ElevatedScreenDecision.RefuseUnknownChangeKind, null,
                    $"Type de changement non reconnu ({op.Kind}) : aucune garde de confinement ne le couvre, " +
                    "opération écartée par sécurité (refus par défaut).")
            };

            screens.Add(opScreen);
            if (opScreen.Accepted) accepted.Add(op);
            else refused.Add(op);
        }

        return new ElevatedBatchScreen(screens, accepted, refused);
    }

    /// <summary>
    /// Renvoie une copie du lot ne contenant que les opérations autorisées par TOUTES les gardes de
    /// confinement, en conservant <c>SessionId</c> et <c>Schema</c>. C'est le lot sûr à transmettre à
    /// l'assistant élevé.
    /// </summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request)
        => request with { Operations = Screen(request).Accepted };

    /// <summary>Variante de <see cref="Confine(ElevatedBatchRequest)"/> avec des listes blanches fournies.</summary>
    public static ElevatedBatchRequest Confine(
        ElevatedBatchRequest request,
        IReadOnlyList<string> sanctionedRegistryKeys,
        IReadOnlyList<string> sanctionedServices,
        IReadOnlyList<string> sanctionedScheduledTasks,
        IReadOnlyList<string> sanctionedStartupItems,
        IReadOnlyList<string> sanctionedPowerPlans)
    {
        var screen = Screen(request, sanctionedRegistryKeys, sanctionedServices,
            sanctionedScheduledTasks, sanctionedStartupItems, sanctionedPowerPlans);
        return request with { Operations = screen.Accepted };
    }
}
