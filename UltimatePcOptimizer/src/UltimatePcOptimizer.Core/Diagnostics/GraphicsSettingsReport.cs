namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation des réglages graphiques (leviers de budget GPU).</summary>
public enum GraphicsSettingsReadiness
{
    /// <summary>Aucun des quatre leviers ne suggère de changement : réglages équilibrés.</summary>
    Balanced,
    /// <summary>Au moins un levier gagnerait à être baissé pour libérer du budget GPU.</summary>
    ActionWouldFreeBudget
}

/// <summary>Bilan composé des réglages graphiques (RT + ombres + anticrénelage + occlusion ambiante).</summary>
public sealed record GraphicsSettingsAssessment(
    GraphicsSettingsReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les QUATRE leviers graphiques d'un jeu — le LANCER DE RAYONS
/// (<see cref="RayTracingAdvisor"/>), la QUALITÉ DES OMBRES (<see cref="ShadowQualityAdvisor"/>),
/// l'ANTICRÉNELAGE (<see cref="AntiAliasingAdvisor"/>) et l'OCCLUSION AMBIANTE
/// (<see cref="AmbientOcclusionAdvisor"/>) — en UN niveau de préparation lisible + UNE étape prioritaire, pour
/// répondre à « le GPU plafonne, que baisser d'abord ? » (spec fiches 53–62 — réglages graphiques + règle de
/// vérité fiche 00).
///
/// <para>Ordre honnête, du plus GROS coût au plus petit : lancer de rayons → ombres → anticrénelage →
/// occlusion ambiante. L'étape mise en avant reprend MOT POUR MOT le conseil dominant déjà vérifié (le
/// premier levier, dans cet ordre, qui suggère un changement) ; le résumé n'énumère que des verdicts et
/// rappelle l'ordre.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — baisser ces réglages rend du budget GPU au
/// prix de l'image, c'est un arbitrage et non un gain. Ce n'est pas un conseiller (hors garde-fou de
/// catalogue) mais il porte son propre test anti-promesse de FPS (sur l'étape ET le résumé). L'application ne
/// fait rien et guide (options du jeu / panneau du pilote laissés à l'utilisateur).</para>
/// </summary>
public static class GraphicsSettingsReport
{
    public static GraphicsSettingsAssessment Evaluate(
        RayTracingAdvice rayTracing,
        ShadowQualityAdvice shadows,
        AntiAliasingAdvice antiAliasing,
        AmbientOcclusionAdvice ambientOcclusion)
    {
        ArgumentNullException.ThrowIfNull(rayTracing);
        ArgumentNullException.ThrowIfNull(shadows);
        ArgumentNullException.ThrowIfNull(antiAliasing);
        ArgumentNullException.ThrowIfNull(ambientOcclusion);

        bool anyAction = rayTracing.ChangeSuggested || shadows.ChangeSuggested
            || antiAliasing.ChangeSuggested || ambientOcclusion.ChangeSuggested;

        GraphicsSettingsReadiness readiness =
            anyAction ? GraphicsSettingsReadiness.ActionWouldFreeBudget : GraphicsSettingsReadiness.Balanced;

        // Étape dominante, du plus gros levier au plus petit ; reprise MOT POUR MOT.
        string step =
            rayTracing.ChangeSuggested ? rayTracing.Advice
            : shadows.ChangeSuggested ? shadows.Advice
            : antiAliasing.ChangeSuggested ? antiAliasing.Advice
            : ambientOcclusion.ChangeSuggested ? ambientOcclusion.Advice
            : rayTracing.Advice; // aucun levier à baisser : l'état du plus gros levier résume la situation

        return new GraphicsSettingsAssessment(readiness, step,
            BuildSummary(rayTracing, shadows, antiAliasing, ambientOcclusion));
    }

    private static string BuildSummary(
        RayTracingAdvice rt, ShadowQualityAdvice sh, AntiAliasingAdvice aa, AmbientOcclusionAdvice ao)
    {
        string rtLabel = rt.Verdict switch
        {
            RayTracingVerdict.NotSupportedNothingToDo => "RT n/a",
            RayTracingVerdict.CompetitiveDisableForFrames or RayTracingVerdict.GpuBoundDisableOrLower => "RT a baisser",
            RayTracingVerdict.CompetitiveKeepOff or RayTracingVerdict.GpuBoundKeepOff => "RT off ok",
            RayTracingVerdict.EnabledWithHeadroomFine => "RT ok",
            _ => "RT optionnel"
        };

        string shLabel = sh.Verdict switch
        {
            ShadowQualityVerdict.LowerFromUltraBigRecovery or ShadowQualityVerdict.LowerFromHighModest => "ombres a baisser",
            ShadowQualityVerdict.UltraDiminishingReturns => "ombres ultra",
            ShadowQualityVerdict.BalancedKeep => "ombres ok",
            _ => "ombres basses"
        };

        string aaLabel = aa.Verdict switch
        {
            AntiAliasingVerdict.LowerFromExpensiveMsaa => "AA a baisser",
            AntiAliasingVerdict.FxaaBlursPreferSmaa => "AA: SMAA",
            _ => "AA ok"
        };

        string aoLabel = ao.Verdict switch
        {
            AmbientOcclusionVerdict.LowerFromRtaoExpensive => "AO a baisser",
            _ => "AO ok"
        };

        string priority =
            rt.ChangeSuggested ? "Priorite : baisser le lancer de rayons (plus gros cout)."
            : sh.ChangeSuggested ? "Priorite : baisser les ombres."
            : aa.ChangeSuggested ? "Priorite : alleger l'anticrenelage."
            : ao.ChangeSuggested ? "Priorite : l'occlusion ambiante (petit gain)."
            : "Reglages graphiques equilibres.";

        return $"Reglages graphiques : {rtLabel} \u00b7 {shLabel} \u00b7 {aaLabel} \u00b7 {aoLabel}. {priority} " +
               "Ordre du plus gros levier : lancer de rayons \u2192 ombres \u2192 anticrenelage \u2192 occlusion ambiante.";
    }
}
