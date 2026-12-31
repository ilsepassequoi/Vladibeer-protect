namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la profondeur de couleur (bits par canal).</summary>
public enum ColorBitDepthVerdict
{
    /// <summary>Valeur inconnue / non lue.</summary>
    Unknown,
    /// <summary>8 bits en SDR : parfaitement suffisant.</summary>
    EightBitFineForSdr,
    /// <summary>8 bits avec HDR actif : envisager 10 bits.</summary>
    EightBitHdrConsiderTen,
    /// <summary>10 bits en SDR : correct, optionnel.</summary>
    TenBitOptionalForSdr,
    /// <summary>10 bits avec HDR actif : le bon choix.</summary>
    TenBitGoodForHdr
}

/// <summary>Bilan de la profondeur de couleur + conseil guidé.</summary>
public sealed record ColorBitDepthAdvice(
    ColorBitDepthVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la PROFONDEUR DE COULEUR (bits par canal : 8 bits vs 10 bits), d'après la valeur
/// courante et l'usage ou non du HDR (spec fiche 23 — affichage + règle de vérité fiche 00). La profondeur de
/// couleur agit sur la FINESSE DES DÉGRADÉS (le « banding », ces bandes visibles dans un ciel ou un fondu),
/// pas sur la cadence.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>En SDR, le 8 bits est parfaitement suffisant pour le jeu ; le 10 bits ne réduit qu'un éventuel banding
/// dans les dégradés lisses (bénéfice optionnel).</item>
/// <item>En HDR, le 10 bits est le bon choix : il réduit nettement le banding sur la plus grande plage de
/// luminosité du HDR.</item>
/// <item>Le 10 bits consomme plus de bande passante : au bord de la capacité d'un lien, le forcer peut faire
/// basculer l'écran en sous-échantillonnage chroma ou faire baisser la fréquence — voir
/// <see cref="ChromaSubsamplingAdvisor"/> et <see cref="DisplayLinkBandwidthAdvisor"/>. C'est un arbitrage,
/// pas un gain de performance.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la finesse des dégradés, pas la
/// cadence. Le changement n'est suggéré que pour passer en 10 bits quand le HDR est actif en 8 bits. Distinct
/// de <see cref="ChromaSubsamplingAdvisor"/> (résolution de la couleur) et de <see cref="ColorRangeAdvisor"/>
/// (plage pleine vs limitée). Réglage guidé (pilote GPU, parfois OSD) ; l'application ne modifie rien et
/// l'opération est réversible.</para>
/// </summary>
public static class ColorBitDepthAdvisor
{
    /// <summary>Seuil à partir duquel on considère la profondeur « 10 bits ou plus ».</summary>
    public const int TenBitThreshold = 10;

    private const string Guidance =
        " Réglage guidé (pilote GPU, parfois l'OSD de l'écran), réversible ; l'application ne modifie rien. Le " +
        "sujet est la finesse des dégradés, pas la cadence : aucune promesse de FPS.";

    private const string BandwidthNote =
        " Le 10 bits coûte plus de bande passante : s'il force un sous-échantillonnage chroma ou une baisse de " +
        "fréquence, c'est un arbitrage (voir le conseil chroma), pas un gain de performance.";

    public static ColorBitDepthAdvice Advise(int bitsPerChannel, bool hdrInUse)
    {
        if (bitsPerChannel <= 0)
        {
            return new ColorBitDepthAdvice(ColorBitDepthVerdict.Unknown, false,
                "Profondeur de couleur inconnue : impossible de conseiller sans la valeur en bits par canal." +
                Guidance);
        }

        if (bitsPerChannel >= TenBitThreshold)
        {
            if (hdrInUse)
            {
                return new ColorBitDepthAdvice(ColorBitDepthVerdict.TenBitGoodForHdr, false,
                    "10 bits (ou plus) avec HDR actif : c'est le bon choix, il réduit le banding sur la grande " +
                    "plage de luminosité du HDR. Rien a changer." + BandwidthNote + Guidance);
            }

            return new ColorBitDepthAdvice(ColorBitDepthVerdict.TenBitOptionalForSdr, false,
                "10 bits (ou plus) en SDR : correct, mais le bénéfice est optionnel (il ne réduit qu'un " +
                "éventuel banding dans les dégradés lisses). Si vous atteignez une limite de bande passante, " +
                "revenir en 8 bits est un repli raisonnable en SDR." + BandwidthNote + Guidance);
        }

        // 8 bits (ou moins)
        if (hdrInUse)
        {
            return new ColorBitDepthAdvice(ColorBitDepthVerdict.EightBitHdrConsiderTen, true,
                "8 bits avec HDR actif : pour un HDR propre, le 10 bits réduit nettement le banding. Envisagez " +
                "le 10 bits si le lien le permet." + BandwidthNote + Guidance);
        }

        return new ColorBitDepthAdvice(ColorBitDepthVerdict.EightBitFineForSdr, false,
            "8 bits en SDR : parfaitement suffisant pour le jeu. Ne passez au 10 bits que si vous voyez du " +
            "banding dans les dégradés lisses et que le lien a de la marge." + BandwidthNote + Guidance);
    }
}
