namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État global des leviers de cadence (reconstruction + génération d'images).</summary>
public enum RenderingBoostReadiness
{
    /// <summary>Aucun levier disponible (ni reconstruction ni génération d'images proposées).</summary>
    NoLeversAvailable,
    /// <summary>Une action concrète est recommandée (reconstruction à essayer, ou génération à corriger).</summary>
    ActionRecommended,
    /// <summary>Leviers réglés : rien à changer dans l'état actuel.</summary>
    LeversSettled
}

/// <summary>Bilan composite des leviers de cadence.</summary>
public sealed record RenderingBoostAssessment(
    RenderingBoostReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, deux conseils déjà produits — la mise à l'échelle par reconstruction
/// (<see cref="UpscalingAdvisor"/>) et la génération d'images (<see cref="FrameGenerationAdvisor"/>) — en UN
/// état lisible pour les « leviers de cadence » (spec fiche 67 — affichage + règle de vérité fiche 00). Les
/// deux conseils doivent décrire le même jeu.
///
/// <para>Règle d'ordre honnête : la RECONSTRUCTION est le levier préféré (elle n'ajoute PAS de latence) ; la
/// génération d'images vient ENSUITE (elle ajoute de la latence). L'étape mise en avant respecte cet ordre :
/// <list type="number">
/// <item>Les deux non pris en charge → aucun levier disponible (étape = message « non pris en charge » de la
/// reconstruction).</item>
/// <item>Une action de reconstruction est conseillée (essayer « Qualité ») → elle passe EN PREMIER (étape =
/// conseil reconstruction).</item>
/// <item>Sinon, une action de génération d'images est conseillée (la désactiver en contexte défavorable) →
/// étape = conseil génération d'images.</item>
/// <item>Sinon → leviers réglés (étape = conseil reconstruction, informatif).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> l'étape mise en avant REPREND mot pour mot le conseil dominant déjà
/// vérifié (aucune promesse de FPS n'y est introduite) ; le résumé n'énumère que des verdicts et rappelle
/// l'ordre reconstruction → génération d'images. Rien n'est modifié par l'application. Ce rapport n'est pas un
/// conseiller (donc hors garde-fou de catalogue), mais il porte son propre test anti-promesse de FPS.</para>
/// </summary>
public static class RenderingBoostReport
{
    public static RenderingBoostAssessment Evaluate(UpscalingAdvice upscaling, FrameGenerationAdvice frameGeneration)
    {
        ArgumentNullException.ThrowIfNull(upscaling);
        ArgumentNullException.ThrowIfNull(frameGeneration);

        bool neitherSupported =
            upscaling.Verdict == UpscalingVerdict.NotSupportedByGame &&
            frameGeneration.Verdict == FrameGenerationVerdict.NotSupportedByGame;

        RenderingBoostReadiness readiness;
        string primaryStep;

        if (neitherSupported)
        {
            readiness = RenderingBoostReadiness.NoLeversAvailable;
            primaryStep = upscaling.Advice;
        }
        else if (upscaling.ChangeSuggested)
        {
            // La reconstruction (sans latence) passe en premier.
            readiness = RenderingBoostReadiness.ActionRecommended;
            primaryStep = upscaling.Advice;
        }
        else if (frameGeneration.ChangeSuggested)
        {
            readiness = RenderingBoostReadiness.ActionRecommended;
            primaryStep = frameGeneration.Advice;
        }
        else
        {
            readiness = RenderingBoostReadiness.LeversSettled;
            primaryStep = upscaling.Advice;
        }

        return new RenderingBoostAssessment(readiness, primaryStep, BuildSummary(upscaling, frameGeneration, readiness));
    }

    private static string BuildSummary(
        UpscalingAdvice upscaling, FrameGenerationAdvice frameGeneration, RenderingBoostReadiness readiness)
    {
        string recon = upscaling.Verdict switch
        {
            UpscalingVerdict.NotSupportedByGame => "non prise en charge",
            UpscalingVerdict.SupportedCpuBoundLimited => "goulot CPU (gain limité)",
            UpscalingVerdict.SupportedOffTryQuality => "a essayer (Qualite)",
            UpscalingVerdict.EnabledQualityGoodChoice => "mode qualite (bon equilibre)",
            UpscalingVerdict.EnabledAggressiveModeTradeoff => "mode agressif (image plus molle)",
            _ => upscaling.Verdict.ToString()
        };

        string fg = frameGeneration.Verdict switch
        {
            FrameGenerationVerdict.NotSupportedByGame => "non prise en charge",
            FrameGenerationVerdict.CompetitiveAvoidLatency => "competition (a eviter)",
            FrameGenerationVerdict.LowBaseFrameRateNotRecommended => "base trop basse (deconseillee)",
            FrameGenerationVerdict.EnabledSmoothnessTradeoff => "active (fluidite vs latence)",
            FrameGenerationVerdict.SupportedOffOptionalForSmoothness => "option de fluidite",
            _ => frameGeneration.Verdict.ToString()
        };

        string overall = readiness switch
        {
            RenderingBoostReadiness.NoLeversAvailable => "aucun levier disponible",
            RenderingBoostReadiness.ActionRecommended => "une action est recommandee",
            RenderingBoostReadiness.LeversSettled => "leviers regles",
            _ => readiness.ToString()
        };

        return $"Reconstruction : {recon} \u00b7 Generation d'images : {fg} \u2192 {overall}. " +
               "Regle : essayer d'abord la reconstruction (sans latence), la generation d'images ensuite (latence).";
    }
}
