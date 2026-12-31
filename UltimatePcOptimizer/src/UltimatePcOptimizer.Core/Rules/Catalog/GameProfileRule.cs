using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiches 64/66 — per-game profile. For each detected game whose executable is
/// known, proposes disabling Windows "fullscreen optimizations" for that .exe, a
/// well-documented, reversible per-user registry tweak that can reduce input latency
/// and flip-queue stutter in exclusive-fullscreen titles. It touches ONLY the Windows
/// compatibility layer for the exe — never the game files or anti-cheat (fiche 68).
/// </summary>
public sealed class GameProfileRule : IOptimizationRule
{
    /// <summary>HKCU AppCompatFlags\Layers key (value name = full exe path).</summary>
    public const string LayersKey =
        @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";

    /// <summary>Layer token that disables fullscreen optimizations for the exe.</summary>
    public const string DisableFsoValue = "~ DISABLEDXMAXIMIZEDWINDOWEDMODE";

    public string Id => "GAME.PROFILE.FSO";
    public int Version => 1;
    public string Title => "Désactiver les optimisations plein écran par jeu";

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is not (UsageScenario.Competitive or UsageScenario.Mixed))
            return RuleResult.NotApplicable("Proposé pour les profils compétition/mixte (fiches 64/66).");

        var withExe = context.Inventory.DetectedGames.Where(g => !string.IsNullOrEmpty(g.ExecutablePath)).ToList();
        if (withExe.Count == 0)
            return RuleResult.NotApplicable("Aucun jeu détecté avec un chemin d'exécutable exploitable.");

        var recs = new List<Recommendation>();
        foreach (var game in withExe)
        {
            // Target uses the '|' separator because the value name is a full path
            // containing backslashes (handled by the executor's parser).
            var target = $"{LayersKey}|{game.ExecutablePath}";
            recs.Add(new Recommendation
            {
                RuleId = $"{Id}.{game.Id}",
                Title = $"{game.Name} : désactiver les optimisations plein écran",
                Explanation =
                    "Les « optimisations plein écran » de Windows ajoutent une couche de composition " +
                    "qui peut augmenter la latence et provoquer des saccades en plein écran exclusif. " +
                    "Ce réglage ne modifie que la couche de compatibilité Windows de l'exécutable.",
                ExpectedEffect = "Latence d'affichage parfois réduite en plein écran. À vérifier au ressenti / mesure.",
                Risk = RiskLevel.Low,
                Prerequisites = new[] { "Jeu détecté avec exécutable connu", "Compte utilisateur courant (HKCU)" },
                EvidenceSources = new[] { game.DetectedVia },
                RequiresElevation = false,
                RequiresReboot = false,
                RollbackPlan = "Supprimer la valeur ajoutée dans AppCompatFlags\\Layers (restauration depuis la sauvegarde).",
                Change = new PlannedChange
                {
                    Kind = ChangeKind.RegistryValue,
                    Target = target,
                    DesiredValue = DisableFsoValue,
                    BackupKey = target
                }
            });
        }

        return new RuleResult { Applicable = true, ExtraRecommendations = recs };
    }
}
