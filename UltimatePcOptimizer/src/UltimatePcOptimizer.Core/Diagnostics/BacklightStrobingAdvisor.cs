using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Conseil sur la réduction de flou par strobe du rétroéclairage (ULMB / MBR / BFI).</summary>
public enum StrobingVerdict
{
    /// <summary>L'écran ne propose pas la fonction.</summary>
    NotSupported,
    /// <summary>À essayer en compétition (sans synchro adaptative), en connaissant les compromis.</summary>
    ConsiderForCompetitive,
    /// <summary>À laisser désactivé : incompatible avec la synchro adaptative utilisée.</summary>
    SkipConflictsWithVrr,
    /// <summary>Possible mais d'intérêt limité ici : simple préférence.</summary>
    OptionalTradeoff
}

/// <summary>Bilan du strobe + conseil guidé.</summary>
public sealed record BacklightStrobingAdvice(
    StrobingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la réduction de flou de mouvement par strobe du rétroéclairage — selon les marques
/// ULMB, MBR, BFI, DyAc (spec fiche 23 / écrans). La fonction strobe le rétroéclairage en phase avec le
/// rafraîchissement pour réduire le flou de persistance et rendre le mouvement plus net.
///
/// <para><b>Honnêteté (fiche 00) :</b> c'est un VRAI COMPROMIS, pas un gain gratuit — baisse nette de
/// luminosité, scintillement (fatigue visuelle possible), et sur la plupart des écrans INCOMPATIBILITÉ avec
/// la synchro adaptative (G-Sync/FreeSync) : on ne peut pas avoir les deux à la fois. Cela concerne la
/// NETTETÉ EN MOUVEMENT, pas la performance : aucune promesse de FPS. Réglage dans le menu de l'ÉCRAN (OSD),
/// l'application ne le touche pas — conseil guidé et réversible. On conseille de l'ESSAYER, pas de l'activer
/// d'office, et seulement quand la synchro adaptative n'est pas utilisée.</para>
/// </summary>
public static class BacklightStrobingAdvisor
{
    public static BacklightStrobingAdvice Advise(bool monitorSupports, bool adaptiveSyncInUse, UsageScenario scenario)
    {
        if (!monitorSupports)
        {
            return new BacklightStrobingAdvice(StrobingVerdict.NotSupported, false,
                "L'écran ne propose pas de réduction de flou par strobe du rétroéclairage (ULMB / MBR / BFI). " +
                "Rien à faire.");
        }

        if (adaptiveSyncInUse)
        {
            return new BacklightStrobingAdvice(StrobingVerdict.SkipConflictsWithVrr, false,
                "La plupart des écrans ne peuvent PAS activer le strobe (ULMB/MBR/BFI) et la synchro adaptative " +
                "(G-Sync/FreeSync) en même temps. Comme la synchro adaptative est utilisée, laissez le strobe " +
                "désactivé — sinon vous perdez le VRR et son anti-déchirure. Compromis d'image, pas de FPS.");
        }

        if (scenario == UsageScenario.Competitive || scenario == UsageScenario.Mixed)
        {
            return new BacklightStrobingAdvice(StrobingVerdict.ConsiderForCompetitive, true,
                "Sans synchro adaptative et en jeu compétitif, vous pouvez ESSAYER le strobe (ULMB/MBR/BFI) : il " +
                "réduit le flou de persistance et rend le mouvement plus net. MAIS il baisse nettement la " +
                "luminosité et scintille (fatigue visuelle possible), et demande une fréquence élevée et stable " +
                "pour bien rendre. À tester, pas à activer d'office. Guidé (menu de l'écran) ; netteté en " +
                "mouvement, pas de FPS.");
        }

        return new BacklightStrobingAdvice(StrobingVerdict.OptionalTradeoff, false,
            "L'écran propose le strobe (ULMB/MBR/BFI), mais son intérêt est surtout en jeu rapide. Il baisse la " +
            "luminosité et scintille ; en usage général ou en streaming, le laisser désactivé est raisonnable. " +
            "Simple préférence — compromis d'image, pas de FPS.");
    }
}
