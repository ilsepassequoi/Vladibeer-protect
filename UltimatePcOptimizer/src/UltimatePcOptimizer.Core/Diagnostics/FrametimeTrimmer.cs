using System.Linq;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Résultat d'un retrait d'échauffement. <see cref="Frametimes"/> est la liste à analyser ensuite ;
/// <see cref="Applied"/> dit si un retrait a réellement eu lieu.
/// </summary>
public sealed record FrametimeTrimResult(
    IReadOnlyList<double> Frametimes,
    int FramesRemoved,
    double RemovedDurationMs,
    bool Applied,
    string Note);

/// <summary>
/// Retire PUREMENT les premières images « d'échauffement » d'une capture avant analyse (spec fiches
/// 03/92–94). Les premières secondes d'une session de jeu contiennent du chargement et de la
/// compilation de shaders : des pics non représentatifs qui fausseraient la moyenne et les 1 % low.
/// La pratique de benchmark consiste à écarter ce début.
///
/// <para><b>Honnêteté (fiche 00) :</b> on ne retire que le DÉBUT, par une fenêtre de temps explicite,
/// et jamais au point de rendre la mesure non concluante — si trop peu d'images resteraient, on garde
/// la capture entière et on le signale, plutôt que de « nettoyer » les données jusqu'à faire dire ce
/// que l'on veut. La capture réelle reste une étape Windows 🔲.</para>
/// </summary>
public static class FrametimeTrimmer
{
    /// <summary>Fenêtre d'échauffement retirée par défaut (3 s).</summary>
    public const double DefaultWarmupMs = 3000;

    /// <summary>Images minimales à conserver après retrait (aligné sur <c>FrametimeStats.IsConclusive</c>).</summary>
    public const int MinRemainingFrames = 1000;

    public static FrametimeTrimResult TrimWarmup(IReadOnlyList<double> frametimesMs, double warmupMs = DefaultWarmupMs)
    {
        ArgumentNullException.ThrowIfNull(frametimesMs);
        if (warmupMs < 0) throw new ArgumentOutOfRangeException(nameof(warmupMs));

        int n = frametimesMs.Count;

        // Compte les images de tête couvrant la fenêtre d'échauffement (seules les durées valides comptent).
        double elapsed = 0;
        int removed = 0;
        while (removed < n && elapsed < warmupMs)
        {
            double f = frametimesMs[removed];
            if (double.IsFinite(f) && f > 0) elapsed += f;
            removed++;
        }

        if (removed == 0)
        {
            return new FrametimeTrimResult(frametimesMs, 0, 0, false,
                "Aucun échauffement à retirer.");
        }

        int remaining = n - removed;
        if (remaining < MinRemainingFrames)
        {
            return new FrametimeTrimResult(frametimesMs, 0, 0, false,
                $"Capture gardée entière : retirer l'échauffement ne laisserait que {remaining} images " +
                $"(minimum {MinRemainingFrames} pour conclure).");
        }

        var trimmed = frametimesMs.Skip(removed).ToList();
        return new FrametimeTrimResult(trimmed, removed, elapsed, true,
            $"Échauffement retiré : {removed} premières images (~{elapsed:0} ms) écartées, {remaining} conservées.");
    }
}
