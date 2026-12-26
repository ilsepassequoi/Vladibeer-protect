using System.Linq;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Impact de dépendance d'un service. <see cref="Dependencies"/> = ce dont le service a besoin
/// (fermeture transitive via <c>DependsOn</c>) ; <see cref="Dependents"/> = ce qui cesserait de
/// fonctionner s'il s'arrêtait (fermeture transitive inverse). <see cref="Known"/> dit si le service
/// figure dans l'inventaire fourni.
/// </summary>
public sealed record ServiceImpact(
    string ServiceName,
    bool Known,
    IReadOnlyList<string> Dependencies,
    IReadOnlyList<string> Dependents);

/// <summary>
/// Calcule PUREMENT le graphe de dépendances des services, à la demande (spec fiche 26 : « graphe de
/// dépendances à la demande »). Complète <see cref="ServiceDemotionGate"/>, qui ne regarde que les
/// dépendants DIRECTS : ici on donne l'impact TRANSITIF complet, pour montrer honnêtement ce qui
/// casserait avant de toucher un service, plutôt qu'une vue partielle.
///
/// <para>Appariement des noms insensible à la casse (comme Windows), sortie déterministe triée,
/// robuste aux cycles. Une dépendance déclarée absente de l'inventaire (p. ex. un pilote) est tout de
/// même rapportée comme feuille, sans récursion — on ne tait pas une dépendance qu'on ne peut pas
/// détailler. <b>Honnêteté (fiche 00) :</b> ne lit ni ne modifie aucun service ; décrit seulement les
/// relations déclarées. La lecture réelle du gestionnaire de services est une étape Windows 🔲.</para>
/// </summary>
public static class ServiceDependencyGraph
{
    public static ServiceImpact Analyze(IReadOnlyList<ServiceEntry> services, string serviceName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(serviceName);

        var byName = new Dictionary<string, ServiceEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in services)
            if (!string.IsNullOrWhiteSpace(s.Name))
                byName[s.Name] = s;

        bool known = byName.ContainsKey(serviceName);

        // Fermeture avant : ce dont serviceName a besoin. On ne récurse que dans les services connus ;
        // les noms déclarés mais absents de l'inventaire sont rapportés comme feuilles.
        var dependencies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void VisitDependencies(string name)
        {
            if (!byName.TryGetValue(name, out var entry) || entry.DependsOn is null) return;
            foreach (var d in entry.DependsOn)
            {
                if (string.IsNullOrWhiteSpace(d)) continue;
                if (dependencies.Add(d))
                    VisitDependencies(d);
            }
        }
        VisitDependencies(serviceName);
        dependencies.Remove(serviceName); // jamais soi-même (cycle)

        // Fermeture inverse : qui dépend (transitivement) de serviceName. Limitée aux services connus,
        // seuls à déclarer des dépendances.
        var dependents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { serviceName };
        var queue = new Queue<string>();
        queue.Enqueue(serviceName);
        while (queue.Count > 0)
        {
            var target = queue.Dequeue();
            foreach (var s in services)
            {
                if (string.IsNullOrWhiteSpace(s.Name) || s.DependsOn is null) continue;
                if (s.DependsOn.Any(d => string.Equals(d, target, StringComparison.OrdinalIgnoreCase))
                    && seen.Add(s.Name))
                {
                    dependents.Add(s.Name);
                    queue.Enqueue(s.Name);
                }
            }
        }
        dependents.Remove(serviceName);

        return new ServiceImpact(
            serviceName,
            known,
            dependencies.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
            dependents.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList());
    }
}
