using System.Linq;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Impact complet d'une rétrogradation de service : la décision de sûreté ET le rayon d'effet.
/// <see cref="EnabledTransitiveDependents"/> est le sous-ensemble des dépendants transitifs
/// actuellement ACTIFS (non désactivés) — ceux qui seraient réellement concernés.
/// </summary>
public sealed record ServiceChangeImpact(
    string ServiceName,
    ServiceDemotionVerdict Demotion,
    IReadOnlyList<string> TransitiveDependencies,
    IReadOnlyList<string> TransitiveDependents,
    IReadOnlyList<string> EnabledTransitiveDependents,
    string Summary);

/// <summary>
/// Compose PUREMENT <see cref="ServiceDemotionGate"/> (est-ce permis ?) et
/// <see cref="ServiceDependencyGraph"/> (que casserait-on ?) en un seul rapport, pour présenter
/// honnêtement une rétrogradation avant toute écriture (spec fiches 26/33). Le portail de
/// rétrogradation ne regarde que les dépendants DIRECTS ; ici on ajoute la valeur manquante : parmi les
/// dépendants TRANSITIFS, lesquels sont actuellement ACTIFS (donc réellement concernés).
///
/// <para><b>Honnêteté (fiche 00) :</b> ne lit ni ne modifie aucun service, décrit seulement. Les
/// dépendants rétrogradés en « Manuel » restent démarrables à la demande — « concerné » ne veut pas
/// dire « cassé ». L'écriture réelle reste une étape Windows 🔲.</para>
/// </summary>
public static class ServiceChangeImpactAnalyzer
{
    private static bool IsDisabled(string? startType) =>
        !string.IsNullOrWhiteSpace(startType) &&
        startType.Contains("disab", StringComparison.OrdinalIgnoreCase);

    public static ServiceChangeImpact Analyze(ServiceEntry service, IReadOnlyList<ServiceEntry> allServices)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(allServices);

        var demotion = ServiceDemotionGate.EvaluateDemotion(service, allServices);
        var graph = ServiceDependencyGraph.Analyze(allServices, service.Name);

        var byName = new Dictionary<string, ServiceEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in allServices)
            if (!string.IsNullOrWhiteSpace(s.Name))
                byName[s.Name] = s;

        var enabledDependents = graph.Dependents
            .Where(name => byName.TryGetValue(name, out var e) && !IsDisabled(e.StartType))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        string verdict = demotion.Decision == ServiceDemotionDecision.Allowed
            ? "Rétrogradation autorisée"
            : "Rétrogradation refusée";

        string radius = graph.Dependents.Count == 0
            ? "aucun service n'en dépend."
            : $"{graph.Dependents.Count} service(s) en dépendent (transitivement), dont {enabledDependents.Count} " +
              "actuellement actif(s) ; rétrogradés en « Manuel », ils le redémarreront à la demande.";

        string summary = $"{verdict} pour « {service.DisplayName} » : {radius}";

        return new ServiceChangeImpact(
            service.Name,
            demotion,
            graph.Dependencies,
            graph.Dependents,
            enabledDependents,
            summary);
    }
}
