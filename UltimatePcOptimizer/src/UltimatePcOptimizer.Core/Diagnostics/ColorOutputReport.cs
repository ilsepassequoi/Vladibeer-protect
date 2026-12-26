namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État global de la sortie couleur (plage, chroma, profondeur).</summary>
public enum ColorOutputReadiness
{
    /// <summary>Sortie couleur correcte : rien à corriger.</summary>
    Correct,
    /// <summary>Au moins un réglage couleur gagnerait à être corrigé.</summary>
    ActionWouldImprove
}

/// <summary>Bilan composite de la sortie couleur.</summary>
public sealed record ColorOutputAssessment(
    ColorOutputReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les trois conseils de SORTIE COULEUR déjà produits — plage de couleurs
/// (<see cref="ColorRangeAdvisor"/>), sous-échantillonnage chroma (<see cref="ChromaSubsamplingAdvisor"/>) et
/// profondeur de couleur (<see cref="ColorBitDepthAdvisor"/>) — en UN état lisible pour la page « Sortie
/// couleur » (spec fiche 23 + règle de vérité fiche 00).
///
/// <para>Angle DISTINCT de <see cref="DisplaySetupReadinessReport"/>, qui compose la plage et la FAISABILITÉ du
/// mode (bande passante du lien) : ici on regarde uniquement la FIDÉLITÉ de la couleur affichée.</para>
///
/// <para>Règle d'ordre honnête pour l'étape mise en avant, du plus visible au plus subtil :
/// <list type="number">
/// <item>Plage de couleurs à corriger → EN PREMIER (une plage limitée sur écran PC délave tout, défaut binaire
/// et très visible).</item>
/// <item>Sinon sous-échantillonnage chroma réduit → ENSUITE (flou de couleur sur le texte fin).</item>
/// <item>Sinon profondeur de couleur à relever → EN DERNIER (banding dans les dégradés, le plus subtil).</item>
/// <item>Sinon rien à corriger (étape = message de plage, informatif).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> l'étape mise en avant REPREND mot pour mot le conseil dominant déjà
/// vérifié (aucune promesse de FPS n'y est introduite) ; le résumé n'énumère que des verdicts et rappelle
/// l'ordre. Aucun de ces réglages n'agit sur la cadence. L'application ne modifie rien. Ce rapport n'est pas un
/// conseiller (donc hors garde-fou de catalogue), mais il porte son propre test anti-promesse de FPS.</para>
/// </summary>
public static class ColorOutputReport
{
    public static ColorOutputAssessment Evaluate(
        ColorRangeAdvice colorRange, ChromaSubsamplingAdvice chromaSubsampling, ColorBitDepthAdvice bitDepth)
    {
        ArgumentNullException.ThrowIfNull(colorRange);
        ArgumentNullException.ThrowIfNull(chromaSubsampling);
        ArgumentNullException.ThrowIfNull(bitDepth);

        bool anyAction =
            colorRange.ChangeSuggested || chromaSubsampling.ChangeSuggested || bitDepth.ChangeSuggested;

        string primaryStep;
        if (colorRange.ChangeSuggested)
            primaryStep = colorRange.Advice;
        else if (chromaSubsampling.ChangeSuggested)
            primaryStep = chromaSubsampling.Advice;
        else if (bitDepth.ChangeSuggested)
            primaryStep = bitDepth.Advice;
        else
            primaryStep = colorRange.Advice; // tout est correct : message de plage comme ancre informative

        var readiness = anyAction ? ColorOutputReadiness.ActionWouldImprove : ColorOutputReadiness.Correct;

        return new ColorOutputAssessment(readiness, primaryStep,
            BuildSummary(colorRange, chromaSubsampling, bitDepth, readiness));
    }

    private static string BuildSummary(
        ColorRangeAdvice colorRange, ChromaSubsamplingAdvice chromaSubsampling, ColorBitDepthAdvice bitDepth,
        ColorOutputReadiness readiness)
    {
        string rangeLabel = colorRange.Verdict switch
        {
            ColorRangeVerdict.FullCorrect => "complète (correcte)",
            ColorRangeVerdict.LimitedOnMonitor => "limitée sur écran PC (à corriger)",
            ColorRangeVerdict.LimitedOnTelevision => "limitée sur TV (à vérifier)",
            _ => colorRange.Verdict.ToString()
        };

        string chromaLabel = chromaSubsampling.Verdict switch
        {
            ChromaSubsamplingVerdict.FullChromaCrisp => "4:4:4 (net)",
            ChromaSubsamplingVerdict.ReducedChromaSlightBlur => "4:2:2 (léger flou)",
            ChromaSubsamplingVerdict.HeavilyReducedChromaBlur => "4:2:0 (flou)",
            _ => chromaSubsampling.Verdict.ToString()
        };

        string depthLabel = bitDepth.Verdict switch
        {
            ColorBitDepthVerdict.EightBitFineForSdr => "8 bits (suffit en SDR)",
            ColorBitDepthVerdict.EightBitHdrConsiderTen => "8 bits (envisager 10 en HDR)",
            ColorBitDepthVerdict.TenBitOptionalForSdr => "10 bits (optionnel en SDR)",
            ColorBitDepthVerdict.TenBitGoodForHdr => "10 bits (bon en HDR)",
            ColorBitDepthVerdict.Unknown => "inconnue",
            _ => bitDepth.Verdict.ToString()
        };

        string overall = readiness == ColorOutputReadiness.ActionWouldImprove
            ? "un reglage couleur gagnerait a etre corrige"
            : "sortie couleur correcte";

        return $"Plage : {rangeLabel} \u00b7 Chroma : {chromaLabel} \u00b7 Profondeur : {depthLabel} \u2192 " +
               $"{overall}. Ordre : plage d'abord (plus visible), puis chroma, puis profondeur (banding, le " +
               "plus subtil). Aucun de ces reglages n'agit sur la cadence.";
    }
}
