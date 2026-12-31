namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation global des clusters de leviers graphiques.</summary>
public enum GraphicsLeverRouterReadiness
{
    /// <summary>Aucun cluster ne signale d'action : graphismes cohérents avec le contexte.</summary>
    AllBalanced,
    /// <summary>Au moins un cluster de leviers signale une action prioritaire.</summary>
    ClustersToAddress,
    /// <summary>Rien de signalé mais le budget VRAM n'a pas pu être situé : à compléter.</summary>
    Unknown
}

/// <summary>Bilan de routage des clusters de leviers graphiques.</summary>
public sealed record GraphicsLeverRouterAssessment(
    GraphicsLeverRouterReadiness Readiness,
    int FlaggedClusterCount,
    string PrimaryStep,
    string Summary);

/// <summary>
/// ROUTEUR de plus haut niveau : COMPOSE, sans rien recalculer, les QUATRE bilans de triage graphique déjà
/// produits — le budget VRAM (<see cref="VramBudgetReport"/>), la charge CPU de scène
/// (<see cref="CpuSceneLoadReport"/>), les gros leviers GPU structurels (<see cref="GraphicsSettingsReport"/>)
/// et les leviers GPU cosmétiques de scène (<see cref="SceneCosmeticSettingsReport"/>) — en UN niveau de
/// préparation global + UNE étape prioritaire, pour répondre à la question de départ la plus courante : « je ne
/// sais pas si je suis limité par la VRAM, le CPU ou le GPU — par où commencer ? » (spec fiches 53–62 + budget
/// VRAM / règle de vérité fiche 00).
///
/// <para>Ordre d'urgence honnête, indicatif : d'abord la VRAM (une VRAM saturée cause pop-in / micro-saccades
/// qu'aucun autre réglage ne corrige), puis la charge CPU de scène (si le CPU est le goulot, agir sur les
/// leviers GPU n'aide pas), puis les gros leviers GPU structurels (plus grosse récupération de budget), enfin
/// les leviers GPU cosmétiques (polissage secondaire). L'étape mise en avant reprend MOT POUR MOT l'étape
/// prioritaire du premier bilan signalant une action, dans cet ordre ; le résumé n'énumère que des états.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — ce routeur ORIENTE vers le bon cluster de
/// leviers, chaque geste restant un arbitrage et non un gain chiffré. Si aucun cluster n'est signalé mais que
/// la VRAM n'a pas pu être située, il le dit (état Inconnu) plutôt que de conclure « tout va bien ». Rejette
/// les entrées nulles. Ce n'est pas un conseiller (hors garde-fou de catalogue) mais il porte son propre test
/// anti-promesse de FPS (sur l'étape ET le résumé). L'application ne modifie rien et guide.</para>
/// </summary>
public static class GraphicsLeverRouterReport
{
    public static GraphicsLeverRouterAssessment Evaluate(
        VramBudgetAssessment vram,
        CpuSceneLoadAssessment cpuScene,
        GraphicsSettingsAssessment gpuStructural,
        SceneCosmeticSettingsAssessment gpuCosmetic)
    {
        ArgumentNullException.ThrowIfNull(vram);
        ArgumentNullException.ThrowIfNull(cpuScene);
        ArgumentNullException.ThrowIfNull(gpuStructural);
        ArgumentNullException.ThrowIfNull(gpuCosmetic);

        bool vramFlagged = vram.Readiness == VramBudgetReadiness.ActionWouldHelp;
        bool cpuFlagged = cpuScene.Readiness == CpuSceneLoadReadiness.LeversFlagged;
        bool structFlagged = gpuStructural.Readiness == GraphicsSettingsReadiness.ActionWouldFreeBudget;
        bool cosmeticFlagged = gpuCosmetic.Readiness == SceneCosmeticReadiness.LeversFlagged;

        int flagged =
            (vramFlagged ? 1 : 0) + (cpuFlagged ? 1 : 0) +
            (structFlagged ? 1 : 0) + (cosmeticFlagged ? 1 : 0);

        bool vramUnknown = vram.Readiness == VramBudgetReadiness.Unknown;

        GraphicsLeverRouterReadiness readiness =
            flagged > 0 ? GraphicsLeverRouterReadiness.ClustersToAddress
            : vramUnknown ? GraphicsLeverRouterReadiness.Unknown
            : GraphicsLeverRouterReadiness.AllBalanced;

        string step =
            vramFlagged ? vram.PrimaryStep
            : cpuFlagged ? cpuScene.PrimaryStep
            : structFlagged ? gpuStructural.PrimaryStep
            : cosmeticFlagged ? gpuCosmetic.PrimaryStep
            : vramUnknown
                ? "Aucun des clusters de leviers graphiques (charge CPU de scène, gros leviers GPU, leviers GPU " +
                  "cosmétiques) ne signale d'action, mais le budget VRAM n'a pas pu être situé (VRAM ou " +
                  "résolution inconnue) : complétez cette lecture pour confirmer qu'il n'y a rien de prioritaire. " +
                  "Réglages guidés, réversibles ; l'application ne modifie rien."
                : "Aucun cluster de leviers graphiques ne signale d'action : VRAM dans les clous, charge CPU de " +
                  "scène, gros leviers GPU structurels et leviers GPU cosmétiques cohérents avec votre contexte. " +
                  "Rien de prioritaire à régler côté graphismes. Réglages guidés, réversibles ; l'application ne " +
                  "modifie rien.";

        return new GraphicsLeverRouterAssessment(readiness, flagged, step,
            BuildSummary(vram, vramFlagged, cpuFlagged, structFlagged, cosmeticFlagged, vramUnknown));
    }

    private static string BuildSummary(
        VramBudgetAssessment vram,
        bool vramFlagged, bool cpuFlagged, bool structFlagged, bool cosmeticFlagged, bool vramUnknown)
    {
        string vramLabel = vram.Readiness switch
        {
            VramBudgetReadiness.ActionWouldHelp => "VRAM a regler",
            VramBudgetReadiness.Unknown => "VRAM n/a",
            _ => "VRAM ok"
        };
        string cpuLabel = cpuFlagged ? "CPU scene a regler" : "CPU scene ok";
        string structLabel = structFlagged ? "GPU gros leviers a regler" : "GPU gros leviers ok";
        string cosmeticLabel = cosmeticFlagged ? "GPU cosmetiques a regler" : "GPU cosmetiques ok";

        string priority =
            vramFlagged ? "Priorite : traiter la VRAM (pop-in / micro-saccades)."
            : cpuFlagged ? "Priorite : alleger la charge CPU de scene."
            : structFlagged ? "Priorite : les gros leviers GPU structurels."
            : cosmeticFlagged ? "Priorite : les leviers GPU cosmetiques (secondaires)."
            : vramUnknown ? "VRAM a situer ; le reste est coherent."
            : "Graphismes equilibres.";

        return $"Routage des leviers graphiques : {vramLabel} \u00b7 {cpuLabel} \u00b7 {structLabel} \u00b7 " +
               $"{cosmeticLabel}. {priority} Ordre indicatif : VRAM \u2192 charge CPU de scene \u2192 gros " +
               "leviers GPU \u2192 leviers GPU cosmetiques.";
    }
}
