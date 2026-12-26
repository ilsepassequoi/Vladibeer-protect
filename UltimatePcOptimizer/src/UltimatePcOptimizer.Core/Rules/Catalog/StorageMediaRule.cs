using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Thème stockage (section E, fiches 40–52) — support de stockage des jeux. When a mechanical
/// drive (HDD) is present and games are detected, advises keeping games on an SSD/NVMe for
/// faster loading and less
/// asset-streaming stutter. The wording is honest: an SSD does not raise sustained FPS, it
/// cuts load times and streaming hitches. GUIDED only (<see cref="Recommendation.Change"/>
/// = null) — moving a game or fitting an SSD is a user action, never done by the app. Pure,
/// unit-tested.
/// </summary>
public sealed class StorageMediaRule : IOptimizationRule
{
    public string Id => "STORAGE.GAMES_ON_HDD";
    public int Version => 1;
    public string Title => "Jeux sur disque mécanique (HDD)";

    private static bool IsHdd(StorageDevice d)
    {
        if (!d.MediaType.IsAvailable) return false;
        var m = d.MediaType.Value ?? "";
        return m.Contains("HDD", StringComparison.OrdinalIgnoreCase)
            || m.Contains("Hard", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFast(StorageDevice d)
    {
        if (!d.MediaType.IsAvailable) return false;
        var m = d.MediaType.Value ?? "";
        return m.Contains("SSD", StringComparison.OrdinalIgnoreCase)
            || m.Contains("NVMe", StringComparison.OrdinalIgnoreCase);
    }

    public RuleResult Evaluate(RuleContext context)
    {
        var hdd = context.Inventory.Storage.FirstOrDefault(IsHdd);
        if (hdd is null)
            return RuleResult.NotApplicable("Aucun disque mécanique (HDD) détecté.");

        if (context.Inventory.DetectedGames.Count == 0)
            return RuleResult.NotApplicable("Aucun jeu détecté : conseil de stockage non pertinent.");

        bool hasFast = context.Inventory.Storage.Any(IsFast);
        var hddModel = hdd.Model.IsAvailable ? hdd.Model.Value! : "disque mécanique";

        var finding = new AuditFinding(
            Id,
            "Un disque mécanique (HDD) est présent",
            $"Un HDD ({hddModel}) est beaucoup plus lent qu'un SSD pour charger les jeux et diffuser les " +
            "textures en cours de partie. " +
            (hasFast
                ? "Un SSD/NVMe est aussi présent : installez-y les jeux de préférence."
                : "Aucun SSD détecté : envisager un SSD/NVMe pour les jeux."),
            FindingStatus.Probable,
            FindingCategory.Bottleneck,
            new[] { hdd.Model.Source, hdd.MediaType.Source });

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = hasFast ? "Installer les jeux sur le SSD" : "Envisager un SSD pour les jeux",
            Explanation = hasFast
                ? "Déplacez les jeux (ou réinstallez-les) sur le SSD/NVMe. Sur Steam : Propriétés > Fichiers " +
                  "installés > Déplacer le dossier d'installation. L'application ne déplace rien elle-même."
                : "Un SSD/NVMe réduit nettement les temps de chargement et les saccades de streaming d'assets " +
                  "par rapport à un HDD. C'est un ajout matériel ; l'application ne modifie pas le stockage.",
            ExpectedEffect = "Chargements plus rapides et moins de saccades de streaming d'assets. Pas de gain de FPS soutenu.",
            Risk = RiskLevel.None,
            Prerequisites = hasFast ? new[] { "SSD/NVMe avec de l'espace libre" } : new[] { "Achat/installation d'un SSD" },
            EvidenceSources = new[] { hdd.MediaType.Source },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "Replacer les jeux sur le disque d'origine si besoin (via le launcher).",
            Change = null // guided: user moves the games / adds an SSD, not the app
        };

        return new RuleResult { Applicable = true, Finding = finding, Recommendation = rec };
    }
}
