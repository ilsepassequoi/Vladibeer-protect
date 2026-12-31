using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Applique le confinement des SERVICES À LA FRONTIÈRE D'ÉLÉVATION, juste avant que le composant élevé
/// n'applique un lot (fiches 09/10, moindre privilège) — le pendant de <see cref="ElevatedRegistryScreen"/>
/// pour les opérations <see cref="ChangeKind.ServiceStartType"/>. Le lot a pu être sérialisé puis transiter
/// ou être altéré : l'assistant élevé ne doit changer le type de démarrage que d'un service dont le nom est
/// sur la liste blanche. Toute opération de service visant un nom non sanctionné est écartée du lot AVANT
/// application.
///
/// <para>Les opérations non-service (registre, plan d'alimentation, tâches planifiées, éléments de
/// démarrage) sont hors du périmètre de cette garde : le registre a <see cref="ElevatedRegistryScreen"/>,
/// et elles sont laissées passer ici sans jugement de service.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> ne touche rien ; décide seulement ce que l'assistant élevé est
/// autorisé à appliquer. En cas de doute, refuse. Comme <see cref="SanctionedServices.All"/> est vide
/// aujourd'hui, toute opération de service est écartée (refus par défaut) — la sûreté d'une rétrogradation
/// reste décidée par <see cref="ServiceDemotionGate"/> à la planification.</para>
/// </summary>
public static class ElevatedServiceScreen
{
    /// <summary>Filtre un lot contre la liste blanche officielle <see cref="SanctionedServices.All"/>.</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request)
        => Screen(request, SanctionedServices.All);

    /// <summary>Filtre un lot contre une liste de services sanctionnés fournie (insensible à la casse).</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedServices)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(sanctionedServices);

        var sanctioned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in sanctionedServices)
            if (!string.IsNullOrWhiteSpace(s)) sanctioned.Add(s.Trim());

        var screens = new List<ElevatedOpScreen>();
        var accepted = new List<ElevatedChangeRequest>();
        var refused = new List<ElevatedChangeRequest>();

        foreach (var op in request.Operations)
        {
            if (op.Kind != ChangeKind.ServiceStartType)
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, null,
                    "Opération non-service : hors du périmètre du confinement de services (contrôlée ailleurs)."));
                accepted.Add(op);
                continue;
            }

            var name = (op.Target ?? string.Empty).Trim();
            if (name.Length > 0 && sanctioned.Contains(name))
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, name,
                    "Service sanctionné : application autorisée."));
                accepted.Add(op);
            }
            else
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.RefuseUnsanctionedService, null,
                    $"Service non sanctionné (« {name} ») : opération écartée avant application."));
                refused.Add(op);
            }
        }

        return new ElevatedBatchScreen(screens, accepted, refused);
    }

    /// <summary>
    /// Renvoie une copie du lot ne contenant que les opérations autorisées (confinement officiel des
    /// services), en conservant <c>SessionId</c> et <c>Schema</c>.
    /// </summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request)
        => Confine(request, SanctionedServices.All);

    /// <summary>Variante de <see cref="Confine(ElevatedBatchRequest)"/> avec une liste de services fournie.</summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedServices)
    {
        var screen = Screen(request, sanctionedServices);
        return request with { Operations = screen.Accepted };
    }
}
