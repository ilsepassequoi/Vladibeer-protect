namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation du refroidissement (actions d'entretien/réglage).</summary>
public enum CoolingActionReadiness
{
    /// <summary>Aucune des trois actions n'est suggérée : refroidissement adéquat.</summary>
    Adequate,
    /// <summary>Au moins une action (boîtier, courbe ou pâte) gagnerait à être menée.</summary>
    ActionWouldImprove
}

/// <summary>Bilan composé des actions de refroidissement (boîtier + courbe + pâte).</summary>
public sealed record CoolingActionAssessment(
    CoolingActionReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les TROIS leviers de refroidissement pilotés par le symptôme — le FLUX D'AIR
/// du boîtier (<see cref="CaseAirflowAdvisor"/>), la COURBE DE VENTILATION (<see cref="FanCurveAdvisor"/>) et la
/// PÂTE THERMIQUE (<see cref="ThermalPasteAdvisor"/>) — en UN niveau de préparation lisible + UNE étape
/// prioritaire, pour répondre à « je throttle, par quoi commencer ? » (spec fiche 50 — refroidissement + règle
/// de vérité fiche 00).
///
/// <para>Ordre honnête, du MOINS cher/invasif au PLUS : d'abord le flux d'air et la poussière (nettoyage
/// gratuit), puis la courbe de ventilation (réglage gratuit), puis en DERNIER la pâte thermique (démontage).
/// L'étape mise en avant reprend MOT POUR MOT le conseil dominant déjà vérifié ; le résumé n'énumère que des
/// verdicts et rappelle la priorité.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — ces actions restaurent un refroidissement
/// prévu, elles ne dépassent pas l'origine. Ce n'est pas un conseiller (hors garde-fou de catalogue) mais il
/// porte son propre test anti-promesse de FPS. L'application ne fait rien et guide.</para>
/// </summary>
public static class CoolingActionReport
{
    public static CoolingActionAssessment Evaluate(
        CaseAirflowAdvice airflow, FanCurveAdvice fan, ThermalPasteAdvice paste)
    {
        ArgumentNullException.ThrowIfNull(airflow);
        ArgumentNullException.ThrowIfNull(fan);
        ArgumentNullException.ThrowIfNull(paste);

        bool anyAction = airflow.ChangeSuggested || fan.ChangeSuggested || paste.ChangeSuggested;

        CoolingActionReadiness readiness =
            anyAction ? CoolingActionReadiness.ActionWouldImprove : CoolingActionReadiness.Adequate;

        string primaryStep =
            airflow.ChangeSuggested ? airflow.Advice
            : fan.ChangeSuggested ? fan.Advice
            : paste.ChangeSuggested ? paste.Advice
            : airflow.Advice; // adéquat : ancre informative sur le niveau le moins cher

        return new CoolingActionAssessment(readiness, primaryStep, BuildSummary(airflow, fan, paste));
    }

    private static string BuildSummary(CaseAirflowAdvice airflow, FanCurveAdvice fan, ThermalPasteAdvice paste)
    {
        string airflowLabel = airflow.Verdict switch
        {
            CaseAirflowVerdict.NoThrottlingKeepClean => "boitier ok",
            CaseAirflowVerdict.CleanDustFirst => "poussiere a nettoyer",
            CaseAirflowVerdict.ImproveAirflow => "flux d'air a degager",
            _ => "boitier propre"
        };

        string fanLabel = fan.Verdict switch
        {
            FanCurveVerdict.BalancedNoChange => "courbe ok",
            FanCurveVerdict.ThrottlingRaiseCurve => "courbe a durcir",
            FanCurveVerdict.ThrottlingDespiteLoudFans => "ventilos satures",
            _ => "courbe a adoucir"
        };

        string pasteLabel = paste.Verdict switch
        {
            ThermalPasteVerdict.NoThrottlingNotNeeded => "pate ok",
            ThermalPasteVerdict.ThrottlingButRecentLookElsewhere => "pate ok (machine recente)",
            ThermalPasteVerdict.RuleOutCheaperCausesFirst => "pate: ecarter causes moins cheres",
            _ => "pate a changer"
        };

        string priority =
            airflow.ChangeSuggested ? "Priorite : boitier/poussiere (le moins cher)."
            : fan.ChangeSuggested ? "Priorite : la courbe de ventilation."
            : paste.ChangeSuggested ? "Priorite : la pate thermique (invasif, en dernier)."
            : "Refroidissement adequat.";

        return $"Refroidissement : {airflowLabel} \u00b7 {fanLabel} \u00b7 {pasteLabel}. {priority}";
    }
}
