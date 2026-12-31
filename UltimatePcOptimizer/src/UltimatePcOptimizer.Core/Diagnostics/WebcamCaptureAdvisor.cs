namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Résolution de capture de la webcam (source distincte de l'encodeur).</summary>
public enum WebcamOutputLevel
{
    /// <summary>SD ou 720p : résolution modeste.</summary>
    LowSdOrHd720,
    /// <summary>1080p ou plus : haute résolution.</summary>
    Full1080OrHigher,
    /// <summary>Inconnue / non lue.</summary>
    Unknown
}

/// <summary>Verdict sur les réglages de capture de la webcam.</summary>
public enum WebcamCaptureVerdict
{
    /// <summary>Webcam à 60 i/s : envisager 30 i/s (rarement perceptible sur un visage, coût doublé).</summary>
    ConsiderThirtyForFacecam,
    /// <summary>Webcam haute résolution mais petite dans la scène : réduire (720p suffit à cette taille).</summary>
    LowerOversizedSmallCam,
    /// <summary>Webcam haute résolution et bien visible : résolution justifiée, à garder.</summary>
    HighResJustifiedKeep,
    /// <summary>Webcam modeste mais bien visible : montée possible si marge (optionnel).</summary>
    LowResMayRaiseIfProminent,
    /// <summary>Webcam modeste et discrète : bien dimensionnée, rien à changer.</summary>
    ModestWellMatchedKeep,
    /// <summary>Réglages inconnus : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan des réglages de capture de la webcam + conseil guidé.</summary>
public sealed record WebcamCaptureAdvice(
    WebcamCaptureVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur les réglages de capture de la WEBCAM en tant que SOURCE DISTINCTE de l'encodeur —
/// d'après sa résolution (SD/720p / 1080p+ / inconnue), sa cadence (60 vs 30 i/s) et sa PLACE dans la scène
/// (grande ou discrète) — spec fiches 76/78 (streaming) + règle de vérité fiche 00.
///
/// <para>Position honnête : la webcam est une source SUPPLÉMENTAIRE qui alimente l'encodeur en plus de la
/// capture du jeu. La capturer en haute résolution ou à 60 i/s consomme de la bande passante USB, du CPU
/// (décodage/mise à l'échelle) et peut concurrencer la capture du jeu. Or les spectateurs voient la webcam à
/// sa TAILLE dans la scène : au-delà de cette taille, la résolution est gaspillée, et 60 i/s sur un visage
/// (mouvement lent) est rarement perceptible, contrairement à l'action rapide d'un jeu.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS en jeu — il s'agit du COÛT de la source webcam
/// (USB/CPU) et de son adéquation à la scène, pas de la cadence du jeu. Distinct de
/// <see cref="StreamOutputDownscaleAdvisor"/> (résolution de SORTIE du flux), <see cref="StreamFrameRateAdvisor"/>
/// (cadence du flux entier) et <see cref="UsbControllerSharingAdvisor"/> (topologie USB). Réglage guidé
/// (propriétés de la source dans OBS/Streamlabs), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class WebcamCaptureAdvisor
{
    private const string Guidance =
        " Réglage guidé (propriétés de la source webcam dans OBS/Streamlabs), réversible ; l'application ne " +
        "modifie rien. Il s'agit du coût de la source (USB/CPU) et de son adéquation à la scène, pas de la " +
        "cadence du jeu : aucune promesse de FPS.";

    public static WebcamCaptureAdvice Advise(
        WebcamOutputLevel level,
        bool sixtyFrames,
        bool prominentInLayout)
    {
        if (level == WebcamOutputLevel.Unknown)
        {
            return new WebcamCaptureAdvice(WebcamCaptureVerdict.UnknownCannotJudge, false,
                "Réglages de la webcam inconnus (non lus) : impossible de conseiller sans la résolution, la " +
                "cadence et la place dans la scène." + Guidance);
        }

        // La cadence est le gaspillage le plus simple à corriger sur un visage.
        if (sixtyFrames)
        {
            return new WebcamCaptureAdvice(WebcamCaptureVerdict.ConsiderThirtyForFacecam, true,
                "Webcam capturée à 60 ips : pour un visage (mouvement lent), 60 ips est rarement perceptible et " +
                "coûte environ le double en USB/CPU par rapport à 30 ips. Passez la source à 30 ips (gardez 60 " +
                "pour la capture du JEU si besoin, c'est une source séparée)." + Guidance);
        }

        if (level == WebcamOutputLevel.Full1080OrHigher)
        {
            return prominentInLayout
                ? new WebcamCaptureAdvice(WebcamCaptureVerdict.HighResJustifiedKeep, false,
                    "Webcam en 1080p+ et bien visible dans la scène : la résolution est justifiée par la taille " +
                    "d'affichage. À garder (surveillez tout de même le coût USB/CPU si la capture du jeu souffre)." +
                    Guidance)
                : new WebcamCaptureAdvice(WebcamCaptureVerdict.LowerOversizedSmallCam, true,
                    "Webcam capturée en 1080p+ mais affichée en petit dans la scène : au-delà de la taille " +
                    "d'affichage la résolution est gaspillée. Réduisez la source (720p suffit largement à cette " +
                    "taille) pour libérer de la bande passante USB et du CPU." + Guidance);
        }

        // LowSdOrHd720
        return prominentInLayout
            ? new WebcamCaptureAdvice(WebcamCaptureVerdict.LowResMayRaiseIfProminent, false,
                "Webcam modeste (SD/720p) mais bien visible dans la scène : si la webcam et l'USB/CPU ont de la " +
                "marge, monter en 1080p améliorerait la netteté à cette taille. Optionnel, rien d'obligatoire." +
                Guidance)
            : new WebcamCaptureAdvice(WebcamCaptureVerdict.ModestWellMatchedKeep, false,
                "Webcam modeste (SD/720p) et discrète dans la scène : bien dimensionnée, économe en USB/CPU. " +
                "Rien à changer." + Guidance);
    }
}
