namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Préparation globale de l'encodeur de diffusion.</summary>
public enum StreamEncoderReadiness
{
    /// <summary>Réglages d'encodeur sains : rien à corriger.</summary>
    Ready,
    /// <summary>Fonctionne, mais un réglage gagnerait à être ajusté.</summary>
    Usable,
    /// <summary>Un réglage pénalise la diffusion et devrait être corrigé.</summary>
    NeedsFix
}

/// <summary>Bilan composite de préparation de l'encodeur de diffusion.</summary>
public sealed record StreamEncoderReadinessAssessment(
    StreamEncoderReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les trois conseils d'ENCODEUR DE DIFFUSION déjà produits — contrôle du débit
/// (<see cref="StreamRateControlAdvisor"/>), préréglage de vitesse (<see cref="EncoderPresetAdvisor"/>) et
/// images B (<see cref="BFramesAdvisor"/>) — en UNE préparation lisible pour la page « Streaming » (spec fiche
/// 71/73 + règle de vérité fiche 00), à l'image de <see cref="AudioReadinessReport"/>.
///
/// <para>Règle d'ordre honnête, du plus pénalisant au plus léger :
/// <list type="number">
/// <item>Contrôle du débit à corriger (ex. non-CBR en direct) → « à corriger » EN PREMIER (pics de débit =
/// mise en mémoire tampon et images perdues côté spectateurs).</item>
/// <item>Préréglage logiciel trop lourd pour le CPU → « à corriger » (le jeu est affamé, images encodées
/// abandonnées).</item>
/// <item>Préréglage matériel sous-exploité → « utilisable » (qualité laissée de côté, sans danger).</item>
/// <item>Trop d'images B en direct → « utilisable » (latence, gain marginal).</item>
/// <item>Sinon « prêt » (étape = conseil de préréglage, informatif).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> l'étape mise en avant REPREND mot pour mot le conseil dominant déjà
/// vérifié (aucune promesse de FPS n'y est introduite) ; le résumé n'énumère que des verdicts et rappelle
/// l'ordre. Aucun de ces réglages n'agit sur la cadence du jeu. L'application ne modifie rien. Ce rapport n'est
/// pas un conseiller (donc hors garde-fou de catalogue), mais il porte son propre test anti-promesse de FPS.</para>
/// </summary>
public static class StreamEncoderReadinessReport
{
    public static StreamEncoderReadinessAssessment Evaluate(
        StreamRateControlAdvice rateControl, EncoderPresetAdvice encoderPreset, BFramesAdvice bFrames)
    {
        ArgumentNullException.ThrowIfNull(rateControl);
        ArgumentNullException.ThrowIfNull(encoderPreset);
        ArgumentNullException.ThrowIfNull(bFrames);

        bool presetTooHeavy = encoderPreset.Verdict == EncoderPresetVerdict.SoftwareTooHeavyReduce;
        bool needsFix = rateControl.ChangeSuggested || presetTooHeavy;
        bool usable = !needsFix && (encoderPreset.ChangeSuggested || bFrames.ChangeSuggested);

        string primaryStep;
        if (rateControl.ChangeSuggested)
            primaryStep = rateControl.Advice;
        else if (presetTooHeavy)
            primaryStep = encoderPreset.Advice;
        else if (encoderPreset.ChangeSuggested)
            primaryStep = encoderPreset.Advice;
        else if (bFrames.ChangeSuggested)
            primaryStep = bFrames.Advice;
        else
            primaryStep = encoderPreset.Advice; // tout est sain : conseil de préréglage comme ancre informative

        var readiness = needsFix
            ? StreamEncoderReadiness.NeedsFix
            : usable ? StreamEncoderReadiness.Usable : StreamEncoderReadiness.Ready;

        return new StreamEncoderReadinessAssessment(readiness, primaryStep,
            BuildSummary(rateControl, encoderPreset, bFrames, readiness));
    }

    private static string BuildSummary(
        StreamRateControlAdvice rateControl, EncoderPresetAdvice encoderPreset, BFramesAdvice bFrames,
        StreamEncoderReadiness readiness)
    {
        string rateLabel = rateControl.Verdict switch
        {
            StreamRateControlVerdict.CbrCorrectForLive => "CBR en direct (correct)",
            StreamRateControlVerdict.NonCbrOnLiveSwitchToCbr => "non-CBR en direct (basculer en CBR)",
            StreamRateControlVerdict.VariableGoodForRecording => "VBR/CQP en enregistrement (bon)",
            StreamRateControlVerdict.CbrOnRecordingOptional => "CBR en enregistrement (optionnel)",
            StreamRateControlVerdict.Unknown => "inconnu",
            _ => rateControl.Verdict.ToString()
        };

        string presetLabel = encoderPreset.Verdict switch
        {
            EncoderPresetVerdict.HardwareRaisePresetQuality => "materiel rapide (monter en qualite)",
            EncoderPresetVerdict.HardwareQualityPresetGood => "materiel qualite (bon)",
            EncoderPresetVerdict.SoftwareFastSafeDefault => "logiciel rapide (sur)",
            EncoderPresetVerdict.SoftwareTooHeavyReduce => "logiciel trop lourd (alleger)",
            EncoderPresetVerdict.SoftwareFastCanTryQuality => "logiciel rapide (peut viser plus lent)",
            EncoderPresetVerdict.SoftwareBalancedReasonable => "logiciel equilibre (raisonnable)",
            EncoderPresetVerdict.SoftwareSlowOkWatchSpikes => "logiciel lent (surveiller les pics)",
            _ => encoderPreset.Verdict.ToString()
        };

        string bLabel = bFrames.Verdict switch
        {
            BFramesVerdict.ZeroLowLatencyOkConsiderTwo => "0 (latence basse)",
            BFramesVerdict.ModerateGoodBalance => "1 a 4 (compromis)",
            BFramesVerdict.HighForLiveReduce => "eleve en direct (reduire)",
            BFramesVerdict.HighForRecordingAcceptable => "eleve en enregistrement (ok)",
            BFramesVerdict.Unknown => "inconnu",
            _ => bFrames.Verdict.ToString()
        };

        string overall = readiness switch
        {
            StreamEncoderReadiness.NeedsFix => "a corriger",
            StreamEncoderReadiness.Usable => "utilisable",
            _ => "pret"
        };

        return $"Debit : {rateLabel} \u00b7 Prereglage : {presetLabel} \u00b7 Images B : {bLabel} \u2192 " +
               $"{overall}. Ordre : debit d'abord (impact spectateurs), puis prereglage (charge CPU), puis " +
               "images B (latence). Aucun de ces reglages n'agit sur la cadence du jeu.";
    }
}
