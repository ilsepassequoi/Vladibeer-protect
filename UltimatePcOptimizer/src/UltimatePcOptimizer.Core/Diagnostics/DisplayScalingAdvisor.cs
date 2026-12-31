namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la mise à l'échelle du bureau Windows (DPI).</summary>
public enum DisplayScalingVerdict
{
    /// <summary>Pourcentage non lu / invalide.</summary>
    Unknown,
    /// <summary>100 % : 1:1, neutre.</summary>
    AtHundredNeutral,
    /// <summary>Au-dessus de 100 % : confort de lecture, sans effet sur les FPS en jeu.</summary>
    AboveHundredReadabilityNoFpsImpact,
    /// <summary>Sous 100 % : préférence inhabituelle, sans effet sur les FPS en jeu.</summary>
    BelowHundredUnusualPreference
}

/// <summary>Bilan de la mise à l'échelle du bureau + conseil guidé.</summary>
public sealed record DisplayScalingAdvice(
    DisplayScalingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, en anti-placebo, sur la MISE À L'ÉCHELLE du BUREAU Windows (le réglage « Échelle » :
/// 100 % / 125 % / 150 %...), d'après le pourcentage courant (spec fiche 23 — affichage + règle de vérité
/// fiche 00). Ce réglage change la TAILLE de l'interface et du texte du bureau, PAS le rendu en jeu : un jeu
/// rend à la résolution qu'il a choisie, quelle que soit l'échelle du bureau.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Mythe visé : « mettre l'échelle à 100 % pour gagner des images ». C'est faux : l'échelle du bureau
/// n'a aucun effet sur la cadence en jeu.</item>
/// <item>C'est une PRÉFÉRENCE de lisibilité : choisissez ce qui est confortable, le jeu n'en est pas affecté.</item>
/// <item>Si UN jeu précis apparaît flou ou à la mauvaise taille, le levier est la « substitution de mise à
/// l'échelle à DPI élevé » PAR APPLICATION (onglet Compatibilité), pas l'échelle globale du bureau.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est la lisibilité du bureau, pas la
/// cadence. Aucun changement n'est suggéré « pour la performance » — ce conseiller ne fait que lever le mythe.
/// Distinct de <see cref="ResolutionScalingAdvisor"/> (résolution de RENDU en jeu) et de
/// <see cref="UpscalingAdvisor"/> (reconstruction DLSS/FSR/XeSS). Réglage guidé (Paramètres &gt; Affichage &gt;
/// Échelle) ; l'application ne modifie rien.</para>
/// </summary>
public static class DisplayScalingAdvisor
{
    private const string Guidance =
        " Réglage guidé (Paramètres > Affichage > Échelle), réversible ; l'application ne modifie rien. Le " +
        "sujet est la lisibilité du bureau, pas la cadence : aucune promesse de FPS.";

    private const string PerAppNote =
        " Si un jeu précis est flou ou à la mauvaise taille, le levier est la substitution de mise à l'échelle " +
        "à DPI élevé PAR APPLICATION (onglet Compatibilité), pas l'échelle globale.";

    public static DisplayScalingAdvice Advise(int scalePercent)
    {
        if (scalePercent <= 0)
        {
            return new DisplayScalingAdvice(DisplayScalingVerdict.Unknown, false,
                "Pourcentage de mise à l'échelle inconnu : impossible de conseiller sans la valeur." + Guidance);
        }

        if (scalePercent == 100)
        {
            return new DisplayScalingAdvice(DisplayScalingVerdict.AtHundredNeutral, false,
                "Mise à l'échelle du bureau à 100 % (1:1) : état neutre. À savoir — ce réglage ne change que la " +
                "taille de l'interface du bureau, pas la cadence en jeu ; ce n'est pas un levier de performance." +
                PerAppNote + Guidance);
        }

        if (scalePercent > 100)
        {
            return new DisplayScalingAdvice(DisplayScalingVerdict.AboveHundredReadabilityNoFpsImpact, false,
                "Mise à l'échelle du bureau au-dessus de 100 % : c'est un confort de lisibilité et cela n'a " +
                "AUCUN effet sur les images en jeu (le jeu rend à sa propre résolution). Ne la baissez pas en " +
                "espérant plus de performance : c'est un placebo. Gardez ce qui est confortable." + PerAppNote +
                Guidance);
        }

        return new DisplayScalingAdvice(DisplayScalingVerdict.BelowHundredUnusualPreference, false,
            "Mise à l'échelle du bureau sous 100 % : réglage inhabituel (interface très petite). C'est une " +
            "préférence, sans effet sur la cadence en jeu dans un sens ou l'autre." + PerAppNote + Guidance);
    }
}
