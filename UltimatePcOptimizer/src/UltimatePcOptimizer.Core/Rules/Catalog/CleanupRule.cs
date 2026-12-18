using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 29 — safe temporary cleanup. Raises a finding when a meaningful amount
/// of temp data can be recovered, with a GUIDED recommendation (this version previews
/// only; deletion is a separate, confirmed step). The spec is explicit that freeing
/// space does not raise FPS (fiche 30), so the wording says so.
/// </summary>
public sealed class CleanupRule : IOptimizationRule
{
    public string Id => "WIN.CLEANUP_TEMP";
    public int Version => 1;
    public string Title => "Espace temporaire récupérable";

    /// <summary>Only surface when at least this much is recoverable.</summary>
    public const long MinRecoverableBytes = 512L * 1024 * 1024; // 512 MiB

    public RuleResult Evaluate(RuleContext context)
    {
        var scan = context.Inventory.Cleanup;
        var recoverable = scan.RecoverableBytes;
        if (recoverable < MinRecoverableBytes)
            return RuleResult.NotApplicable($"Peu d'espace temporaire récupérable ({Mib(recoverable)} Mio).");

        var finding = new AuditFinding(
            Id,
            $"{Gib(recoverable):F1} Gio de fichiers temporaires récupérables",
            $"Un nettoyage sûr peut libérer environ {Gib(recoverable):F1} Gio (fichiers temporaires non " +
            "verrouillés et non récents). Cela libère de l'espace disque mais n'augmente pas les FPS. " +
            $"Exclus par sécurité : {Gib(scan.ExcludedBytes):F1} Gio (verrouillés ou récents).",
            FindingStatus.Probable,
            FindingCategory.SafeTuning,
            new[] { "Scan des dossiers temporaires (lecture seule)" });

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = "Nettoyer les fichiers temporaires",
            Explanation =
                "Prévisualisez les éléments puis confirmez. Seuls les fichiers temporaires non verrouillés " +
                "et non récents sont concernés ; aucun fichier personnel n'est touché.",
            ExpectedEffect = $"Environ {Gib(recoverable):F1} Gio d'espace disque libéré. Aucun gain de FPS.",
            Risk = RiskLevel.Low,
            Prerequisites = Array.Empty<string>(),
            EvidenceSources = new[] { "Scan des dossiers temporaires" },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "La suppression de fichiers temporaires n'est pas réversible : prévisualisation et " +
                           "confirmation obligatoires avant toute suppression.",
            Change = null // preview-only in this version (deletion is a separate confirmed step)
        };

        return new RuleResult { Applicable = true, Finding = finding, Recommendation = rec };
    }

    private static double Gib(long bytes) => bytes / (1024.0 * 1024 * 1024);
    private static long Mib(long bytes) => bytes / (1024 * 1024);
}
