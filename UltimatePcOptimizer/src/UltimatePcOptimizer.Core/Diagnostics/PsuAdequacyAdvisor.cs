namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'adéquation de l'alimentation (PSU) d'un PC fixe.</summary>
public enum PsuAdequacyVerdict
{
    /// <summary>Puissance suffisante et pas d'instabilité : adéquate, une alim plus grosse n'aide pas.</summary>
    AdequateNoSymptom,
    /// <summary>Sous la puissance recommandée mais stable : risque latent, à surveiller/prévoir.</summary>
    UnderspecButStableMonitor,
    /// <summary>Sous la puissance recommandée ET instabilité sous charge : coupable probable.</summary>
    UnderspecLikelyCulprit,
    /// <summary>Puissance suffisante mais instabilité : chercher ailleurs (ou unité vieillissante).</summary>
    AdequateLookElsewhere
}

/// <summary>Bilan d'adéquation de l'alimentation + conseil guidé.</summary>
public sealed record PsuAdequacyAdvice(
    PsuAdequacyVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur l'ADÉQUATION de l'ALIMENTATION (PSU) d'un PC fixe, d'après
/// une instabilité sous charge observée (arrêts, redémarrages, écrans noirs) et le fait que l'alimentation
/// atteigne ou non la puissance recommandée des composants (spec fiche 36 — alimentation + règle de vérité
/// fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Une alimentation adéquate n'ajoute PAS de performance : une alim plus grosse ne « booste » rien. En
/// revanche, une alim INADÉQUATE provoque de l'instabilité sous charge (arrêts/redémarrages/écrans noirs),
/// surtout lors des pics transitoires des GPU modernes qui dépassent largement la consommation moyenne.</item>
/// <item>La QUALITÉ (rails, protections, âge) compte autant que les watts : une unité vieillissante ou bas de
/// gamme peut être en cause même « sur le papier » suffisante.</item>
/// <item>L'application ne peut pas mesurer la puissance de l'alim de façon fiable (pas de capteur standard) :
/// ce conseil est INFORMATIF, d'après la puissance déclarée face aux besoins des composants.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. Piloté par le symptôme ; l'instabilité a
/// beaucoup de causes, donc le verdict reste prudent. Guidé ; l'application ne modifie rien. Distinct de
/// <see cref="GpuOverclockAdvisor"/> (un overclock augmente la consommation) et de
/// <see cref="MemoryProfileAdvisor"/> (XMP/EXPO, autre cause fréquente d'instabilité).</para>
/// </summary>
public static class PsuAdequacyAdvisor
{
    private const string Guidance =
        " Conseil informatif et guidé (l'app ne peut pas mesurer la puissance de l'alim) ; l'application ne " +
        "modifie rien. Une alimentation adéquate n'ajoute pas de performance : aucune promesse de FPS.";

    public static PsuAdequacyAdvice Advise(bool instabilityUnderLoadObserved, bool psuMeetsRecommendedWattage)
    {
        if (instabilityUnderLoadObserved && !psuMeetsRecommendedWattage)
        {
            return new PsuAdequacyAdvice(PsuAdequacyVerdict.UnderspecLikelyCulprit, true,
                "Instabilité sous charge ET alimentation sous la puissance recommandée : l'alim est un coupable " +
                "probable — les pics transitoires dépassent sa capacité. Une alimentation de qualité et " +
                "correctement dimensionnée est le correctif ; écartez tout de même les autres causes." + Guidance);
        }

        if (instabilityUnderLoadObserved)
        {
            return new PsuAdequacyAdvice(PsuAdequacyVerdict.AdequateLookElsewhere, false,
                "Instabilité sous charge mais alimentation au niveau recommandé : la puissance n'est " +
                "probablement pas en cause — cherchez ailleurs (XMP/EXPO, overclock GPU, températures, " +
                "pilotes). Une unité vieillissante ou bas de gamme peut toutefois rester suspecte." + Guidance);
        }

        if (!psuMeetsRecommendedWattage)
        {
            return new PsuAdequacyAdvice(PsuAdequacyVerdict.UnderspecButStableMonitor, false,
                "Alimentation sous la puissance recommandée mais pas d'instabilité pour l'instant : risque " +
                "latent — les pics transitoires des GPU modernes peuvent dépasser la moyenne. Prévoyez une alim " +
                "correcte si vous ajoutez de la charge, sans action urgente." + Guidance);
        }

        return new PsuAdequacyAdvice(PsuAdequacyVerdict.AdequateNoSymptom, false,
            "Alimentation au niveau recommandé et pas d'instabilité : c'est adéquat. Une alimentation plus " +
            "grosse n'ajoute pas de performance ; la marge sert aux pics transitoires et à la longevité." +
            Guidance);
    }
}
