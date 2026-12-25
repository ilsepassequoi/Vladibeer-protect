using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Décision de filtrage d'une opération élevée vis-à-vis du confinement registre.</summary>
public enum ElevatedScreenDecision
{
    /// <summary>Opération autorisée (cible de registre sanctionnée, ou opération hors périmètre registre).</summary>
    Accept,
    /// <summary>Écriture de registre visant une clé non sanctionnée : écartée avant application.</summary>
    RefuseUnsanctionedRegistryKey,
    /// <summary>Opération de service visant un service non sanctionné : écartée avant application (voir <see cref="ElevatedServiceScreen"/>).</summary>
    RefuseUnsanctionedService,
    /// <summary>Opération de tâche planifiée visant une tâche non sanctionnée : écartée avant application (voir <see cref="ElevatedScheduledTaskScreen"/>).</summary>
    RefuseUnsanctionedScheduledTask,
    /// <summary>Opération d'élément de démarrage visant un élément non sanctionné : écartée avant application (voir <see cref="ElevatedStartupItemScreen"/>).</summary>
    RefuseUnsanctionedStartupItem,
    /// <summary>Opération de plan d'alimentation visant un plan non sanctionné : écartée avant application (voir <see cref="ElevatedPowerPlanScreen"/>).</summary>
    RefuseUnsanctionedPowerPlan,
    /// <summary>Type de changement non reconnu (aucune garde de confinement ne le couvre) : écarté par sécurité (voir <see cref="ElevatedBatchConfinement"/>).</summary>
    RefuseUnknownChangeKind
}

/// <summary>Filtrage d'une opération élevée.</summary>
public sealed record ElevatedOpScreen(
    ElevatedChangeRequest Operation,
    ElevatedScreenDecision Decision,
    string? MatchedKey,
    string Explanation)
{
    public bool Accepted => Decision == ElevatedScreenDecision.Accept;
}

/// <summary>Résultat du filtrage d'un lot élevé : le détail par opération et les deux partitions.</summary>
public sealed record ElevatedBatchScreen(
    IReadOnlyList<ElevatedOpScreen> Screens,
    IReadOnlyList<ElevatedChangeRequest> Accepted,
    IReadOnlyList<ElevatedChangeRequest> Refused)
{
    /// <summary>Vrai si aucune opération n'a été écartée.</summary>
    public bool AllAccepted => Refused.Count == 0;

    /// <summary>Vrai s'il reste au moins une opération applicable.</summary>
    public bool AnyAccepted => Accepted.Count > 0;
}

/// <summary>
/// Applique le confinement registre (<see cref="RegistryWriteTargetPolicy"/> +
/// <see cref="SanctionedRegistryKeys"/>) À LA FRONTIÈRE D'ÉLÉVATION, juste avant que le composant
/// élevé n'applique un lot (fiches 09/10, moindre privilège). Là où un invariant de tests garantit
/// que le CATALOGUE ne produit que des cibles sanctionnées, cette garde protège l'EXÉCUTION : le lot
/// a été sérialisé et a pu transiter ou être altéré, donc l'assistant élevé ne doit écrire une valeur
/// de registre que si sa cible tombe dans une clé sanctionnée. Toute autre écriture est écartée du lot
/// AVANT application.
///
/// <para>Les opérations non-registre (services, plan d'alimentation, tâches planifiées, éléments de
/// démarrage) sont hors du périmètre de cette garde — elles ont leurs propres contrôles (p. ex.
/// <see cref="ServiceDemotionGate"/>) — et sont laissées passer ici sans jugement de clé.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> ne touche rien ; décide seulement ce que l'assistant élevé est
/// autorisé à appliquer. En cas de doute, refuse (l'opération est écartée, pas appliquée).</para>
/// </summary>
public static class ElevatedRegistryScreen
{
    /// <summary>Filtre un lot contre la liste blanche officielle <see cref="SanctionedRegistryKeys.All"/>.</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request)
        => Screen(request, SanctionedRegistryKeys.All);

    /// <summary>Filtre un lot contre une liste de clés sanctionnées fournie.</summary>
    public static ElevatedBatchScreen Screen(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedKeys)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(sanctionedKeys);

        var screens = new List<ElevatedOpScreen>();
        var accepted = new List<ElevatedChangeRequest>();
        var refused = new List<ElevatedChangeRequest>();

        foreach (var op in request.Operations)
        {
            if (op.Kind != ChangeKind.RegistryValue)
            {
                var pass = new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, null,
                    "Opération non-registre : hors du périmètre du confinement de clés (contrôlée ailleurs).");
                screens.Add(pass);
                accepted.Add(op);
                continue;
            }

            var decision = RegistryWriteTargetPolicy.Evaluate(op.Target, sanctionedKeys);
            if (decision.IsSafe)
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.Accept, decision.MatchedPrefix,
                    "Cible de registre sanctionnée : application autorisée."));
                accepted.Add(op);
            }
            else
            {
                screens.Add(new ElevatedOpScreen(op, ElevatedScreenDecision.RefuseUnsanctionedRegistryKey, null,
                    $"Cible de registre non sanctionnée ({decision.Verdict}) : opération écartée avant application."));
                refused.Add(op);
            }
        }

        return new ElevatedBatchScreen(screens, accepted, refused);
    }

    /// <summary>
    /// Renvoie une copie du lot ne contenant que les opérations autorisées (confinement officiel),
    /// en conservant <c>SessionId</c> et <c>Schema</c>. C'est le lot sûr à transmettre à l'assistant.
    /// </summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request)
        => Confine(request, SanctionedRegistryKeys.All);

    /// <summary>Variante de <see cref="Confine(ElevatedBatchRequest)"/> avec une liste de clés fournie.</summary>
    public static ElevatedBatchRequest Confine(ElevatedBatchRequest request, IReadOnlyList<string> sanctionedKeys)
    {
        var screen = Screen(request, sanctionedKeys);
        return request with { Operations = screen.Accepted };
    }
}
