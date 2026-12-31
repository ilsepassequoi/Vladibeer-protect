namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'exclusion d'un dossier de jeu du scan antivirus en temps réel.</summary>
public enum AntivirusExclusionVerdict
{
    /// <summary>Aucun antivirus temps réel actif : rien à exclure.</summary>
    NoRealTimeAvNothingToDo,
    /// <summary>Dossier déjà exclu : vérifier qu'il s'agit d'une bibliothèque de confiance.</summary>
    AlreadyExcludedReview,
    /// <summary>Non exclu + saccades de chargement : exclusion ciblée à envisager.</summary>
    NotExcludedStutterConsider,
    /// <summary>Non exclu sans symptôme : optionnel, le défaut (scan actif) est plus sûr.</summary>
    NotExcludedNoSymptomOptional
}

/// <summary>Bilan d'exclusion antivirus + conseil guidé.</summary>
public sealed record AntivirusExclusionAdvice(
    AntivirusExclusionVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur l'EXCLUSION du dossier d'un jeu du scan ANTIVIRUS EN TEMPS
/// RÉEL, d'après la présence d'un antivirus temps réel actif, l'état d'exclusion du dossier et un éventuel
/// symptôme de saccades au chargement (spec fiche 38 — tâches de fond / fiche 102 — sécurité + règle de vérité
/// fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le scan en temps réel inspecte des fichiers que le jeu lit pendant les chargements / la compilation de
/// shaders, ce qui ajoute des entrées-sorties disque et parfois des saccades au chargement.</item>
/// <item>Exclure le dossier d'un jeu peut réduire ces saccades de chargement — ce n'est PAS un levier de
/// cadence : la fréquence d'images d'une scène stable n'en dépend pas.</item>
/// <item><b>Compromis de sécurité (essentiel) :</b> un dossier exclu n'est plus analysé en temps réel.
/// N'excluez QUE des dossiers de JEUX DE CONFIANCE issus d'une source légitime (Steam, Epic…), JAMAIS un dossier
/// de téléchargements ou temporaire, et ne désactivez JAMAIS l'antivirus entièrement.</item>
/// <item>Gardez l'exclusion CIBLÉE sur le dossier de la bibliothèque du jeu, pas le disque entier.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le sujet est les temps de chargement et les
/// entrées-sorties de fond, pas la cadence. On n'exclut pas « pour gagner des images » : le changement n'est
/// suggéré qu'en réaction à des saccades de chargement, et toujours avec le compromis de sécurité rappelé.
/// Réglage guidé (Sécurité Windows → Exclusions, ou l'antivirus installé) ; l'application ne modifie rien.</para>
/// </summary>
public static class AntivirusExclusionAdvisor
{
    private const string SecurityNote =
        " Compromis de sécurité : n'excluez qu'un dossier de jeu de confiance (source légitime), gardez-le ciblé, " +
        "et ne désactivez jamais l'antivirus.";

    private const string Guidance =
        " Réglage guidé (Sécurité Windows → Exclusions, ou l'antivirus installé), réversible ; l'application ne " +
        "modifie rien. Le sujet est les temps de chargement et les entrées-sorties de fond, pas la cadence : " +
        "aucune promesse de FPS.";

    public static AntivirusExclusionAdvice Advise(
        bool realTimeAvActive, bool gameFolderExcluded, bool loadStutterObserved)
    {
        if (!realTimeAvActive)
        {
            return new AntivirusExclusionAdvice(AntivirusExclusionVerdict.NoRealTimeAvNothingToDo, false,
                "Aucun antivirus en temps réel actif n'est détecté : il n'y a pas d'exclusion à ajouter. Ne " +
                "désactivez pas une protection « pour la performance »." + Guidance);
        }

        if (gameFolderExcluded)
        {
            return new AntivirusExclusionAdvice(AntivirusExclusionVerdict.AlreadyExcludedReview, false,
                "Le dossier du jeu est déjà exclu du scan en temps réel : c'est acceptable À CONDITION qu'il " +
                "s'agisse d'une bibliothèque de jeux de confiance (vérifiez-le). Rien à ajouter, et n'élargissez " +
                "pas l'exclusion au-delà du nécessaire." + SecurityNote + Guidance);
        }

        if (loadStutterObserved)
        {
            return new AntivirusExclusionAdvice(AntivirusExclusionVerdict.NotExcludedStutterConsider, true,
                "Antivirus en temps réel actif et saccades au chargement observées : envisagez d'exclure le " +
                "dossier de la bibliothèque de CE jeu pour réduire les entrées-sorties dues au scan pendant les " +
                "chargements." + SecurityNote + Guidance);
        }

        return new AntivirusExclusionAdvice(AntivirusExclusionVerdict.NotExcludedNoSymptomOptional, false,
            "Antivirus en temps réel actif mais aucune saccade de chargement signalée : une exclusion est " +
            "optionnelle, et le défaut (scan actif) est plus sûr. N'excluez pas « pour gagner des images » — cela " +
            "n'augmente pas la cadence et réduit la protection." + Guidance);
    }
}
