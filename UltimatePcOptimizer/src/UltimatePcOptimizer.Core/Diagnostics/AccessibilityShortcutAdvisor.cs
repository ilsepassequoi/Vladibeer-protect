namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les raccourcis clavier d'accessibilité susceptibles d'interrompre une partie.</summary>
public enum AccessibilityShortcutVerdict
{
    /// <summary>Aucun raccourci interruptif actif.</summary>
    None,
    /// <summary>Au moins un raccourci peut surgir en jeu : désactivation du RACCOURCI conseillée.</summary>
    DisableRecommended
}

/// <summary>Bilan des raccourcis d'accessibilité + conseil guidé.</summary>
public sealed record AccessibilityShortcutAdvice(
    AccessibilityShortcutVerdict Verdict,
    IReadOnlyList<string> ShortcutsToDisable,
    string Advice);

/// <summary>
/// Repère PUREMENT les RACCOURCIS clavier d'accessibilité de Windows qui peuvent surgir en pleine partie —
/// Touches rémanentes (Maj ×5), Touches filtres (Maj maintenue 8 s), Touches bascule (Verr. num. maintenue
/// 5 s) — et conseille de désactiver le RACCOURCI, pas la fonction (spec fiche 34 / confort de jeu).
///
/// <para><b>Honnêteté (fiche 00) :</b> le sujet est l'INTERRUPTION (fenêtre surgissante, changement
/// inattendu du comportement des touches), PAS la performance — aucun gain de FPS n'est promis. Le conseil
/// préserve la FONCTION d'accessibilité (utile à qui en a besoin) et ne désactive que le déclencheur
/// clavier ; guidé (Paramètres &gt; Accessibilité &gt; Clavier), réversible, l'application ne modifie rien.</para>
/// </summary>
public static class AccessibilityShortcutAdvisor
{
    public static AccessibilityShortcutAdvice Assess(
        bool stickyKeysShortcutEnabled,
        bool filterKeysShortcutEnabled,
        bool toggleKeysShortcutEnabled)
    {
        var shortcuts = new List<string>();
        if (stickyKeysShortcutEnabled) shortcuts.Add("Touches rémanentes (Maj ×5)");
        if (filterKeysShortcutEnabled) shortcuts.Add("Touches filtres (Maj droite maintenue 8 s)");
        if (toggleKeysShortcutEnabled) shortcuts.Add("Touches bascule (Verr. num. maintenue 5 s)");

        if (shortcuts.Count == 0)
        {
            return new AccessibilityShortcutAdvice(AccessibilityShortcutVerdict.None, shortcuts,
                "Aucun raccourci d'accessibilité susceptible d'interrompre une partie n'est actif. Rien à faire.");
        }

        var advice =
            $"Raccourci(s) clavier actif(s) pouvant surgir en pleine partie : {string.Join(", ", shortcuts)}. " +
            "Ces raccourcis ouvrent une fenêtre ou changent le comportement des touches au mauvais moment " +
            "(ex. Maj ×5 ouvre les Touches rémanentes). Conseil : désactiver le RACCOURCI (pas la fonction) dans " +
            "Paramètres > Accessibilité > Clavier, pour que la fonction reste disponible à qui en a besoin. " +
            "Guidé et réversible — l'application ne modifie rien. Cela concerne le confort, pas les FPS.";

        return new AccessibilityShortcutAdvice(AccessibilityShortcutVerdict.DisableRecommended, shortcuts, advice);
    }
}
