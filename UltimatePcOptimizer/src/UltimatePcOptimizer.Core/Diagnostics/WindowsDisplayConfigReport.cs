namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État global de la configuration d'affichage côté Windows (fréquence sélectionnée + mise à l'échelle).</summary>
public enum WindowsDisplayConfigReadiness
{
    /// <summary>Configuration d'affichage Windows correcte : rien à corriger.</summary>
    Correct,
    /// <summary>Au moins un réglage d'affichage Windows gagnerait à être ajusté.</summary>
    ActionWouldImprove
}

/// <summary>Bilan composite de la configuration d'affichage Windows.</summary>
public sealed record WindowsDisplayConfigAssessment(
    WindowsDisplayConfigReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les deux conseils de CONFIGURATION D'AFFICHAGE CÔTÉ WINDOWS déjà produits —
/// la fréquence d'affichage sélectionnée vs le maximum de la dalle (<see cref="RefreshRateSelectionAdvisor"/>)
/// et le mode de mise à l'échelle d'une résolution non native (<see cref="DisplayScalingModeAdvisor"/>) — en UN
/// état lisible (spec fiche 23/67 + règle de vérité fiche 00).
///
/// <para>Angle DISTINCT des rapports d'affichage existants : <see cref="DisplaySetupReadinessReport"/> juge la
/// FAISABILITÉ du mode (plage de couleurs + bande passante du lien/câble) et <see cref="ColorOutputReport"/> la
/// FIDÉLITÉ des couleurs ; ici on ne regarde que deux RÉGLAGES que l'utilisateur ajuste dans les Paramètres
/// d'affichage de Windows : l'affichage est-il à sa fréquence maximale, et la mise à l'échelle déforme-t-elle la
/// géométrie.</para>
///
/// <para>Règle d'ordre honnête pour l'étape mise en avant :
/// <list type="number">
/// <item>La fréquence est réglée sous le maximum → EN PREMIER (correctif gratuit le plus courant et le plus
/// visible).</item>
/// <item>Sinon le mode de mise à l'échelle demande un changement → ENSUITE.</item>
/// <item>Sinon rien à corriger (étape = message de fréquence, informatif).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> l'étape mise en avant REPREND mot pour mot le conseil dominant déjà
/// vérifié (aucune promesse de nombre d'images n'y est introduite) ; le résumé n'énumère que des verdicts.
/// L'application ne modifie rien. Ce rapport n'est pas un conseiller (donc hors garde-fou de catalogue), mais il
/// porte son propre test anti-promesse de FPS.</para>
/// </summary>
public static class WindowsDisplayConfigReport
{
    public static WindowsDisplayConfigAssessment Evaluate(
        RefreshRateSelectionAdvice refreshRate, DisplayScalingModeAdvice scalingMode)
    {
        ArgumentNullException.ThrowIfNull(refreshRate);
        ArgumentNullException.ThrowIfNull(scalingMode);

        bool anyAction = refreshRate.ChangeSuggested || scalingMode.ChangeSuggested;

        string primaryStep;
        if (refreshRate.ChangeSuggested)
            primaryStep = refreshRate.Advice;
        else if (scalingMode.ChangeSuggested)
            primaryStep = scalingMode.Advice;
        else
            primaryStep = refreshRate.Advice; // tout est correct : message de fréquence comme ancre informative

        var readiness = anyAction
            ? WindowsDisplayConfigReadiness.ActionWouldImprove
            : WindowsDisplayConfigReadiness.Correct;

        return new WindowsDisplayConfigAssessment(readiness, primaryStep,
            BuildSummary(refreshRate, scalingMode, readiness));
    }

    private static string BuildSummary(
        RefreshRateSelectionAdvice refreshRate, DisplayScalingModeAdvice scalingMode,
        WindowsDisplayConfigReadiness readiness)
    {
        string refreshLabel = refreshRate.Verdict switch
        {
            RefreshRateSelectionVerdict.Unknown => "inconnue",
            RefreshRateSelectionVerdict.AtMaxOptimal => "au maximum",
            RefreshRateSelectionVerdict.BelowMaxRaiseIt => "sous le maximum (a monter)",
            RefreshRateSelectionVerdict.SelectionAboveMaxInconsistent => "incoherente",
            _ => refreshRate.Verdict.ToString()
        };

        string scalingLabel = scalingMode.Verdict switch
        {
            DisplayScalingModeVerdict.NativeNoScalingActive => "native (sans mise a l'echelle)",
            DisplayScalingModeVerdict.AspectRatioCorrectGeometry => "rapport conserve (geometrie correcte)",
            DisplayScalingModeVerdict.StretchedCompetitivePreference => "etire (preference competitive)",
            DisplayScalingModeVerdict.StretchedNonCompetitiveDistorts => "etire hors competition (deforme)",
            DisplayScalingModeVerdict.NoScalingCenteredDeliberate => "centre 1:1 (delibere)",
            _ => scalingMode.Verdict.ToString()
        };

        string overall = readiness == WindowsDisplayConfigReadiness.ActionWouldImprove
            ? "un reglage d'affichage Windows gagnerait a etre ajuste"
            : "configuration d'affichage Windows correcte";

        return $"Frequence selectionnee : {refreshLabel} \u00b7 Mise a l'echelle : {scalingLabel} \u2192 " +
               $"{overall}. Reglages cote Windows (Parametres > Affichage), distincts de la faisabilite du mode " +
               "(cable/signal) et de la fidelite des couleurs.";
    }
}
