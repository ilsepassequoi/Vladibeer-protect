using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Applique le confinement des ÉLÉMENTS DE DÉMARRAGE À LA FRONTIÈRE D'ÉLÉVATION, juste avant que le
/// composant élevé n'applique un lot (fiches 09/10, moindre privilège) — le pendant de
/// <see cref="ElevatedRegistryScreen"/>, <see cref="ElevatedServiceScreen"/> et
/// <see cref="ElevatedScheduledTaskScreen"/> pour les opérations <see cref="ChangeKind.StartupItemEnabled"/>.
/// Le lot a pu être sérialisé puis transiter ou être altéré : l'assistant élevé ne doit activer ou désactiver
/// que les éléments de démarrage dont l'identifiant est sur la liste blanche. Toute opération visant un
/// identifiant non sanctionné est écartée du lot AVANT application.
///
/// <para>Les opérations non-démarrage (registre, services, tâches planifiées, plan d'alimentation) sont hors
/// du périmètre de cette garde : chacune a sa propre garde, et elles sont laissées passer ici sans jugement
/// d'élément de démarrage.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> ne touche rien ; décide seulement ce que l'assistant élevé est
/// autorisé à appliquer. En cas de doute, refuse. Comme <see cref="SanctionedStartupItems.All"/> est vide
/// aujourd'hui, toute opération d'élément de démarrage est écartée (refus par défaut).</para>
/// </summary>
public static class ElevatedStartupItemScreen
{
    /// <summary>Filtre un lot contre la liste blanche officielle <see cref="SanctionedStartupItems.All"/>.</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request)
        => Screen(request, SanctionedStartupItems.All);

    /// <summary>Filtre un lot contre une liste d'éléments sanctionnés fournie (insensible à la casse).</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedItems)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(sanctionedItems);

        var sanctioned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in sanctionedItems)
            if (!string.IsNullOrWhiteSpace(item)) sanctioned.Add(item.Trim());

        var screens = new List<ElevatedOpScreen>();
        var accepted = new List<ElevatedChangeRequest>();
        var refused = new List<ElevatedChangeRequest>();

        foreach (var op in request.Operations)
        {
            if (op.Kind != ChangeKind.StartupItemEnabled)
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, null,
                    "Opération non-démarrage : hors du périmètre du confinement d'éléments de démarrage (contrôlée ailleurs)."));
                accepted.Add(op);
                continue;
            }

            var id = (op.Target ?? string.Empty).Trim();
            if (id.Length > 0 && sanctioned.Contains(id))
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, id,
                    "Élément de démarrage sanctionné : application autorisée."));
                accepted.Add(op);
            }
            else
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.RefuseUnsanctionedStartupItem, null,
                    $"Élément de démarrage non sanctionné (« {id} ») : opération écartée avant application."));
                refused.Add(op);
            }
        }

        return new ElevatedBatchScreen(screens, accepted, refused);
    }

    /// <summary>
    /// Renvoie une copie du lot ne contenant que les opérations autorisées (confinement officiel des
    /// éléments de démarrage), en conservant <c>SessionId</c> et <c>Schema</c>.
    /// </summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request)
        => Confine(request, SanctionedStartupItems.All);

    /// <summary>Variante de <see cref="Confine(ElevatedBatchRequest)"/> avec une liste d'éléments fournie.</summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedItems)
    {
        var screen = Screen(request, sanctionedItems);
        return request with { Operations = screen.Accepted };
    }
}
