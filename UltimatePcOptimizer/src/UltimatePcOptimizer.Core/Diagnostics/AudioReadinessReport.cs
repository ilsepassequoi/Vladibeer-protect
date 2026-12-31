using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict de préparation de la chaîne audio pour le jeu / le streaming.</summary>
public enum AudioReadiness
{
    /// <summary>Prête : aucun point ne pénalise le mixage ni la qualité.</summary>
    Ready,
    /// <summary>Utilisable : seulement un petit nettoyage de configuration à faire.</summary>
    Usable,
    /// <summary>À corriger : un réglage casse réellement le mixage ou la qualité audio.</summary>
    NeedsFix
}

/// <summary>Synthèse de préparation audio + l'action la plus utile.</summary>
public sealed record AudioReadinessResult(
    AudioReadiness Readiness,
    AudioExclusiveVerdict ExclusiveVerdict,
    SampleRateVerdict SampleRateVerdict,
    SpatialAudioVerdict SpatialVerdict,
    string PrimaryStep,
    string Summary);

/// <summary>
/// Compose PUREMENT les trois conseillers audio existants — mode exclusif/partagé
/// (<see cref="AudioExclusiveModeAdvisor"/>), cohérence des fréquences d'échantillonnage
/// (<see cref="AudioSampleRateAdvisor"/>) et son spatial (<see cref="SpatialAudioAdvisor"/>) — en UNE
/// préparation audio et UNE action prioritaire. Chaque conseil existe séparément, mais l'utilisateur a
/// besoin d'une réponse unique « mon audio est-il prêt ? » et d'un premier geste à faire, à l'image de
/// <see cref="NetworkReadinessReport"/> pour le réseau. Ce rapport ne recalcule rien : il reçoit les trois
/// conseils déjà produits et les agrège.
///
/// <para><b>Honnêteté (fiche 00) :</b> la préparation suit le point le PLUS pénalisant (un alignement de
/// fréquences manquant, ou un mode exclusif qui menace le mixage, suffit à faire basculer « à corriger »,
/// même si le reste est au vert) ; le scénario oriente la formulation, jamais le verdict ; l'étape
/// prioritaire REPREND mot pour mot le conseil du sous-axe dominant (aucune nouvelle affirmation) ; tout est
/// cadré en qualité/mixage audio, jamais en FPS ; aucune action n'est appliquée (réglages laissés à
/// l'utilisateur). Un sous-axe au verdict « inconnu » (fréquences illisibles) ne pénalise pas la
/// préparation — on ne signale pas un problème qu'on n'a pas constaté.</para>
/// </summary>
public static class AudioReadinessReport
{
    public static AudioReadinessResult Evaluate(
        AudioExclusiveAdvice exclusive,
        SampleRateAdvice sampleRate,
        SpatialAudioAdvice spatial,
        UsageScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(exclusive);
        ArgumentNullException.ThrowIfNull(sampleRate);
        ArgumentNullException.ThrowIfNull(spatial);

        int srRank = sampleRate.Verdict == SampleRateVerdict.AlignRecommended ? 2 : 0;
        int exRank = exclusive.Verdict == AudioExclusiveVerdict.MixingAtRisk ? 2 : 0;
        int spRank = spatial.Verdict == SpatialAudioVerdict.SpeakersSpatialNotApplicable ? 1 : 0;

        int worst = Math.Max(srRank, Math.Max(exRank, spRank));
        var readiness = worst switch
        {
            0 => AudioReadiness.Ready,
            1 => AudioReadiness.Usable,
            _ => AudioReadiness.NeedsFix
        };

        // Problème dominant → une seule étape prioritaire, reprise du conseil du sous-axe concerné.
        // Les artefacts de rééchantillonnage priment (défaut de qualité pur), puis le mixage menacé.
        string step;
        if (worst == 0)
            step = "Rien d'essentiel : garder les périphériques sur une fréquence commune (48 kHz, standard " +
                "vidéo) et le mode partagé pour préserver le mixage. Le son spatial reste une préférence.";
        else if (srRank == 2)
            step = sampleRate.Advice;
        else if (exRank == 2)
            step = exclusive.Advice;
        else
            step = spatial.Advice;

        return new AudioReadinessResult(readiness, exclusive.Verdict, sampleRate.Verdict, spatial.Verdict, step,
            BuildSummary(readiness, exclusive.Verdict, sampleRate.Verdict, spatial.Verdict, scenario));
    }

    private static string BuildSummary(
        AudioReadiness readiness,
        AudioExclusiveVerdict exclusive,
        SampleRateVerdict sampleRate,
        SpatialAudioVerdict spatial,
        UsageScenario scenario)
    {
        var verdict = readiness switch
        {
            AudioReadiness.Ready => "Audio prêt",
            AudioReadiness.Usable => "Audio utilisable",
            _ => "Audio à corriger"
        };
        var focus = scenario is UsageScenario.Streaming or UsageScenario.Mixed
            ? " Pour le streaming, le mixage (mode partagé) et des fréquences alignées comptent le plus."
            : scenario == UsageScenario.Competitive
                ? " En compétition, la cohérence prime ; le son spatial reste une préférence à juger à l'oreille."
                : string.Empty;
        return $"{verdict} : mode {exclusive}, fréquences {sampleRate}, spatial {spatial}. Le verdict suit le " +
            $"point le plus pénalisant.{focus} Aucune promesse de FPS : cela concerne le son.";
    }
}
