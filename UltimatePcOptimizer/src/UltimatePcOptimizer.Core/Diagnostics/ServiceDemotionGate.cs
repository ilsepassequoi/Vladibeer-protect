using System.Linq;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Décision du portail de rétrogradation d'un service.</summary>
public enum ServiceDemotionDecision { Allowed, Refused }

/// <summary>Raison de la décision.</summary>
public enum ServiceDemotionReason
{
    /// <summary>Rétrogradation Auto → Manuel autorisée.</summary>
    Ok,
    /// <summary>Service Microsoft / pilote / sécurité : jamais touché.</summary>
    ProtectedOwner,
    /// <summary>Propriétaire inconnu : on ne se porte pas garant, donc on refuse par prudence.</summary>
    UnknownOwner,
    /// <summary>Démarrage Boot/System (critique au démarrage) : jamais touché.</summary>
    BootCritical,
    /// <summary>Le service n'est pas en démarrage automatique : rien à rétrograder.</summary>
    NotAutoStart
}

/// <summary>Verdict de <see cref="ServiceDemotionGate.EvaluateDemotion"/>.</summary>
public sealed record ServiceDemotionVerdict(
    ServiceDemotionDecision Decision,
    ServiceDemotionReason Reason,
    bool HasEnabledDependents,
    string Explanation);

/// <summary>
/// Portail PUR de sûreté pour « passer un service de Automatique à Manuel » (spec fiches 26/33). Là où
/// <see cref="Rules.Catalog.ServicePolicyRule"/> fait SURFACE des candidats (constat guidé), ce portail
/// valide une rétrogradation PRÉCISE avant toute écriture, en appliquant la politique de sûreté : seuls
/// les services TIERS, jamais les composants Microsoft / pilotes / sécurité, jamais un démarrage
/// Boot/System, et uniquement vers « Manuel » (jamais « Désactivé », pour rester réversible et laisser
/// le démarrage à la demande).
///
/// <para><b>Honnêteté (fiche 00) :</b> l'écriture réelle du type de démarrage est une étape Windows
/// privilégiée 🔲 ; ce portail ne fait que décider. Il signale aussi la présence de services dépendants
/// (ils resteront démarrables à la demande, mais peuvent démarrer un peu plus tard). En cas de doute
/// (propriétaire inconnu), il refuse.</para>
/// </summary>
public static class ServiceDemotionGate
{
    private static bool IsAutoStart(string? startType) =>
        !string.IsNullOrWhiteSpace(startType) &&
        startType.Contains("auto", StringComparison.OrdinalIgnoreCase);

    private static bool IsBootOrSystem(string? startType) =>
        !string.IsNullOrWhiteSpace(startType) &&
        (startType.Contains("boot", StringComparison.OrdinalIgnoreCase) ||
         startType.Contains("system", StringComparison.OrdinalIgnoreCase));

    private static bool IsDisabled(string? startType) =>
        !string.IsNullOrWhiteSpace(startType) &&
        startType.Contains("disab", StringComparison.OrdinalIgnoreCase);

    /// <summary>Décide si <paramref name="service"/> peut passer de Automatique à Manuel.</summary>
    public static ServiceDemotionVerdict EvaluateDemotion(
        ServiceEntry service, IReadOnlyList<ServiceEntry> allServices)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(allServices);

        bool hasDependents = HasEnabledDependents(service, allServices);

        // 1. Propriétaire protégé / inconnu.
        switch (service.Owner)
        {
            case ServiceOwner.Microsoft:
            case ServiceOwner.Driver:
            case ServiceOwner.Security:
                return Refuse(ServiceDemotionReason.ProtectedOwner, hasDependents,
                    $"« {service.DisplayName} » est un composant Microsoft / pilote / sécurité : jamais rétrogradé.");
            case ServiceOwner.Unknown:
                return Refuse(ServiceDemotionReason.UnknownOwner, hasDependents,
                    $"Propriétaire de « {service.DisplayName} » inconnu : refus par prudence.");
        }

        // 2. Démarrage critique.
        if (IsBootOrSystem(service.StartType))
            return Refuse(ServiceDemotionReason.BootCritical, hasDependents,
                $"« {service.DisplayName} » démarre au niveau Boot/System (critique) : jamais rétrogradé.");

        // 3. Pas en démarrage automatique → rien à faire.
        if (!IsAutoStart(service.StartType))
            return Refuse(ServiceDemotionReason.NotAutoStart, hasDependents,
                $"« {service.DisplayName} » n'est pas en démarrage automatique ({service.StartType}) : rien à rétrograder.");

        // 4. Autorisé : tiers, non critique, en Auto → Manuel.
        string note = hasDependents
            ? $"Rétrogradation de « {service.DisplayName} » en « Manuel » autorisée. Des services en dépendent : " +
              "ils le démarreront à la demande (peut-être un peu plus tard). Réversible dans services.msc."
            : $"Rétrogradation de « {service.DisplayName} » en « Manuel » autorisée. Réversible dans services.msc.";
        return new ServiceDemotionVerdict(ServiceDemotionDecision.Allowed, ServiceDemotionReason.Ok, hasDependents, note);
    }

    private static bool HasEnabledDependents(ServiceEntry service, IReadOnlyList<ServiceEntry> allServices) =>
        allServices.Any(other =>
            !ReferenceEquals(other, service) &&
            !string.Equals(other.Name, service.Name, StringComparison.OrdinalIgnoreCase) &&
            !IsDisabled(other.StartType) &&
            other.DependsOn is not null &&
            other.DependsOn.Any(d => string.Equals(d, service.Name, StringComparison.OrdinalIgnoreCase)));

    private static ServiceDemotionVerdict Refuse(ServiceDemotionReason reason, bool hasDependents, string explanation) =>
        new(ServiceDemotionDecision.Refused, reason, hasDependents, explanation);
}
