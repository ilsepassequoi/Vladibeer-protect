namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Ce qui limite la cadence d'images, d'après l'utilisation GPU/CPU.</summary>
public enum FrameBound
{
    /// <summary>Limité par le GPU (GPU proche de 100 %) — normal pour viser le maximum d'images.</summary>
    GpuBound,
    /// <summary>Limité par le CPU (CPU saturé, GPU non saturé).</summary>
    CpuBound,
    /// <summary>Utilisation basse expliquée par une limite de FPS active.</summary>
    FpsCapped,
    /// <summary>Ni GPU ni CPU saturés, sans limite connue : une cause cachée agit.</summary>
    Underutilized,
    /// <summary>Mesures indisponibles ou hors plage.</summary>
    Unknown
}

/// <summary>Bilan de goulot d'étranglement + ses mesures.</summary>
public sealed record FrameBoundAssessment(
    FrameBound Bound,
    double CpuPercent,
    double GpuPercent,
    string Note);

/// <summary>
/// Détermine PUREMENT ce qui limite la cadence d'images à partir de l'utilisation moyenne GPU et CPU
/// pendant le jeu (spec fiche 91). Distinct de <see cref="StreamHealthAdvisor"/> (goulot côté OBS) : ici
/// c'est le classique « suis-je GPU-bound ou CPU-bound ? ».
///
/// <para><b>Honnêteté (fiche 00) :</b> cette classe RAPPORTE des pourcentages d'utilisation (elle ne
/// promet aucun FPS). Elle reste prudente — le GPU saturé est le signal le plus net ; le % CPU GLOBAL
/// sous-estime un goulot sur un seul thread (fréquent en jeu), ce que la note dit explicitement ; quand
/// rien n'est saturé sans limite connue, elle oriente vers l'investigation plutôt que vers une conclusion.
/// Seuils documentés.</para>
/// </summary>
public static class GpuCpuBoundAnalyzer
{
    /// <summary>Au-dessus, le GPU est considéré saturé (limité par le GPU).</summary>
    public const double GpuBoundAtPercent = 95.0;

    /// <summary>Au-dessus, le CPU global est considéré élevé.</summary>
    public const double CpuHighAtPercent = 85.0;

    public static FrameBoundAssessment Assess(double cpuPercent, double gpuPercent, bool fpsCapActive = false)
    {
        bool invalid =
            double.IsNaN(cpuPercent) || double.IsNaN(gpuPercent)
            || cpuPercent < 0 || cpuPercent > 100 || gpuPercent < 0 || gpuPercent > 100;

        if (invalid)
            return new FrameBoundAssessment(FrameBound.Unknown, cpuPercent, gpuPercent,
                "Mesures d'utilisation indisponibles ou hors plage (0–100 %) : impossible de situer le goulot.");

        FrameBound bound =
            gpuPercent >= GpuBoundAtPercent ? FrameBound.GpuBound
            : cpuPercent >= CpuHighAtPercent ? FrameBound.CpuBound
            : fpsCapActive ? FrameBound.FpsCapped
            : FrameBound.Underutilized;

        return new FrameBoundAssessment(bound, cpuPercent, gpuPercent, Note(bound, cpuPercent, gpuPercent));
    }

    private static string Note(FrameBound bound, double cpu, double gpu) => bound switch
    {
        FrameBound.GpuBound =>
            $"GPU proche de la saturation ({gpu:0} %), CPU à {cpu:0} % : vous êtes limité par le GPU — situation " +
            "NORMALE pour viser le maximum d'images. Pour plus de marge : baisser les réglages graphiques ou la " +
            "résolution. Ce n'est pas une promesse de FPS.",
        FrameBound.CpuBound =>
            $"GPU à {gpu:0} % (non saturé) et CPU élevé à {cpu:0} % : le CPU limite la cadence. Monter les réglages " +
            "graphiques coûtera peu, mais la cadence tient au CPU — souvent à UN SEUL thread, que le % global " +
            "sous-estime. Pistes : fermer l'arrière-plan, vérifier température et fréquences.",
        FrameBound.FpsCapped =>
            $"GPU à {gpu:0} % et CPU à {cpu:0} % sous une limite de FPS active : utilisation volontairement basse, " +
            "rien d'anormal. Retirer la limite permet de voir le vrai plafond matériel.",
        FrameBound.Underutilized =>
            $"Ni le GPU ({gpu:0} %) ni le CPU ({cpu:0} %) ne sont saturés, sans limite connue : une cause cachée " +
            "agit probablement (V-Sync, limite du launcher/pilote, menu, ou goulot sur un seul thread CPU que le % " +
            "global masque). À investiguer avant de conclure.",
        _ =>
            "Mesures d'utilisation indisponibles ou hors plage (0–100 %) : impossible de situer le goulot."
    };
}
