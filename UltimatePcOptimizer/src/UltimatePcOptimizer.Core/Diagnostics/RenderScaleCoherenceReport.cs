namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État global de cohérence de l'échelle de rendu (reconstruction vs suréchantillonnage).</summary>
public enum RenderScaleReadiness
{
    /// <summary>Choix d'échelle de rendu cohérents : rien à corriger.</summary>
    Coherent,
    /// <summary>Au moins un ajustement d'échelle de rendu gagnerait à être fait.</summary>
    ActionWouldImprove
}

/// <summary>Bilan composite de la cohérence d'échelle de rendu.</summary>
public sealed record RenderScaleCoherenceAssessment(
    RenderScaleReadiness Readiness,
    bool Contradiction,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les deux conseils d'ÉCHELLE DE RENDU déjà produits — reconstruction vers le
/// haut (<see cref="UpscalingAdvisor"/> : DLSS/FSR/XeSS, qui rend plus bas pour GAGNER de la performance) et
/// suréchantillonnage (<see cref="DownsamplingAdvisor"/> : DSR/DLDSR/VSR, qui rend plus haut et COÛTE de la
/// performance) — en UN état lisible (spec fiche 23/20 + règle de vérité fiche 00).
///
/// <para>Valeur ajoutée du rapport : repérer la combinaison CONTRADICTOIRE où les DEUX sont actifs en même
/// temps. Reconstruire l'image depuis une résolution interne plus BASSE (pour gagner des images) tout en la
/// rendant AU-DESSUS de la native puis en la réduisant (ce qui coûte des images) revient à se battre
/// soi-même : les deux leviers tirent en sens inverse. Même quand chacun est « acceptable » pris isolément,
/// leur cumul est à revoir.</para>
///
/// <para>Règle d'ordre honnête pour l'étape mise en avant :
/// <list type="number">
/// <item>Contradiction (les deux actifs) → EN PREMIER (défaut de cohérence, le plus utile à signaler).</item>
/// <item>Sinon le suréchantillonnage demande un changement → ENSUITE (il coûte des images).</item>
/// <item>Sinon la reconstruction demande un changement → ENSUITE.</item>
/// <item>Sinon rien à corriger (étape = message de reconstruction, informatif).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> hors cas de contradiction, l'étape mise en avant REPREND mot pour mot le
/// conseil dominant déjà vérifié (aucune promesse de FPS n'y est introduite) ; la note de contradiction est
/// propre au rapport et ne promet pas non plus de cadence. Le résumé n'énumère que des verdicts. L'application
/// ne modifie rien. Ce rapport n'est pas un conseiller (donc hors garde-fou de catalogue), mais il porte son
/// propre test anti-promesse de FPS.</para>
/// </summary>
public static class RenderScaleCoherenceReport
{
    private const string ContradictionStep =
        "Reconstruction (DLSS/FSR/XeSS) ET suréchantillonnage (DSR/DLDSR/VSR) actifs en même temps : les deux " +
        "leviers tirent en sens inverse — l'un rend plus bas pour gagner des images, l'autre rend plus haut et " +
        "en coûte. Choisissez-en UN selon l'objectif (reconstruction si vous visez la performance, " +
        "suréchantillonnage si vous visez la netteté avec de la marge GPU), pas les deux. Réglages guidés dans " +
        "le jeu et le pilote ; l'application ne modifie rien.";

    public static RenderScaleCoherenceAssessment Evaluate(UpscalingAdvice upscaling, DownsamplingAdvice downsampling)
    {
        ArgumentNullException.ThrowIfNull(upscaling);
        ArgumentNullException.ThrowIfNull(downsampling);

        bool upscalingEnabled = upscaling.Verdict
            is UpscalingVerdict.EnabledQualityGoodChoice
            or UpscalingVerdict.EnabledAggressiveModeTradeoff;

        bool downsamplingEnabled = downsampling.Verdict
            is DownsamplingVerdict.OnCompetitiveReconsider
            or DownsamplingVerdict.OnWithHeadroomReasonable
            or DownsamplingVerdict.OnNoHeadroomCosting;

        bool contradiction = upscalingEnabled && downsamplingEnabled;
        bool anyAction = contradiction || downsampling.ChangeSuggested || upscaling.ChangeSuggested;

        string primaryStep;
        if (contradiction)
            primaryStep = ContradictionStep;
        else if (downsampling.ChangeSuggested)
            primaryStep = downsampling.Advice;
        else if (upscaling.ChangeSuggested)
            primaryStep = upscaling.Advice;
        else
            primaryStep = upscaling.Advice; // tout est cohérent : message de reconstruction comme ancre informative

        var readiness = anyAction ? RenderScaleReadiness.ActionWouldImprove : RenderScaleReadiness.Coherent;

        return new RenderScaleCoherenceAssessment(readiness, contradiction, primaryStep,
            BuildSummary(upscaling, downsampling, contradiction, readiness));
    }

    private static string BuildSummary(
        UpscalingAdvice upscaling, DownsamplingAdvice downsampling, bool contradiction, RenderScaleReadiness readiness)
    {
        string upscalingLabel = upscaling.Verdict switch
        {
            UpscalingVerdict.NotSupportedByGame => "non proposee",
            UpscalingVerdict.SupportedCpuBoundLimited => "possible mais goulot CPU",
            UpscalingVerdict.SupportedOffTryQuality => "desactivee (essayer Qualite)",
            UpscalingVerdict.EnabledQualityGoodChoice => "active (Qualite, bon equilibre)",
            UpscalingVerdict.EnabledAggressiveModeTradeoff => "active (mode agressif)",
            _ => upscaling.Verdict.ToString()
        };

        string downsamplingLabel = downsampling.Verdict switch
        {
            DownsamplingVerdict.OffCompetitiveCorrect => "desactive (correct en competition)",
            DownsamplingVerdict.OffHeadroomCouldImproveImage => "desactive (option d'image)",
            DownsamplingVerdict.OffNoHeadroomKeep => "desactive (garder)",
            DownsamplingVerdict.OnCompetitiveReconsider => "actif (a reconsiderer en competition)",
            DownsamplingVerdict.OnWithHeadroomReasonable => "actif (raisonnable avec marge)",
            DownsamplingVerdict.OnNoHeadroomCosting => "actif (coute des images)",
            _ => downsampling.Verdict.ToString()
        };

        string overall = contradiction
            ? "contradiction : choisir un seul levier"
            : readiness == RenderScaleReadiness.ActionWouldImprove
                ? "un ajustement d'echelle de rendu gagnerait a etre fait"
                : "echelle de rendu coherente";

        return $"Reconstruction : {upscalingLabel} \u00b7 Surechantillonnage : {downsamplingLabel} \u2192 " +
               $"{overall}. Les deux leviers agissent en sens inverse : reconstruction pour la performance, " +
               "surechantillonnage pour la nettete (et au prix de la performance).";
    }
}
