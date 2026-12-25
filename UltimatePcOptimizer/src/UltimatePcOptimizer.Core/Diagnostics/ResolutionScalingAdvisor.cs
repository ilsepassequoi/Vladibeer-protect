namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la résolution de rendu par rapport à la native (netteté vs cadence).</summary>
public enum ResolutionScalingVerdict
{
    /// <summary>Rendu à la résolution native : netteté maximale, aucune mise à l'échelle.</summary>
    NativeNoScaling,
    /// <summary>Sous la native avec un rapport ENTIER : activer l'échelle entière pour rester net.</summary>
    BelowNativeIntegerSharp,
    /// <summary>Sous la native avec un rapport NON entier : image interpolée/floue, à corriger.</summary>
    BelowNativeNonIntegerBlur
}

/// <summary>Bilan de la résolution de rendu + conseil guidé.</summary>
public sealed record ResolutionScalingAdvice(
    ResolutionScalingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la RÉSOLUTION DE RENDU par rapport à la résolution native de l'écran — jouer sous
/// la native pour gagner en cadence, et la façon dont l'image est remise à l'échelle (rapport entier vs non
/// entier) — d'après deux faits : rendu sous la native ou non, et rapport entier ou non (spec fiche 23/67 —
/// affichage + règle de vérité fiche 00).
///
/// <para>Position honnête — c'est un ARBITRAGE, pas un réglage « gratuit » :
/// <list type="bullet">
/// <item>Baisser la résolution augmente réellement la cadence quand le GPU est le goulot, MAIS au prix de la
/// netteté. On l'annonce comme un compromis, jamais comme un gain sans contrepartie, et sans chiffre d'images
/// par seconde promis.</item>
/// <item>Un rapport ENTIER (ex. 1080p sur une dalle 2160p, soit ×2 exact) permet une mise à l'échelle entière
/// qui garde des bords nets : bon compromis.</item>
/// <item>Un rapport NON entier interpole l'image et la rend floue : mieux vaut jouer à la native avec des
/// réglages graphiques plus bas, choisir une résolution à diviseur entier, ou utiliser l'échelle de rendu
/// INTÉGRÉE au jeu (souvent plus propre que la mise à l'échelle de l'écran).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS chiffrée ; la contrepartie de netteté est
/// toujours dite. Réglages guidés (résolution dans le jeu, échelle entière dans le panneau du pilote, échelle
/// de rendu intégrée) ; l'application ne change ni la résolution ni le pilote, elle oriente. Entrées
/// booléennes toujours valides.</para>
/// </summary>
public static class ResolutionScalingAdvisor
{
    private const string Guidance =
        " Réglages guidés (résolution dans le jeu, échelle entière dans le panneau du pilote GPU, échelle de " +
        "rendu intégrée au jeu) ; l'application ne modifie rien, elle oriente. Aucune promesse de FPS.";

    public static ResolutionScalingAdvice Advise(bool renderingBelowNative, bool integerScaleRatio)
    {
        if (!renderingBelowNative)
        {
            return new ResolutionScalingAdvice(ResolutionScalingVerdict.NativeNoScaling, false,
                "Vous jouez à la résolution native : netteté maximale, aucune mise à l'échelle. Baisser la " +
                "résolution augmenterait la cadence quand le GPU est le goulot, mais au prix de la netteté — " +
                "c'est un arbitrage, pas un réglage gratuit." + Guidance);
        }

        if (integerScaleRatio)
        {
            return new ResolutionScalingAdvice(ResolutionScalingVerdict.BelowNativeIntegerSharp, false,
                "Vous jouez sous la native avec un rapport ENTIER (ex. 1080p sur une dalle 2160p) : activez la " +
                "mise à l'échelle ENTIÈRE (panneau du pilote GPU) pour garder des bords nets. C'est un bon " +
                "compromis entre cadence et netteté." + Guidance);
        }

        return new ResolutionScalingAdvice(ResolutionScalingVerdict.BelowNativeNonIntegerBlur, true,
            "Vous jouez sous la native avec un rapport NON entier : l'image est interpolée et devient floue. " +
            "Préférez soit la native avec des réglages graphiques plus bas, soit une résolution à diviseur " +
            "entier (mise à l'échelle entière), soit l'échelle de rendu INTÉGRÉE au jeu, souvent plus propre " +
            "que la mise à l'échelle de l'écran." + Guidance);
    }
}
