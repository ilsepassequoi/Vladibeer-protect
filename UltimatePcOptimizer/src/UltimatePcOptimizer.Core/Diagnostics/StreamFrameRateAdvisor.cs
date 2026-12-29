namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Cadence du flux diffusé (images par seconde en SORTIE d'encodeur).</summary>
public enum StreamFrameRate
{
    /// <summary>30 images/seconde.</summary>
    Thirty,
    /// <summary>60 images/seconde.</summary>
    Sixty,
    /// <summary>Cadence inconnue / non lue.</summary>
    Unknown
}

/// <summary>Verdict sur la cadence du flux diffusé.</summary>
public enum StreamFrameRateVerdict
{
    /// <summary>60 en sortie mais débit insuffisant : repasser à 30 pour une image nette.</summary>
    DropToThirtyForStarvedBitrate,
    /// <summary>30 sur contenu rapide avec débit suffisant : envisager 60 pour la fluidité.</summary>
    ConsiderSixtyForFastMotion,
    /// <summary>60 bien alimenté par le débit : bon choix, à garder.</summary>
    SixtyWellFedKeep,
    /// <summary>Contenu rapide mais débit insuffisant : 30 correct, augmenter le débit d'abord.</summary>
    ThirtyCorrectRaiseBitrateFirst,
    /// <summary>30 sur contenu peu dynamique : adapté et économe, rien à changer.</summary>
    ThirtyFineForContent,
    /// <summary>Cadence inconnue : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de la cadence du flux + conseil guidé.</summary>
public sealed record StreamFrameRateAdvice(
    StreamFrameRateVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la CADENCE DU FLUX DIFFUSÉ (images par seconde en SORTIE d'encodeur : 30 ou 60) —
/// à ne PAS confondre avec la cadence du JEU — d'après la cadence choisie, le caractère RAPIDE du contenu et
/// le fait que le débit disponible soit insuffisant pour alimenter 60 proprement (spec fiches 76/78 —
/// streaming + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>60 en sortie donne un mouvement bien plus fluide pour les spectateurs, précieux sur l'action rapide,
/// mais réclame nettement plus de débit (environ 1,5 à 2 fois celui de 30) pour rester propre.</item>
/// <item>À débit insuffisant, 60 devient flou / en blocs dans les mouvements : à débit égal, 30 donne alors une
/// image PLUS nette. Un 60 affamé est pire qu'un 30 propre.</item>
/// <item>Sur du contenu peu dynamique (discussion, jeu lent), 30 est tout à fait adapté et économe.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse sur la cadence du JEU — cela concerne la fluidité du
/// FLUX pour les spectateurs face au coût en débit. Complète <see cref="StreamOutputDownscaleAdvisor"/>
/// (résolution de sortie) et <see cref="StreamingBitrateAdvisor"/> / <see cref="StreamRateControlAdvisor"/>
/// (débit) sur l'axe de la cadence. Réglage guidé (logiciel de diffusion : OBS/Streamlabs), réversible ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class StreamFrameRateAdvisor
{
    private const string Guidance =
        " Réglage guidé (logiciel de diffusion : OBS/Streamlabs), réversible ; l'application ne modifie rien. " +
        "Il s'agit de la fluidité du FLUX pour les spectateurs face au coût en débit, pas de la cadence du JEU " +
        "(séparée) : aucune promesse sur les images en jeu.";

    public static StreamFrameRateAdvice Advise(
        StreamFrameRate frameRate,
        bool fastMotionContent,
        bool bitrateTooLowForSixty)
    {
        if (frameRate == StreamFrameRate.Unknown)
        {
            return new StreamFrameRateAdvice(StreamFrameRateVerdict.UnknownCannotJudge, false,
                "Cadence du flux inconnue (non lue) : impossible de conseiller sans la valeur et le type de " +
                "contenu." + Guidance);
        }

        if (frameRate == StreamFrameRate.Sixty)
        {
            return bitrateTooLowForSixty
                ? new StreamFrameRateAdvice(StreamFrameRateVerdict.DropToThirtyForStarvedBitrate, true,
                    "Flux en 60 ips mais le débit ne suffit pas à l'alimenter proprement : à débit égal, 30 ips " +
                    "donne une image NETTE là où un 60 ips affamé devient flou / en blocs dans les mouvements. " +
                    "Repassez à 30 ips, ou augmentez d'abord le débit / l'upload." + Guidance)
                : new StreamFrameRateAdvice(StreamFrameRateVerdict.SixtyWellFedKeep, false,
                    "Flux en 60 ips avec un débit suffisant : mouvement fluide, bon choix (surtout pour l'action " +
                    "rapide). À garder." + Guidance);
        }

        // frameRate == Thirty
        if (fastMotionContent)
        {
            return bitrateTooLowForSixty
                ? new StreamFrameRateAdvice(StreamFrameRateVerdict.ThirtyCorrectRaiseBitrateFirst, false,
                    "Contenu à mouvement rapide, mais le débit ne soutiendrait pas 60 ips proprement : 30 ips est " +
                    "le bon choix pour l'instant. Augmentez le débit / l'upload AVANT de viser 60 ips." + Guidance)
                : new StreamFrameRateAdvice(StreamFrameRateVerdict.ConsiderSixtyForFastMotion, true,
                    "Flux en 30 ips sur du contenu à mouvement rapide, avec un débit suffisant pour 60 ips : " +
                    "passer à 60 ips rendrait le mouvement bien plus fluide pour les spectateurs. À envisager." +
                    Guidance);
        }

        return new StreamFrameRateAdvice(StreamFrameRateVerdict.ThirtyFineForContent, false,
            "Flux en 30 ips sur du contenu peu dynamique (discussion, jeu lent) : c'est tout à fait adapté et " +
            "économe en débit. Rien à changer." + Guidance);
    }
}
