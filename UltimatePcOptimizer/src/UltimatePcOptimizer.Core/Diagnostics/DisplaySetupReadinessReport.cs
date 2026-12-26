namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict de préparation de la CONFIGURATION d'affichage (réglages/câble, pas le matériel).</summary>
public enum DisplaySetupReadiness
{
    /// <summary>Prête : sortie couleur correcte et lien qui porte le mode avec marge.</summary>
    Ready,
    /// <summary>Utilisable : seulement un lien d'affichage à la limite à surveiller.</summary>
    Usable,
    /// <summary>À corriger : un réglage ou un câble empêche une sortie correcte.</summary>
    NeedsFix
}

/// <summary>Synthèse de préparation de la configuration d'affichage + l'action la plus utile.</summary>
public sealed record DisplaySetupReadinessResult(
    DisplaySetupReadiness Readiness,
    ColorRangeVerdict ColorRangeVerdict,
    DisplayLinkVerdict LinkVerdict,
    string PrimaryStep,
    string Summary);

/// <summary>
/// Compose PUREMENT deux bilans d'affichage CORRIGEABLES par l'utilisateur — la plage de couleurs de sortie
/// (<see cref="ColorRangeAdvisor"/>) et la bande passante du lien d'affichage
/// (<see cref="DisplayLinkBandwidthAdvisor"/>) — en UNE préparation de configuration et UNE étape
/// prioritaire, à l'image de <see cref="NetworkReadinessReport"/>. Ces deux points sont des problèmes de
/// RÉGLAGE ou de CÂBLE que l'on peut corriger ; ils répondent à « ma sortie d'affichage est-elle bien
/// configurée ? ».
///
/// <para>La fréquence maximale de la dalle (<c>RefreshRateAdvisor</c>) est VOLONTAIREMENT exclue : c'est une
/// caractéristique MATÉRIELLE, pas un défaut de configuration qu'un réglage corrigerait — l'inclure dans une
/// « préparation de configuration » serait malhonnête.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> le rapport ne recalcule rien (il reçoit les deux bilans déjà
/// produits) ; la préparation suit le point le PLUS pénalisant (une plage limitée sur écran PC, ou un lien
/// insuffisant, suffit à faire basculer « à corriger ») ; l'étape prioritaire REPREND mot pour mot le
/// conseil du sous-axe dominant (le lien insuffisant d'abord — il plafonne carrément le mode —, puis la
/// couleur) ; un sous-axe « inconnu » (plage ou lien illisible) ne pénalise PAS la préparation ; tout est
/// cadré en justesse d'image et en capacité du lien, jamais en FPS ; rien n'est appliqué.</para>
/// </summary>
public static class DisplaySetupReadinessReport
{
    public static DisplaySetupReadinessResult Evaluate(ColorRangeAdvice colorRange, DisplayLinkAssessment link)
    {
        ArgumentNullException.ThrowIfNull(colorRange);
        ArgumentNullException.ThrowIfNull(link);

        int colorRank = colorRange.Verdict == ColorRangeVerdict.LimitedOnMonitor ? 2 : 0;
        int linkRank = link.Verdict switch
        {
            DisplayLinkVerdict.Insufficient => 2,
            DisplayLinkVerdict.Marginal => 1,
            _ => 0 // Sufficient, Unknown
        };

        int worst = Math.Max(colorRank, linkRank);
        var readiness = worst switch
        {
            0 => DisplaySetupReadiness.Ready,
            1 => DisplaySetupReadiness.Usable,
            _ => DisplaySetupReadiness.NeedsFix
        };

        string step;
        if (worst == 0)
            step = "Rien d'essentiel : la sortie couleur et le lien d'affichage portent correctement le mode. " +
                "Vérifiez surtout, dans les paramètres Windows, que l'écran tourne bien à sa fréquence maximale. " +
                "Aucune promesse de FPS.";
        else if (linkRank == 2)
            step = link.Advice; // le lien insuffisant plafonne le mode : à traiter en premier
        else if (colorRank == 2)
            step = colorRange.Advice;
        else
            step = link.Advice; // linkRank == 1 (à la limite)

        return new DisplaySetupReadinessResult(readiness, colorRange.Verdict, link.Verdict, step,
            BuildSummary(readiness, colorRange.Verdict, link.Verdict));
    }

    private static string BuildSummary(
        DisplaySetupReadiness readiness, ColorRangeVerdict colorRange, DisplayLinkVerdict link)
    {
        var verdict = readiness switch
        {
            DisplaySetupReadiness.Ready => "Configuration d'affichage prête",
            DisplaySetupReadiness.Usable => "Configuration d'affichage utilisable",
            _ => "Configuration d'affichage à corriger"
        };
        return $"{verdict} : plage de couleurs {colorRange}, lien d'affichage {link}. Le verdict suit le point " +
            "le plus pénalisant (la fréquence maximale de la dalle, matérielle, est traitée à part). Aucune " +
            "promesse de FPS : on parle de justesse d'image et de capacité du lien.";
    }
}
