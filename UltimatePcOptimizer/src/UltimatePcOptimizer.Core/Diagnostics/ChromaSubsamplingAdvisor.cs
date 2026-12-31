namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Format d'échantillonnage de la chrominance transmis à l'écran.</summary>
public enum ChromaFormat
{
    /// <summary>RVB / YCbCr 4:4:4 : chrominance pleine.</summary>
    Full444,
    /// <summary>YCbCr 4:2:2 : chrominance réduite horizontalement.</summary>
    Reduced422,
    /// <summary>YCbCr 4:2:0 : chrominance fortement réduite.</summary>
    Reduced420
}

/// <summary>Verdict sur le sous-échantillonnage de la chrominance.</summary>
public enum ChromaSubsamplingVerdict
{
    /// <summary>4:4:4 : texte et couleurs nets, idéal.</summary>
    FullChromaCrisp,
    /// <summary>4:2:2 : léger flou de couleur sur le texte fin.</summary>
    ReducedChromaSlightBlur,
    /// <summary>4:2:0 : flou de couleur net sur le texte.</summary>
    HeavilyReducedChromaBlur
}

/// <summary>Bilan du sous-échantillonnage chroma + conseil guidé.</summary>
public sealed record ChromaSubsamplingAdvice(
    ChromaSubsamplingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le SOUS-ÉCHANTILLONNAGE de la CHROMINANCE (4:4:4 pleine &gt; 4:2:2 &gt; 4:2:0), le
/// format de couleur que la carte graphique envoie à l'écran (spec fiche 23 — affichage + règle de vérité
/// fiche 00). C'est la CONSÉQUENCE sur la NETTETÉ du texte et des couleurs qu'un lien d'affichage saturé peut
/// imposer — un angle que <see cref="DisplayLinkBandwidthAdvisor"/> IGNORE volontairement (il ne regarde que la
/// faisabilité du mode, pas le format chroma retenu). Distinct aussi de <see cref="ColorRangeAdvisor"/> (plage
/// pleine vs limitée).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le 4:4:4 (pleine chrominance) donne un texte et des couleurs nets : c'est l'idéal sur le bureau.</item>
/// <item>Le 4:2:2 réduit la résolution de couleur horizontale → léger flou visible sur le texte fin coloré
/// (rouge sur noir notamment).</item>
/// <item>Le 4:2:0 réduit fortement la couleur → texte nettement flou / franges colorées ; acceptable pour une
/// vidéo plein écran, pas pour le bureau et le texte.</item>
/// <item>Revenir au 4:4:4 peut demander de baisser la fréquence, d'abaisser la profondeur de couleur, ou un
/// meilleur câble / port (le lien doit avoir la bande passante) — c'est un arbitrage avec la bande passante,
/// pas un gain de performance.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la fidélité couleur / netteté du
/// texte, pas la cadence. Le changement n'est suggéré que si la chrominance est réduite (4:2:2 ou 4:2:0).
/// Réglage guidé (panneau du pilote GPU, parfois l'OSD de l'écran) ; l'application ne modifie rien et
/// l'opération est réversible.</para>
/// </summary>
public static class ChromaSubsamplingAdvisor
{
    private const string Guidance =
        " Réglage guidé (panneau du pilote GPU, parfois l'OSD de l'écran), réversible ; l'application ne " +
        "modifie rien. Le sujet est la fidélité couleur et la netteté du texte, pas la cadence : aucune " +
        "promesse de FPS.";

    private const string PathTo444 =
        " Pour revenir au 4:4:4, il faut que le lien ait la bande passante : au besoin baissez la fréquence " +
        "ou la profondeur de couleur, ou utilisez un meilleur câble / port (c'est un arbitrage avec la bande " +
        "passante, pas une perte de performance).";

    public static ChromaSubsamplingAdvice Advise(ChromaFormat format)
    {
        switch (format)
        {
            case ChromaFormat.Full444:
                return new ChromaSubsamplingAdvice(ChromaSubsamplingVerdict.FullChromaCrisp, false,
                    "Chrominance pleine (4:4:4) : texte et couleurs nets, c'est l'idéal pour le bureau et le " +
                    "jeu. Rien a changer." + Guidance);

            case ChromaFormat.Reduced422:
                return new ChromaSubsamplingAdvice(ChromaSubsamplingVerdict.ReducedChromaSlightBlur, true,
                    "Chrominance réduite (4:2:2) : la résolution de couleur horizontale est divisée, d'où un " +
                    "léger flou sur le texte fin coloré (rouge sur noir, par exemple). Si possible, repassez en " +
                    "4:4:4 pour un texte net." + PathTo444 + Guidance);

            default: // Reduced420
                return new ChromaSubsamplingAdvice(ChromaSubsamplingVerdict.HeavilyReducedChromaBlur, true,
                    "Chrominance fortement réduite (4:2:0) : la couleur est très dégradée, d'où un texte " +
                    "nettement flou et des franges colorées. C'est acceptable pour une vidéo plein écran mais " +
                    "pas pour le bureau et le texte : repassez en 4:4:4." + PathTo444 + Guidance);
        }
    }
}
