namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la tenue de la sortie de streaming dans le budget de débit disponible.</summary>
public enum StreamFitVerdict
{
    /// <summary>La sortie visée tient dans le budget : rien à réduire.</summary>
    Sustainable,
    /// <summary>La sortie visée dépasse le budget : une résolution / un nombre d'images plus bas est conseillé.</summary>
    DownscaleRecommended,
    /// <summary>Même la sortie la plus basse dépasse le budget : le débit montant est trop faible pour diffuser.</summary>
    TooLowForStreaming
}

/// <summary>Résultat de <see cref="StreamOutputDownscaleAdvisor.Advise"/>. <see cref="Advice"/> est prêt à afficher.</summary>
public sealed record StreamDownscaleAdvice(
    StreamFitVerdict Verdict,
    int RecommendedHeightPx,
    int RecommendedFps,
    int TargetBaselineKbps,
    int BudgetKbps,
    string Advice);

/// <summary>
/// Conseille PUREMENT une sortie de streaming (résolution / images par seconde) qui tient dans le
/// débit réellement disponible (spec fiches 76/78). Complète <see cref="StreamingBitrateAdvisor"/>
/// (qui plafonne un débit) et <see cref="UploadHeadroomAdvisor"/> (qui juge la marge montante) en
/// donnant la cible concrète vers laquelle descendre quand la sortie visée ne tient pas.
///
/// <para>Le budget est le plus petit entre le plafond de la plateforme et le débit vidéo réellement
/// disponible (fourni par l'appelant, déjà net de l'audio et du surcoût réseau). On choisit la
/// meilleure sortie d'une échelle standard dont le débit de référence rentre dans ce budget.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> cela concerne la qualité du <i>flux diffusé</i> (moins d'images
/// perdues côté diffusion), pas les FPS en jeu. Guidé : l'application ne change pas les réglages
/// d'OBS. La mesure réelle du débit montant reste une étape Windows/réseau 🔲.</para>
/// </summary>
public static class StreamOutputDownscaleAdvisor
{
    // Échelle de sortie standard, de la meilleure à la plus basse ; chaque échelon a un débit distinct.
    private static readonly (int Height, int Fps)[] Ladder =
    {
        (1080, 60), (1080, 30), (720, 60), (720, 30), (480, 30)
    };

    public static StreamDownscaleAdvice Advise(
        int targetHeightPx, int targetFps, StreamingPlatform platform, int availableVideoKbps)
    {
        if (targetHeightPx <= 0) throw new ArgumentOutOfRangeException(nameof(targetHeightPx));
        if (targetFps <= 0) throw new ArgumentOutOfRangeException(nameof(targetFps));
        if (availableVideoKbps <= 0) throw new ArgumentOutOfRangeException(nameof(availableVideoKbps));

        int budget = Math.Min(StreamingBitrateAdvisor.PlatformMax(platform), availableVideoKbps);
        int targetBaseline = StreamingBitrateAdvisor.BaselineKbps(targetHeightPx, targetFps);

        if (targetBaseline <= budget)
        {
            return new StreamDownscaleAdvice(
                StreamFitVerdict.Sustainable, targetHeightPx, targetFps, targetBaseline, budget,
                $"La sortie {targetHeightPx}p à {targetFps} i/s (~{targetBaseline} kbps) tient dans le budget " +
                $"de {budget} kbps (plafond plateforme / débit montant). Rien à réduire de ce côté. " +
                "Ceci concerne la qualité du flux diffusé, pas les FPS en jeu.");
        }

        // Meilleur échelon dont le débit de référence rentre dans le budget.
        int bestHeight = 0, bestFps = 0, bestKbps = -1;
        foreach (var (h, f) in Ladder)
        {
            int kbps = StreamingBitrateAdvisor.BaselineKbps(h, f);
            if (kbps <= budget && kbps > bestKbps)
            {
                bestHeight = h; bestFps = f; bestKbps = kbps;
            }
        }

        if (bestKbps < 0)
        {
            return new StreamDownscaleAdvice(
                StreamFitVerdict.TooLowForStreaming, 0, 0, targetBaseline, budget,
                $"Budget de {budget} kbps trop bas pour diffuser proprement en H.264, même en 480p à 30 i/s : " +
                "améliorez d'abord le débit montant (connexion filaire, QoS/SQM) avant de streamer. " +
                "Ceci concerne la qualité du flux diffusé, pas les FPS en jeu.");
        }

        return new StreamDownscaleAdvice(
            StreamFitVerdict.DownscaleRecommended, bestHeight, bestFps, targetBaseline, budget,
            $"La sortie visée ({targetHeightPx}p à {targetFps} i/s, ~{targetBaseline} kbps) dépasse le budget " +
            $"de {budget} kbps. Pour un flux propre (moins d'images perdues côté diffusion), visez {bestHeight}p " +
            $"à {bestFps} i/s (~{bestKbps} kbps). Ceci concerne la qualité du flux diffusé, pas les FPS en jeu.");
    }
}
