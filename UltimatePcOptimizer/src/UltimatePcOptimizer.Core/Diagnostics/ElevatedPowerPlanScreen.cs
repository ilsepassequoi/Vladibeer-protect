using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Applique le confinement des PLANS D'ALIMENTATION À LA FRONTIÈRE D'ÉLÉVATION, juste avant que le composant
/// élevé n'applique un lot (fiches 09/10, moindre privilège) — le pendant de
/// <see cref="ElevatedRegistryScreen"/>, <see cref="ElevatedServiceScreen"/>,
/// <see cref="ElevatedScheduledTaskScreen"/> et <see cref="ElevatedStartupItemScreen"/> pour les opérations
/// <see cref="ChangeKind.PowerPlan"/>. Avec cette garde, les CINQ types de changement élevé
/// (<see cref="ChangeKind"/>) sont désormais confinés par liste blanche à la frontière. Le lot a pu être
/// sérialisé puis transiter ou être altéré : l'assistant élevé ne doit activer qu'un plan d'alimentation
/// dont l'identifiant (GUID ou nom de schéma) est sur la liste blanche. Toute opération visant un plan non
/// sanctionné est écartée du lot AVANT application.
///
/// <para>Les opérations non-alimentation (registre, services, tâches planifiées, éléments de démarrage) sont
/// hors du périmètre de cette garde : chacune a sa propre garde, et elles sont laissées passer ici sans
/// jugement de plan d'alimentation.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> ne touche rien ; décide seulement ce que l'assistant élevé est
/// autorisé à appliquer. En cas de doute, refuse. Comme <see cref="SanctionedPowerPlans.All"/> est vide
/// aujourd'hui, toute opération de plan d'alimentation est écartée (refus par défaut).</para>
/// </summary>
public static class ElevatedPowerPlanScreen
{
    /// <summary>Filtre un lot contre la liste blanche officielle <see cref="SanctionedPowerPlans.All"/>.</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request)
        => Screen(request, SanctionedPowerPlans.All);

    /// <summary>Filtre un lot contre une liste de plans sanctionnés fournie (insensible à la casse).</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedPlans)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(sanctionedPlans);

        var sanctioned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var plan in sanctionedPlans)
            if (!string.IsNullOrWhiteSpace(plan)) sanctioned.Add(plan.Trim());

        var screens = new List<ElevatedOpScreen>();
        var accepted = new List<ElevatedChangeRequest>();
        var refused = new List<ElevatedChangeRequest>();

        foreach (var op in request.Operations)
        {
            if (op.Kind != ChangeKind.PowerPlan)
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, null,
                    "Opération non-alimentation : hors du périmètre du confinement de plans d'alimentation (contrôlée ailleurs)."));
                accepted.Add(op);
                continue;
            }

            var id = (op.Target ?? string.Empty).Trim();
            if (id.Length > 0 && sanctioned.Contains(id))
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, id,
                    "Plan d'alimentation sanctionné : application autorisée."));
                accepted.Add(op);
            }
            else
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.RefuseUnsanctionedPowerPlan, null,
                    $"Plan d'alimentation non sanctionné (« {id} ») : opération écartée avant application."));
                refused.Add(op);
            }
        }

        return new ElevatedBatchScreen(screens, accepted, refused);
    }

    /// <summary>
    /// Renvoie une copie du lot ne contenant que les opérations autorisées (confinement officiel des plans
    /// d'alimentation), en conservant <c>SessionId</c> et <c>Schema</c>.
    /// </summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request)
        => Confine(request, SanctionedPowerPlans.All);

    /// <summary>Variante de <see cref="Confine(ElevatedBatchRequest)"/> avec une liste de plans fournie.</summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedPlans)
    {
        var screen = Screen(request, sanctionedPlans);
        return request with { Operations = screen.Accepted };
    }
}
