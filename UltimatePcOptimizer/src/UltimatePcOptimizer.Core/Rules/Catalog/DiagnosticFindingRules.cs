using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 46 — storage SMART health. Read-only finding: if a drive reports a
/// SMART status other than OK/healthy, raise a stability/security finding. Never
/// an automatic action — disk issues need user attention and backup first.
/// </summary>
public sealed class SmartHealthRule : IOptimizationRule
{
    public string Id => "STORAGE.SMART_HEALTH";
    public int Version => 1;
    public string Title => "État SMART des disques";

    public RuleResult Evaluate(RuleContext context)
    {
        var bad = context.Inventory.Storage.FirstOrDefault(d =>
            d.SmartStatus.IsAvailable &&
            !IsHealthy(d.SmartStatus.Value!));

        if (bad is null)
            return RuleResult.NotApplicable("Aucun disque ne signale d'état SMART dégradé (ou SMART indisponible).");

        var model = bad.Model.IsAvailable ? bad.Model.Value! : "Disque";
        var finding = new AuditFinding(
            Id,
            $"{model} : état SMART « {bad.SmartStatus.Value} »",
            "Un état SMART dégradé peut provoquer des saccades, des blocages ou une perte de données. " +
            "Sauvegardez vos données importantes et vérifiez le disque avec l'outil du constructeur.",
            FindingStatus.Confirmed,
            FindingCategory.Stability,
            new[] { bad.SmartStatus.Source });

        return new RuleResult { Applicable = true, Finding = finding };
    }

    private static bool IsHealthy(string status) =>
        status.Contains("ok", StringComparison.OrdinalIgnoreCase) ||
        status.Contains("health", StringComparison.OrdinalIgnoreCase) ||
        status.Contains("sain", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Spec fiche 44 — memory pressure. Finding when available memory is a small
/// fraction of total, which points to paging and stutter. No automatic change:
/// "libérer la RAM" placebo tools are explicitly out of scope (avant-propos).
/// </summary>
public sealed class MemoryPressureRule : IOptimizationRule
{
    public string Id => "MEM.PRESSURE";
    public int Version => 1;
    public string Title => "Pression mémoire";

    /// <summary>Flag when less than this fraction of RAM is available.</summary>
    public const double LowAvailableFraction = 0.10;

    public RuleResult Evaluate(RuleContext context)
    {
        var mem = context.Inventory.Memory;
        if (!mem.TotalBytes.IsAvailable || !mem.AvailableBytes.IsAvailable)
            return RuleResult.NotApplicable("Capacité ou mémoire disponible non mesurées.");

        var total = mem.TotalBytes.Value;
        var avail = mem.AvailableBytes.Value;
        if (total <= 0)
            return RuleResult.NotApplicable("Capacité mémoire invalide.");

        var fraction = (double)avail / total;
        if (fraction >= LowAvailableFraction)
            return RuleResult.NotApplicable($"Mémoire disponible suffisante ({fraction:P0}).");

        var finding = new AuditFinding(
            Id,
            $"Mémoire disponible faible ({fraction:P0})",
            "Peu de mémoire libre favorise la pagination et des micro-saccades. " +
            "Fermez les applications gourmandes en arrière-plan ou envisagez plus de RAM. " +
            "Aucun « nettoyeur de RAM » n'est appliqué : ces outils n'apportent pas de gain mesurable.",
            FindingStatus.Probable,
            FindingCategory.Bottleneck,
            new[] { mem.AvailableBytes.Source, mem.TotalBytes.Source });

        return new RuleResult { Applicable = true, Finding = finding };
    }
}

/// <summary>
/// Spec fiche 53 — NVIDIA presence. Informational: reports whether an NVIDIA GPU
/// and driver were detected, so NVIDIA-specific pages know what is available
/// instead of pretending features exist (fiche 00 règle de vérité).
/// </summary>
public sealed class NvidiaPresenceRule : IOptimizationRule
{
    public string Id => "GPU.NVIDIA_PRESENCE";
    public int Version => 1;
    public string Title => "Détection NVIDIA";

    public RuleResult Evaluate(RuleContext context)
    {
        var nvidia = context.Inventory.Gpus.FirstOrDefault(g => g.IsNvidia);
        if (nvidia is null)
            return RuleResult.NotApplicable("Aucun GPU NVIDIA détecté : les pages NVIDIA resteront désactivées.");

        var model = nvidia.Model.IsAvailable ? nvidia.Model.Value! : "GPU NVIDIA";
        var driver = nvidia.DriverVersion.IsAvailable ? nvidia.DriverVersion.Value! : "version inconnue";

        var finding = new AuditFinding(
            Id,
            $"GPU NVIDIA détecté : {model} (pilote {driver})",
            "Les profils et réglages NVIDIA sont disponibles. Aucune mise à jour de pilote n'est imposée.",
            FindingStatus.Normal,
            FindingCategory.Informational,
            new[] { nvidia.Model.Source, nvidia.DriverVersion.Source });

        return new RuleResult { Applicable = true, Finding = finding };
    }
}
