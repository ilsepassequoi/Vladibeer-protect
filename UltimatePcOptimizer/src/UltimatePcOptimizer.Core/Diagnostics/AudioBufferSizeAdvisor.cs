namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la taille du tampon audio (latence vs stabilité).</summary>
public enum AudioBufferSizeVerdict
{
    /// <summary>Aucun réglage de tampon exposé (audio Windows partagé automatique) : rien à ajuster.</summary>
    NotExposedNoAction,
    /// <summary>Craquements / coupures : tampon trop petit pour la charge DPC actuelle. L'augmenter d'un cran.</summary>
    RaiseBufferToStopCrackle,
    /// <summary>Stable et faible latence importante : on PEUT tenter de baisser d'un cran (revenir au moindre craquement).</summary>
    StableOptionalLowerForLatency,
    /// <summary>Stable et latence non critique : laisser tel quel.</summary>
    BufferFineNoChange
}

/// <summary>Bilan de la taille du tampon audio + conseil guidé.</summary>
public sealed record AudioBufferSizeAdvice(
    AudioBufferSizeVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la TAILLE DU TAMPON AUDIO (buffer), là où elle est réglable — pilote ASIO, interface
/// audio pro, logiciel de monitoring — d'après que ce réglage soit EXPOSÉ, que des CRAQUEMENTS / coupures soient
/// entendus, et que la FAIBLE LATENCE audio compte réellement (monitoring micro en temps réel, musique/rythme,
/// performance live) — spec fiches 73/74 (audio) + règle de vérité fiche 00.
///
/// <para>Position honnête : un tampon PLUS PETIT réduit la latence audio mais augmente le risque de craquements
/// et de coupures quand la charge DPC du système est élevée ; un tampon PLUS GRAND est plus stable, au prix
/// d'une latence plus longue. Il n'y a pas de « bon » chiffre universel : on augmente pour faire cesser les
/// craquements, on tente de baisser seulement si la latence gêne et qu'il n'y a pas de craquement — en revenant
/// en arrière au premier symptôme.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> ne s'applique PAS quand aucun réglage de tampon n'est exposé (l'audio
/// Windows en mode partagé le gère automatiquement) — on le dit plutôt que de prétendre un réglage. Aucune
/// promesse de FPS : il s'agit de latence et de propreté AUDIO, pas de cadence de jeu. Si les craquements
/// persistent même à tampon plus grand, la cause est une latence DPC élevée : voir
/// <see cref="DpcLatencyAdvisor"/>. Distinct de <see cref="AudioSampleRateAdvisor"/> (fréquence
/// d'échantillonnage). Réglage guidé (panneau du pilote ASIO / de l'interface), réversible ; l'application ne
/// modifie rien.</para>
/// </summary>
public static class AudioBufferSizeAdvisor
{
    private const string Guidance =
        " Réglage guidé (panneau du pilote ASIO / de l'interface audio), réversible ; l'application ne modifie " +
        "rien. Il s'agit de latence et de propreté audio, pas de cadence de jeu : aucune promesse de FPS.";

    public static AudioBufferSizeAdvice Advise(
        bool bufferSettingAdjustable,
        bool cracklingOrDropouts,
        bool latencySensitiveMonitoring)
    {
        if (!bufferSettingAdjustable)
        {
            return new AudioBufferSizeAdvice(AudioBufferSizeVerdict.NotExposedNoAction, false,
                "Aucun réglage de tampon audio n'est exposé dans votre chaîne actuelle (l'audio Windows en mode " +
                "partagé gère cela automatiquement) : il n'y a rien à ajuster ici." + Guidance);
        }

        if (cracklingOrDropouts)
        {
            return new AudioBufferSizeAdvice(AudioBufferSizeVerdict.RaiseBufferToStopCrackle, true,
                "Des craquements / coupures indiquent un tampon trop petit pour la charge DPC actuelle du système : " +
                "augmentez la taille du tampon d'un cran jusqu'à ce que les craquements cessent, en acceptant un peu " +
                "plus de latence audio. S'ils persistent même à tampon plus grand, la cause est une latence DPC " +
                "élevée (voir DpcLatencyAdvisor)." + Guidance);
        }

        return latencySensitiveMonitoring
            ? new AudioBufferSizeAdvice(AudioBufferSizeVerdict.StableOptionalLowerForLatency, false,
                "Aucun craquement et la faible latence compte (monitoring micro en temps réel, musique/rythme) : " +
                "le tampon est stable. Vous POUVEZ tenter de le baisser d'un cran pour moins de latence, mais " +
                "revenez au réglage précédent au premier craquement. Optionnel, pas une correction nécessaire." + Guidance)
            : new AudioBufferSizeAdvice(AudioBufferSizeVerdict.BufferFineNoChange, false,
                "Aucun craquement et la latence audio n'est pas critique pour votre usage : laissez le tampon tel " +
                "quel, il fait son office." + Guidance);
    }
}
