using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 73 — encoder choice for streaming. When a streaming tool and a GPU with
/// a hardware encoder are detected, advises using that hardware encoder (NVENC / AMF /
/// Quick Sync) instead of software x264, to offload the CPU during capture. GUIDED only
/// — the setting is made in OBS; the app changes nothing and promises no specific result.
/// </summary>
public sealed class EncoderAdvisorRule : IOptimizationRule
{
    public string Id => "STREAM.ENCODER_ADVICE";
    public int Version => 1;
    public string Title => "Choix de l'encodeur de streaming";

    /// <summary>Picks the hardware encoder name for a GPU vendor, or null if unknown.</summary>
    public static string? HardwareEncoderFor(GpuInfo gpu)
    {
        var vendor = (gpu.Manufacturer.Value ?? "") + " " + (gpu.Model.Value ?? "");
        if (vendor.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase)) return "NVENC";
        if (vendor.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
            vendor.Contains("Radeon", StringComparison.OrdinalIgnoreCase)) return "AMF (AMD)";
        if (vendor.Contains("Intel", StringComparison.OrdinalIgnoreCase)) return "Quick Sync (QSV)";
        return null;
    }

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is not (UsageScenario.Streaming or UsageScenario.Mixed))
            return RuleResult.NotApplicable("Proposé pour les profils streaming/mixte (fiche 73).");

        if (context.Inventory.StreamingTools.Count == 0)
            return RuleResult.NotApplicable("Aucun logiciel de streaming détecté.");

        // Prefer a discrete GPU's encoder; fall back to any GPU with a known encoder.
        var encoder = context.Inventory.Gpus
            .Select(HardwareEncoderFor)
            .FirstOrDefault(e => e is not null);

        if (encoder is null)
            return RuleResult.NotApplicable("Aucun encodeur matériel identifié sur les GPU détectés.");

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = $"Utiliser l'encodeur matériel {encoder} dans OBS",
            Explanation =
                $"Un encodeur matériel ({encoder}) décharge le CPU de l'encodage vidéo, ce qui aide quand " +
                "le jeu et OBS tournent ensemble. À régler dans OBS : Paramètres > Sortie > Encodeur.",
            ExpectedEffect = "CPU moins sollicité pendant le stream ; plus de marge pour le jeu. Qualité à ajuster au débit.",
            Risk = RiskLevel.None,
            Prerequisites = new[] { "OBS (ou équivalent) installé", "GPU avec encodeur matériel" },
            EvidenceSources = new[] { "Logiciel de streaming détecté", "GPU détecté" },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "Revenir à l'encodeur précédent (ex. x264) dans les paramètres de sortie d'OBS.",
            Change = null // guided: configured in OBS, not by the app
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
