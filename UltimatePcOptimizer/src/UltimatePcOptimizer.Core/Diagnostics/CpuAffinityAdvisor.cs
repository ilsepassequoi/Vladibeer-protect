namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'affinité CPU / l'ordonnancement sur cœurs hétérogènes.</summary>
public enum CpuAffinityVerdict
{
    /// <summary>CPU homogène, aucune affinité manuelle : laisser Windows répartir.</summary>
    HomogeneousLeaveDefault,
    /// <summary>CPU homogène mais affinité manuelle configurée : le plus souvent inutile/contre-productif.</summary>
    HomogeneousManualRisky,
    /// <summary>CPU hétérogène (P/E-cores), aucune surcharge manuelle : laisser le Thread Director.</summary>
    HybridLeaveToScheduler,
    /// <summary>CPU hétérogène avec affinité / parcage E-cores manuel : à justifier au cas par cas.</summary>
    HybridManualCaseByCase
}

/// <summary>Bilan d'affinité CPU + conseil guidé.</summary>
public sealed record CpuAffinityAdvice(
    CpuAffinityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT (anti-placebo) sur l'affinité CPU et l'ordonnancement des threads de jeu, selon que
/// le CPU est HÉTÉROGÈNE (cœurs Performance + Efficient, Intel 12ᵉ génération et au-delà) et qu'une affinité
/// manuelle (ou un parcage des E-cores) a été configurée (par l'utilisateur ou un outil tiers). Spec
/// fiches 31/33 (processus/ordonnancement). Distinct de <see cref="CpuCoreAdvisor"/>, qui juge le NOMBRE de
/// cœurs, et de <see cref="ProcessPriorityAdvisor"/>, qui juge la PRIORITÉ.
///
/// <para>Position honnête, à rebours du mythe « épingler le jeu sur des cœurs = plus de perf » :
/// <list type="bullet">
/// <item>Sur un CPU homogène, forcer l'affinité d'un jeu n'aide quasiment jamais et peut créer de la
/// contention et des micro-saccades — Windows équilibre déjà les threads.</item>
/// <item>Sur un CPU hétérogène, Windows 11 (Thread Director + ordonnanceur) place déjà les threads de jeu
/// sur les P-cores ; parquer les E-cores les prive d'absorber les tâches de fond pendant que les P-cores
/// servent le jeu. Ce n'est justifié que pour un titre précis qui s'ordonnance mal.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le défaut Windows est recommandé, et un
/// réglage manuel existant n'est signalé que comme « à revenir au défaut sauf besoin précis », de façon
/// guidée et RÉVERSIBLE — l'application ne modifie aucune affinité. Les deux entrées booléennes sont
/// toujours valides : pas d'état « inconnu ».</para>
/// </summary>
public static class CpuAffinityAdvisor
{
    private const string NoFps = " Aucune promesse de FPS.";

    public static CpuAffinityAdvice Advise(bool isHybrid, bool manualAffinityConfigured)
    {
        if (!isHybrid)
        {
            if (!manualAffinityConfigured)
            {
                return new CpuAffinityAdvice(CpuAffinityVerdict.HomogeneousLeaveDefault, false,
                    "CPU à cœurs homogènes (pas de P/E-cores). Laissez Windows répartir les threads : forcer " +
                    "l'affinité d'un jeu sur certains cœurs n'aide quasiment jamais et peut créer de la contention " +
                    "et des micro-saccades. Rien à régler." + NoFps);
            }

            return new CpuAffinityAdvice(CpuAffinityVerdict.HomogeneousManualRisky, true,
                "Une affinité CPU manuelle est configurée alors que votre CPU a des cœurs homogènes. C'est le plus " +
                "souvent inutile, voire contre-productif (contention, saccades). À moins qu'un jeu précis ne " +
                "l'exige, revenez à l'affinité par défaut (toutes les unités logiques). Réversible." + NoFps);
        }

        if (!manualAffinityConfigured)
        {
            return new CpuAffinityAdvice(CpuAffinityVerdict.HybridLeaveToScheduler, false,
                "CPU hétérogène (P-cores + E-cores). Sous Windows 11, le Thread Director et l'ordonnanceur placent " +
                "déjà les threads de jeu sur les P-cores. Laissez le défaut et gardez Windows (et le BIOS) à jour " +
                "pour un ordonnancement optimal ; forcer l'affinité ou parquer les E-cores à la main est rarement " +
                "utile." + NoFps);
        }

        return new CpuAffinityAdvice(CpuAffinityVerdict.HybridManualCaseByCase, true,
            "Une affinité manuelle (ou un parcage des E-cores) est configurée sur un CPU hétérogène. Ce n'est " +
            "justifié que pour un titre précis qui s'ordonnance mal ; sinon ne vous privez pas des E-cores (ils " +
            "absorbent les tâches de fond pendant que les P-cores servent le jeu) et revenez au défaut. Avancé, " +
            "réversible, à tester au cas par cas." + NoFps);
    }
}
