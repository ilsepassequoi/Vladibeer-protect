using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 20 — detect a generic display driver (e.g. "Microsoft Basic Display
/// Adapter", "Standard VGA"). A generic driver means no proper GPU acceleration, which
/// hurts everything graphical. Read-only finding + a GUIDED recommendation to install
/// the vendor driver; nothing is installed automatically (fiche 20/61).
/// </summary>
public sealed class GenericGpuDriverRule : IOptimizationRule
{
    public string Id => "GPU.GENERIC_DRIVER";
    public int Version => 1;
    public string Title => "Pilote d'affichage générique";

    private static readonly string[] GenericMarkers =
    {
        "basic display", "standard vga", "basic render", "microsoft basic"
    };

    public static bool IsGeneric(GpuInfo gpu)
    {
        var text = ((gpu.Model.Value ?? "") + " " + (gpu.Manufacturer.Value ?? "")).ToLowerInvariant();
        return GenericMarkers.Any(m => text.Contains(m));
    }

    public RuleResult Evaluate(RuleContext context)
    {
        var generic = context.Inventory.Gpus.FirstOrDefault(IsGeneric);
        if (generic is null)
            return RuleResult.NotApplicable("Aucun pilote d'affichage générique détecté.");

        var name = generic.Model.IsAvailable ? generic.Model.Value! : "Adaptateur d'affichage";
        var finding = new AuditFinding(
            Id,
            $"Pilote d'affichage générique : {name}",
            "Un pilote générique n'offre pas l'accélération matérielle complète : jeux, vidéo et interface " +
            "en pâtissent. Installez le pilote officiel du fabricant de votre carte graphique.",
            FindingStatus.Confirmed,
            FindingCategory.Bottleneck,
            new[] { generic.Model.Source });

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = "Installer le pilote graphique du constructeur",
            Explanation =
                "Téléchargez et installez le pilote officiel (NVIDIA / AMD / Intel) correspondant à votre " +
                "carte, depuis le site du fabricant. Un redémarrage est généralement nécessaire.",
            ExpectedEffect = "Rétablit l'accélération matérielle (gain souvent important sur une config en pilote générique).",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "Connaître le modèle exact de la carte", "Téléchargement depuis la source officielle" },
            EvidenceSources = new[] { generic.Model.Source },
            RequiresElevation = false,
            RequiresReboot = true,
            RollbackPlan = "Les pilotes permettent de revenir à l'état précédent (restauration du pilote / DDU).",
            Change = null // guided: never installs a driver automatically (fiche 20)
        };

        return new RuleResult { Applicable = true, Finding = finding, Recommendation = rec };
    }
}
