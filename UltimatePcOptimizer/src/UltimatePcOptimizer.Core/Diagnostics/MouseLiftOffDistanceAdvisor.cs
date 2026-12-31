namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la distance de décollement (lift-off distance, LOD) de la souris.</summary>
public enum MouseLiftOffDistanceVerdict
{
    /// <summary>Aucun symptôme : la LOD convient à la configuration, rien à changer.</summary>
    NoSymptomFine,
    /// <summary>Sauts du curseur au repositionnement : LOD trop haute, l'abaisser.</summary>
    JumpsLowerLod,
    /// <summary>Pertes de suivi : LOD trop basse pour la surface, remonter ou recalibrer.</summary>
    CutsOutRaiseOrCalibrate,
    /// <summary>Sauts ET pertes de suivi : recalibrer le capteur à la surface réelle.</summary>
    BothCalibrateToSurface
}

/// <summary>Bilan de la distance de décollement + conseil guidé.</summary>
public sealed record MouseLiftOffDistanceAdvice(
    MouseLiftOffDistanceVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur la DISTANCE DE DÉCOLLEMENT (lift-off distance, LOD) — la
/// hauteur à laquelle on peut lever la souris avant que le capteur cesse de suivre —, d'après l'observation de
/// sauts du curseur au repositionnement et/ou de pertes de suivi (spec fiche 67 — périphériques + règle de
/// vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Une LOD TROP HAUTE fait que, lorsqu'on lève et repositionne la souris (fréquent en basse
/// sensibilité), le suivi continue pendant la levée et provoque une dérive/un saut non voulu de la visée.</item>
/// <item>Une LOD TROP BASSE peut couper le suivi prématurément ou de façon incohérente sur une surface
/// irrégulière.</item>
/// <item>L'objectif : une LOD basse pour qui repositionne souvent (basse sensibilité), mais pas au point de
/// couper le suivi. Beaucoup de souris permettent de régler/calibrer la LOD à la surface.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de constance du suivi / précision de
/// visée, pas de cadence. Piloté par le symptôme : sans saut ni perte de suivi, on ne touche à rien. Distinct
/// de <see cref="MouseSurfaceAdvisor"/> (qualité de suivi liée à la SURFACE) ; les deux peuvent se recouper
/// (une recalibration à la surface règle souvent la LOD). Réglage guidé et réversible (logiciel de la souris /
/// calibration) ; l'application ne modifie rien.</para>
/// </summary>
public static class MouseLiftOffDistanceAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (réglage/calibration de la LOD dans le logiciel de la souris) ; " +
        "l'application ne modifie rien. Il s'agit de constance du suivi, pas de performance : aucune promesse " +
        "de FPS.";

    public static MouseLiftOffDistanceAdvice Advise(bool cursorJumpsOnReposition, bool trackingCutsOut)
    {
        if (cursorJumpsOnReposition && trackingCutsOut)
        {
            return new MouseLiftOffDistanceAdvice(MouseLiftOffDistanceVerdict.BothCalibrateToSurface, true,
                "Sauts du curseur au repositionnement ET pertes de suivi : la LOD/calibration est déréglée dans " +
                "les deux sens. Recalibrez le capteur à votre surface réelle (une calibration correcte fixe une " +
                "LOD cohérente) ; si la souris ne peut pas calibrer, la surface est peut-être inadaptée (voir le " +
                "conseil de surface)." + Guidance);
        }

        if (cursorJumpsOnReposition)
        {
            return new MouseLiftOffDistanceAdvice(MouseLiftOffDistanceVerdict.JumpsLowerLod, true,
                "Le curseur saute/dérive quand vous levez et repositionnez la souris : la LOD est trop haute, " +
                "abaissez-la (ou calibrez-la à votre surface). Cela aide surtout en basse sensibilité, où l'on " +
                "repositionne souvent." + Guidance);
        }

        if (trackingCutsOut)
        {
            return new MouseLiftOffDistanceAdvice(MouseLiftOffDistanceVerdict.CutsOutRaiseOrCalibrate, true,
                "Le suivi se coupe pendant l'usage normal : la LOD est peut-être trop basse pour votre surface. " +
                "Remontez-la légèrement ou recalibrez à la surface ; vérifiez aussi la surface/le capteur (voir " +
                "le conseil de surface)." + Guidance);
        }

        return new MouseLiftOffDistanceAdvice(MouseLiftOffDistanceVerdict.NoSymptomFine, false,
            "Ni saut du curseur au repositionnement ni perte de suivi : la distance de décollement convient à " +
            "votre configuration, rien à changer." + Guidance);
    }
}
