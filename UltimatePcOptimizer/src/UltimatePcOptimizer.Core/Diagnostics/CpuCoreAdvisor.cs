using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Adéquation du nombre de cœurs CPU au scénario d'usage.</summary>
public enum CpuCoreAdequacy
{
    /// <summary>Juste : peu de cœurs pour l'usage visé, le CPU peut devenir le goulot.</summary>
    Tight,
    /// <summary>Convenable, sans grande marge.</summary>
    Adequate,
    /// <summary>Confortable pour l'usage visé.</summary>
    Comfortable,
    /// <summary>Large : au-delà, gain marginal pour le jeu.</summary>
    Ample,
    /// <summary>Nombre de cœurs indisponible.</summary>
    Unknown
}

/// <summary>Bilan d'adéquation CPU + conseil guidé.</summary>
public sealed record CpuCoreAssessment(
    CpuCoreAdequacy Adequacy,
    int PhysicalCores,
    int LogicalCores,
    string Guidance);

/// <summary>
/// Conseille PUREMENT sur l'adéquation du NOMBRE DE CŒURS au scénario (spec fiche 19). Parallèle CPU du
/// conseil de capacité mémoire : les seuils dépendent du scénario, car streamer (jeu + OBS, surtout en
/// encodage logiciel x264, + navigateur) sollicite plus de cœurs que jouer seul.
///
/// <para><b>Honnêteté (fiche 00) :</b> cadré en « le CPU peut devenir le goulot » (saccades quand le CPU
/// sature) et jamais en gain de FPS garanti — beaucoup de jeux restent limités par le GPU ; purement
/// informatif (l'application ne change pas le matériel) ; un nombre de cœurs inconnu reste « inconnu ».
/// Seuils documentés (base confortable 6 cœurs pour le jeu, 8 pour le streaming).</para>
/// </summary>
public static class CpuCoreAdvisor
{
    public static CpuCoreAssessment Assess(int physicalCores, int logicalCores, UsageScenario scenario)
    {
        if (physicalCores <= 0)
            return new CpuCoreAssessment(CpuCoreAdequacy.Unknown, physicalCores, logicalCores,
                "Nombre de cœurs CPU indisponible : impossible de situer le processeur.");

        var streaming = scenario is UsageScenario.Streaming or UsageScenario.Mixed;
        int tightBelow = streaming ? 6 : 4;
        int comfortableAt = streaming ? 8 : 6;
        int ampleAt = streaming ? 12 : 8;

        CpuCoreAdequacy adequacy =
            physicalCores < tightBelow ? CpuCoreAdequacy.Tight
            : physicalCores < comfortableAt ? CpuCoreAdequacy.Adequate
            : physicalCores < ampleAt ? CpuCoreAdequacy.Comfortable
            : CpuCoreAdequacy.Ample;

        var smtNote = logicalCores > physicalCores
            ? $" ({logicalCores} threads logiques, SMT/Hyper-Threading actif)"
            : string.Empty;

        return new CpuCoreAssessment(adequacy, physicalCores, logicalCores,
            Guidance(adequacy, physicalCores, streaming) + smtNote);
    }

    private static string Guidance(CpuCoreAdequacy adequacy, int cores, bool streaming) => adequacy switch
    {
        CpuCoreAdequacy.Tight => streaming
            ? $"{cores} cœurs : juste pour diffuser. Jeu + OBS (surtout encodage logiciel x264) + navigateur " +
              "se partagent le CPU ; 8 cœurs sont une base confortable, ou décharger l'encodage sur un " +
              "encodeur matériel (NVENC / AMF / QSV). Pas un gain de FPS garanti."
            : $"{cores} cœurs : juste pour le jeu moderne. Quand le CPU sature, des saccades apparaissent ; " +
              "6 cœurs sont une base confortable. Beaucoup de jeux restent limités par le GPU — pas un gain de FPS garanti.",
        CpuCoreAdequacy.Adequate =>
            $"{cores} cœurs : convenable pour l'usage visé, avec peu de marge en multitâche. Rien d'urgent ; " +
            "le CPU n'est pas le point faible évident.",
        CpuCoreAdequacy.Comfortable =>
            $"{cores} cœurs : confortable pour l'usage visé. Rien à faire côté CPU.",
        CpuCoreAdequacy.Ample =>
            $"{cores} cœurs : large. Au-delà, le gain pour le jeu seul est marginal (souvent limité par le GPU).",
        _ => "Nombre de cœurs CPU indisponible : impossible de situer le processeur."
    };
}
