namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la surface de suivi de la souris.</summary>
public enum MouseSurfaceVerdict
{
    /// <summary>Surface adaptée, aucun symptôme : rien à faire.</summary>
    SuitableNoSymptomFine,
    /// <summary>Surface adaptée mais symptôme : vérifier capteur/patins/propreté, sinon chercher ailleurs.</summary>
    SuitableButSymptomInvestigate,
    /// <summary>Surface inadaptée sans symptôme : tapis optionnel (capteurs modernes tolérants).</summary>
    UnsuitableNoSymptomOptional,
    /// <summary>Surface inadaptée + symptôme de suivi : utiliser un tapis adapté.</summary>
    UnsuitableWithSymptomUsePad
}

/// <summary>Bilan de surface de souris + conseil guidé.</summary>
public sealed record MouseSurfaceAdvice(
    MouseSurfaceVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur la SURFACE de suivi de la souris (le capteur optique/laser
/// image la surface pour suivre le mouvement), d'après le caractère adapté de la surface et un symptôme de
/// suivi observé (sauts du curseur, tremblement, décrochages/spin-out, mouvement irrégulier) (spec fiche 67 —
/// périphériques + règle de vérité fiche 00).
///
/// <para>Position honnête (anti-placebo) :
/// <list type="bullet">
/// <item>Les capteurs modernes suivent correctement sur beaucoup de surfaces : un tapis n'est PAS obligatoire
/// pour tout le monde — c'est piloté par le symptôme.</item>
/// <item>Les problèmes apparaissent surtout sur le verre, le miroir, les surfaces très brillantes ou
/// réfléchissantes, ou un plan sale/usé : un tapis de qualité adapté au capteur (tissu ou rigide) corrige.</item>
/// <item>Une surface constante aide aussi la mémoire musculaire pour la visée, mais cela relève de la
/// PRÉFÉRENCE, pas d'un défaut de suivi.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de la PRÉCISION DE SUIVI de
/// l'entrée, pas de la cadence de rendu. Le changement n'est suggéré qu'en réaction à un symptôme de suivi sur
/// une surface inadaptée. Distinct des réglages LOGICIELS de la souris — <see cref="MouseInputAdvisor"/>
/// (taux de scrutation), <see cref="PointerPrecisionAdvisor"/> (accélération) et
/// <see cref="PointerSpeedAdvisor"/> (vitesse) : ici, la SURFACE physique. Correctif guidé (utiliser/nettoyer
/// un tapis) ; l'application ne modifie rien.</para>
/// </summary>
public static class MouseSurfaceAdvisor
{
    private const string Guidance =
        " Correctif guidé, réversible (physique : surface/tapis) ; l'application ne modifie rien. Le sujet est " +
        "la précision de suivi de l'entrée, pas la cadence de rendu : aucune promesse de FPS.";

    public static MouseSurfaceAdvice Advise(bool surfaceSuitable, bool trackingSymptomObserved)
    {
        if (surfaceSuitable)
        {
            if (trackingSymptomObserved)
            {
                return new MouseSurfaceAdvice(MouseSurfaceVerdict.SuitableButSymptomInvestigate, false,
                    "La surface est adaptée mais un problème de suivi est observé (sauts, tremblement, " +
                    "décrochages) : vérifiez la poussière sur la lentille du capteur, l'état des patins et la " +
                    "propreté du tapis ; si tout est propre, cherchez ailleurs (taux de scrutation, DPI, pilote)." +
                    Guidance);
            }

            return new MouseSurfaceAdvice(MouseSurfaceVerdict.SuitableNoSymptomFine, false,
                "Surface adaptée et aucun problème de suivi : rien à faire." + Guidance);
        }

        if (trackingSymptomObserved)
        {
            return new MouseSurfaceAdvice(MouseSurfaceVerdict.UnsuitableWithSymptomUsePad, true,
                "Problème de suivi (sauts, tremblement, décrochages) sur une surface peu adaptée (verre, surface " +
                "très brillante/réfléchissante, ou sans tapis) : utilisez un tapis de qualité adapté au capteur " +
                "(tissu ou rigide) — c'est le correctif le plus ciblé." + Guidance);
        }

        return new MouseSurfaceAdvice(MouseSurfaceVerdict.UnsuitableNoSymptomOptional, false,
            "La surface n'est pas idéale, mais aucun problème de suivi n'est signalé : les capteurs modernes " +
            "tolèrent beaucoup de surfaces, un tapis reste optionnel tant qu'aucun symptôme n'apparaît (il aide " +
            "toutefois la constance pour la visée)." + Guidance);
    }
}
