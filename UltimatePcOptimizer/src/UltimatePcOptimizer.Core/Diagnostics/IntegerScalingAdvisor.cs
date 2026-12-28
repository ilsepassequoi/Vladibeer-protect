namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la mise à l'échelle entière (integer scaling) du GPU.</summary>
public enum IntegerScalingVerdict
{
    /// <summary>Résolution native : la mise à l'échelle entière ne s'applique pas.</summary>
    NativeNotApplicable,
    /// <summary>Sous la native mais ratio non entier : ne peut pas s'appliquer proprement.</summary>
    BelowNativeNonIntegerCantApply,
    /// <summary>Sous la native, ratio entier, désactivée : l'activer pour une image nette.</summary>
    EnableForCrispImage,
    /// <summary>Sous la native, ratio entier, activée : bon réglage, image nette.</summary>
    EnabledFine
}

/// <summary>Bilan de la mise à l'échelle entière + conseil guidé.</summary>
public sealed record IntegerScalingAdvice(
    IntegerScalingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la MISE À L'ÉCHELLE ENTIÈRE (integer scaling — fonctionnalité GPU au plus proche
/// voisin), qui affiche une résolution NON native en multipliant chaque pixel source par un nombre ENTIER
/// (p. ex. 1080p en 4× sur une dalle 4K), d'après le fait de tourner sous la native, que la résolution soit un
/// diviseur entier de la native, et que la mise à l'échelle entière soit activée (spec fiche 23 — affichage +
/// règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>La mise à l'échelle entière donne une image NETTE (pixels nets, sans flou) pour une résolution
/// inférieure — idéale pour les jeux pixel-art/rétro et pour tourner exactement à la moitié de la native
/// (1080p sur 4K) sans le flou de l'interpolation bilinéaire.</item>
/// <item>Elle ne s'applique proprement que si la résolution source est un DIVISEUR ENTIER de la native dans
/// chaque axe ; sinon elle ne peut pas s'appliquer ou laisse des bandes.</item>
/// <item>C'est une fonction de CLARTÉ/préférence : elle N'AJOUTE PAS de performance. Le gain d'images vient de
/// la résolution plus basse, PAS de la mise à l'échelle entière — celle-ci change seulement l'ASPECT de
/// l'agrandissement (net au lieu de flou).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. Guidée et réversible (pilote GPU + mise à
/// l'échelle côté GPU) ; l'application ne modifie rien. Distincte de <see cref="UpscalingAdvisor"/>
/// (reconstruction DLSS/FSR, pour la performance), <see cref="DownsamplingAdvisor"/> (rendu AU-DESSUS de la
/// native) et <see cref="DisplayScalingModeAdvisor"/> (rapport d'image / étirement).</para>
/// </summary>
public static class IntegerScalingAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (pilote GPU + mise à l'échelle côté GPU) ; l'application ne modifie rien. " +
        "Le gain d'images vient de la résolution plus basse, pas de la mise à l'échelle entière : aucune " +
        "promesse de FPS.";

    public static IntegerScalingAdvice Advise(
        bool runningBelowNativeResolution, bool resolutionIsIntegerDivisor, bool integerScalingEnabled)
    {
        if (!runningBelowNativeResolution)
        {
            return new IntegerScalingAdvice(IntegerScalingVerdict.NativeNotApplicable, false,
                "Résolution native : la mise à l'échelle entière ne s'applique pas (il n'y a rien à agrandir). " +
                "Elle n'a d'intérêt que lorsqu'on tourne volontairement sous la résolution native." + Guidance);
        }

        if (!resolutionIsIntegerDivisor)
        {
            return new IntegerScalingAdvice(IntegerScalingVerdict.BelowNativeNonIntegerCantApply, false,
                "Sous la résolution native, mais la résolution choisie n'est pas un diviseur ENTIER de la " +
                "native : la mise à l'échelle entière ne peut pas s'appliquer proprement. Pour une image nette, " +
                "choisissez une résolution qui divise exactement la native (p. ex. la moitié) ; sinon l'image " +
                "restera floue (interpolation)." + Guidance);
        }

        if (!integerScalingEnabled)
        {
            return new IntegerScalingAdvice(IntegerScalingVerdict.EnableForCrispImage, true,
                "Sous la native à une résolution qui divise exactement la native, mais mise à l'échelle entière " +
                "désactivée : l'activer rend l'image NETTE au lieu de floue pour cette résolution. Cela ne " +
                "change pas le nombre d'images (il vient de la résolution plus basse), seulement la netteté." +
                Guidance);
        }

        return new IntegerScalingAdvice(IntegerScalingVerdict.EnabledFine, false,
            "Sous la native à un diviseur entier avec mise à l'échelle entière activée : bon réglage, l'image " +
            "est nette. Gardez en tête que les images viennent de la résolution plus basse, pas de la mise à " +
            "l'échelle entière." + Guidance);
    }
}
