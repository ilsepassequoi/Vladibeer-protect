using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Applique le confinement des TÂCHES PLANIFIÉES À LA FRONTIÈRE D'ÉLÉVATION, juste avant que le composant
/// élevé n'applique un lot (fiches 09/10, moindre privilège) — le pendant de
/// <see cref="ElevatedRegistryScreen"/> et de <see cref="ElevatedServiceScreen"/> pour les opérations
/// <see cref="ChangeKind.ScheduledTaskEnabled"/>. Le lot a pu être sérialisé puis transiter ou être altéré :
/// l'assistant élevé ne doit activer ou désactiver que les tâches dont le chemin est sur la liste blanche.
/// Toute opération de tâche visant un chemin non sanctionné est écartée du lot AVANT application.
///
/// <para>Les opérations non-tâche (registre, services, plan d'alimentation, éléments de démarrage) sont
/// hors du périmètre de cette garde : le registre a <see cref="ElevatedRegistryScreen"/>, les services
/// <see cref="ElevatedServiceScreen"/>, et elles sont laissées passer ici sans jugement de tâche.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> ne touche rien ; décide seulement ce que l'assistant élevé est
/// autorisé à appliquer. En cas de doute, refuse. Comme <see cref="SanctionedScheduledTasks.All"/> est vide
/// aujourd'hui, toute opération de tâche planifiée est écartée (refus par défaut).</para>
/// </summary>
public static class ElevatedScheduledTaskScreen
{
    /// <summary>Filtre un lot contre la liste blanche officielle <see cref="SanctionedScheduledTasks.All"/>.</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request)
        => Screen(request, SanctionedScheduledTasks.All);

    /// <summary>Filtre un lot contre une liste de tâches sanctionnées fournie (insensible à la casse).</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedTasks)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(sanctionedTasks);

        var sanctioned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in sanctionedTasks)
            if (!string.IsNullOrWhiteSpace(t)) sanctioned.Add(t.Trim());

        var screens = new List<ElevatedOpScreen>();
        var accepted = new List<ElevatedChangeRequest>();
        var refused = new List<ElevatedChangeRequest>();

        foreach (var op in request.Operations)
        {
            if (op.Kind != ChangeKind.ScheduledTaskEnabled)
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, null,
                    "Opération non-tâche : hors du périmètre du confinement de tâches planifiées (contrôlée ailleurs)."));
                accepted.Add(op);
                continue;
            }

            var path = (op.Target ?? string.Empty).Trim();
            if (path.Length > 0 && sanctioned.Contains(path))
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, path,
                    "Tâche planifiée sanctionnée : application autorisée."));
                accepted.Add(op);
            }
            else
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.RefuseUnsanctionedScheduledTask, null,
                    $"Tâche planifiée non sanctionnée (« {path} ») : opération écartée avant application."));
                refused.Add(op);
            }
        }

        return new ElevatedBatchScreen(screens, accepted, refused);
    }

    /// <summary>
    /// Renvoie une copie du lot ne contenant que les opérations autorisées (confinement officiel des
    /// tâches planifiées), en conservant <c>SessionId</c> et <c>Schema</c>.
    /// </summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request)
        => Confine(request, SanctionedScheduledTasks.All);

    /// <summary>Variante de <see cref="Confine(ElevatedBatchRequest)"/> avec une liste de tâches fournie.</summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedTasks)
    {
        var screen = Screen(request, sanctionedTasks);
        return request with { Operations = screen.Accepted };
    }
}
