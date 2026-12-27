namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le flux d'air du boîtier et la poussière.</summary>
public enum CaseAirflowVerdict
{
    /// <summary>Pas de throttling : refroidissement suffisant, garder filtres/aérations propres.</summary>
    NoThrottlingKeepClean,
    /// <summary>Throttling avec poussière visible : nettoyer d'abord (cause la moins chère).</summary>
    CleanDustFirst,
    /// <summary>Throttling, pas de poussière mais flux d'air entravé : dégager/améliorer la circulation.</summary>
    ImproveAirflow,
    /// <summary>Throttling, boîtier propre et dégagé : causes « boîtier » écartées, chercher plus loin.</summary>
    CaseLevelClearLookDeeper
}

/// <summary>Bilan du flux d'air / poussière + conseil guidé.</summary>
public sealed record CaseAirflowAdvice(
    CaseAirflowVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur le FLUX D'AIR du boîtier et la POUSSIÈRE — la cause la plus
/// courante et la MOINS CHÈRE de hausse des températures —, d'après un throttling thermique observé, la
/// présence de poussière et un flux d'air entravé (spec fiche 50 — refroidissement + règle de vérité
/// fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>La poussière accumulée sur les filtres, radiateurs et ventilateurs est la cause la plus fréquente de
/// hausse des températures dans le temps ; le nettoyage est GRATUIT et réversible.</item>
/// <item>Le flux d'air se dégrade si des aérations sont bouchées, le câblage mal rangé, ou le boîtier collé à
/// un mur ; il faut un équilibre entrée/sortie. Une légère surpression (plus d'entrée filtrée) limite l'entrée
/// de poussière par les interstices.</item>
/// <item>C'est la PREMIÈRE chose à vérifier en cas de throttling, AVANT d'ajuster la courbe de ventilation,
/// l'undervolt ou de changer la pâte. Cela RESTAURE le refroidissement prévu, ce n'est pas un gain au-delà de
/// l'origine.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. Piloté par le symptôme ; sans throttling, on ne
/// s'acharne pas. Guidé et réversible ; l'application ne fait rien. Distinct de <see cref="FanCurveAdvisor"/>
/// (vitesse des ventilateurs) et de <see cref="ThermalPasteAdvisor"/> (pâte thermique) — à tenter APRÈS avoir
/// écarté le niveau « boîtier ».</para>
/// </summary>
public static class CaseAirflowAdvisor
{
    private const string Guidance =
        " Entretien guidé et réversible ; l'application ne fait rien. Cela restaure le refroidissement prévu, " +
        "ce n'est pas un gain de performance : aucune promesse de FPS.";

    public static CaseAirflowAdvice Advise(
        bool thermalThrottlingObserved, bool dustBuildupPresent, bool airflowObstructed)
    {
        if (!thermalThrottlingObserved)
        {
            return new CaseAirflowAdvice(CaseAirflowVerdict.NoThrottlingKeepClean, false,
                "Pas de throttling thermique : le refroidissement est suffisant. Gardez simplement les filtres " +
                "et aérations propres de temps en temps (préventif) ; inutile de s'acharner." + Guidance);
        }

        if (dustBuildupPresent)
        {
            return new CaseAirflowAdvice(CaseAirflowVerdict.CleanDustFirst, true,
                "Throttling avec poussière visible : nettoyez d'abord les filtres, radiateurs et ventilateurs " +
                "— c'est la cause la plus courante et la moins chère. Profitez-en pour dégager les aérations " +
                "entravées s'il y en a." + Guidance);
        }

        if (airflowObstructed)
        {
            return new CaseAirflowAdvice(CaseAirflowVerdict.ImproveAirflow, true,
                "Throttling sans poussière mais flux d'air entravé : dégagez les aérations, éloignez le boîtier " +
                "des murs/tissus, rangez le câblage et assurez un équilibre entrée/sortie (une légère " +
                "surpression limite la poussière)." + Guidance);
        }

        return new CaseAirflowAdvice(CaseAirflowVerdict.CaseLevelClearLookDeeper, false,
            "Throttling mais boîtier propre et dégagé : les causes au niveau « boîtier » sont écartées. " +
            "Regardez plus loin — courbe de ventilation, pâte thermique (machine ancienne), undervolt, ou " +
            "température ambiante." + Guidance);
    }
}
