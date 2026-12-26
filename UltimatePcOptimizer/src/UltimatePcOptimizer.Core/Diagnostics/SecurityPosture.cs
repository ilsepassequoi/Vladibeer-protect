namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>A single application-security guarantee (spec fiche 102).</summary>
public sealed record SecurityGuarantee(string Title, string Detail);

/// <summary>
/// The application's own security guarantees (spec fiche 102 — sécurité applicative),
/// surfaced for transparency so the user can verify how the tool behaves. These are
/// invariants the codebase upholds (read-only by default, reversible changes, least
/// privilege, no arbitrary shell, no telemetry). Pure data, unit-tested.
/// </summary>
public static class SecurityPosture
{
    public static IReadOnlyList<SecurityGuarantee> Guarantees { get; } = new[]
    {
        new SecurityGuarantee("Lecture seule par défaut",
            "Le diagnostic ne modifie aucun paramètre ; rien n'est appliqué sans validation."),
        new SecurityGuarantee("Changements réversibles",
            "La valeur précédente est sauvegardée avant chaque modification ; restauration sélective possible."),
        new SecurityGuarantee("Moindre privilège",
            "L'interface tourne en utilisateur standard ; l'élévation n'est demandée qu'au besoin."),
        new SecurityGuarantee("Pas de commande arbitraire",
            "Les changements sont typés et validés ; aucun shell construit à partir de texte."),
        new SecurityGuarantee("Données locales, pas de télémétrie",
            "Journaux, sauvegardes, historique et préférences restent sur la machine."),
    };
}
