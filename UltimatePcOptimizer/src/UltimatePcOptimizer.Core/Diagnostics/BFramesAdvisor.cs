namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le nombre d'images B (bidirectionnelles) de l'encodeur.</summary>
public enum BFramesVerdict
{
    /// <summary>Nombre non lu / invalide.</summary>
    Unknown,
    /// <summary>0 image B : latence minimale, compression un peu moindre.</summary>
    ZeroLowLatencyOkConsiderTwo,
    /// <summary>1 à 4 images B : bon compromis (2 = défaut courant).</summary>
    ModerateGoodBalance,
    /// <summary>Beaucoup d'images B en direct : réduire (latence, gains marginaux).</summary>
    HighForLiveReduce,
    /// <summary>Beaucoup d'images B en enregistrement : acceptable.</summary>
    HighForRecordingAcceptable
}

/// <summary>Bilan du nombre d'images B + conseil guidé.</summary>
public sealed record BFramesAdvice(
    BFramesVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le nombre d'IMAGES B (bidirectionnelles) de l'encodeur vidéo, d'après ce nombre et la
/// destination (direct vs enregistrement) (spec fiche 73/75 — encodeur + règle de vérité fiche 00). Les images
/// B améliorent la COMPRESSION (meilleure image à débit égal) au prix d'un peu de LATENCE d'encodage.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Une image B se prédit à partir des images précédente ET suivante : elle compresse mieux mais ne se
/// décode pas seule et ajoute un léger délai.</item>
/// <item>En DIRECT, 2 images B est le réglage courant (défaut d'OBS) et un bon compromis ; 0 donne la latence
/// la plus basse avec une compression un peu moindre ; au-delà de ~4, la latence grimpe pour un gain
/// marginal.</item>
/// <item>En ENREGISTREMENT, la latence n'importe pas : un nombre plus élevé est acceptable pour une meilleure
/// compression.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est l'efficacité de compression vs la
/// latence d'encodage, pas la cadence du jeu. Le changement n'est suggéré que pour un nombre élevé EN DIRECT.
/// Distinct de <see cref="EncoderPresetAdvisor"/> (préréglage de vitesse), du contrôle de débit et de
/// l'intervalle d'images clés. Réglage guidé (options de l'encodeur, ex. OBS) ; l'application ne modifie
/// rien.</para>
/// </summary>
public static class BFramesAdvisor
{
    /// <summary>Nombre d'images B courant (défaut d'OBS) et bon compromis en direct.</summary>
    public const int TypicalBFrames = 2;

    /// <summary>À partir de ce nombre, on parle de « beaucoup » d'images B.</summary>
    public const int HighBFramesThreshold = 5;

    private const string Guidance =
        " Réglage guidé (options de l'encodeur, ex. OBS), réversible ; l'application ne modifie rien. Le sujet " +
        "est la compression vs la latence d'encodage, pas la cadence du jeu : aucune promesse de FPS.";

    public static BFramesAdvice Advise(int bFrames, bool liveStreaming)
    {
        if (bFrames < 0)
        {
            return new BFramesAdvice(BFramesVerdict.Unknown, false,
                "Nombre d'images B inconnu : impossible de conseiller sans la valeur." + Guidance);
        }

        if (bFrames == 0)
        {
            return new BFramesAdvice(BFramesVerdict.ZeroLowLatencyOkConsiderTwo, false,
                "0 image B : latence d'encodage minimale, mais compression un peu moindre (image légèrement " +
                "moins bonne à débit égal). Choix valable si vous privilégiez la latence ; sinon 2 images B " +
                "améliorent l'efficacité sans coût notable." + Guidance);
        }

        if (bFrames < HighBFramesThreshold)
        {
            return new BFramesAdvice(BFramesVerdict.ModerateGoodBalance, false,
                "Nombre d'images B modéré (1 à 4) : bon compromis entre compression et latence ; 2 est le " +
                "réglage courant et le défaut d'OBS. Rien a changer." + Guidance);
        }

        if (liveStreaming)
        {
            return new BFramesAdvice(BFramesVerdict.HighForLiveReduce, true,
                "Beaucoup d'images B en direct : au-delà de ~4, la latence d'encodage grimpe pour un gain de " +
                "compression marginal, et certains lecteurs/CDN s'en accommodent mal. Revenez vers 2 pour le " +
                "direct." + Guidance);
        }

        return new BFramesAdvice(BFramesVerdict.HighForRecordingAcceptable, false,
            "Beaucoup d'images B en enregistrement : acceptable, la latence n'importe pas hors direct et la " +
            "compression y gagne. Rien a changer si le fichier vous convient." + Guidance);
    }
}
