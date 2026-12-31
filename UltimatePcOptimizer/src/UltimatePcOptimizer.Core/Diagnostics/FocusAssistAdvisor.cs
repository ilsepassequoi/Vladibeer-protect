using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la règle automatique « quand je joue » de l'Assistant de concentration.</summary>
public enum FocusAssistVerdict
{
    /// <summary>La règle « quand je joue » est déjà active.</summary>
    AlreadyOn,
    /// <summary>Règle inactive sur un profil qui gagne à l'activer : activation conseillée.</summary>
    EnableRecommended,
    /// <summary>Règle inactive : simple préférence (rester joignable ou non).</summary>
    OptionalPreference
}

/// <summary>Bilan de l'Assistant de concentration + conseil guidé.</summary>
public sealed record FocusAssistAdvice(
    FocusAssistVerdict Verdict,
    bool GameRuleEnabled,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la règle automatique « quand je joue » de l'Assistant de concentration (Windows 11 :
/// « Ne pas déranger »), qui masque les notifications pendant une partie en plein écran (spec fiche 34 /
/// confort). Sans elle, une notification peut surgir en pleine partie — bannière, son, voire perte de focus
/// en plein écran exclusif — et, en streaming, APPARAÎTRE sur la capture (fuite d'information privée).
///
/// <para><b>Honnêteté (fiche 00) :</b> le sujet est l'INTERRUPTION et la confidentialité à l'écran, PAS la
/// performance — aucun gain de FPS n'est promis. Le conseil reste GUIDÉ (Paramètres &gt; Système &gt;
/// Assistant de concentration / Ne pas déranger) et réversible ; l'application ne modifie rien. Pour un
/// usage général, c'est présenté comme une PRÉFÉRENCE (rester joignable), pas une obligation.</para>
/// </summary>
public static class FocusAssistAdvisor
{
    public static FocusAssistAdvice Advise(bool gamePlayingRuleEnabled, UsageScenario scenario)
    {
        if (gamePlayingRuleEnabled)
        {
            return new FocusAssistAdvice(FocusAssistVerdict.AlreadyOn, gamePlayingRuleEnabled, false,
                "La règle automatique « quand je joue » est active : les notifications sont masquées pendant une " +
                "partie en plein écran. Rien à faire.");
        }

        bool recommend = scenario is UsageScenario.Competitive or UsageScenario.Mixed or UsageScenario.Streaming;

        if (recommend)
        {
            string streamingNote = scenario is UsageScenario.Streaming or UsageScenario.Mixed
                ? " En streaming, cela évite aussi qu'une notification privée apparaisse à l'écran sur la capture."
                : string.Empty;

            return new FocusAssistAdvice(FocusAssistVerdict.EnableRecommended, gamePlayingRuleEnabled, true,
                "La règle automatique « quand je joue » est désactivée : une notification peut surgir en pleine " +
                "partie (bannière, son, voire perte de focus en plein écran exclusif). Conseil : l'activer dans " +
                "Paramètres > Système > Assistant de concentration / Ne pas déranger (règles automatiques)." +
                streamingNote + " Confort et confidentialité, pas de FPS ; guidé et réversible.");
        }

        return new FocusAssistAdvice(FocusAssistVerdict.OptionalPreference, gamePlayingRuleEnabled, false,
            "La règle automatique « quand je joue » est désactivée. L'activer évite les notifications en pleine " +
            "partie ; c'est une préférence, selon que vous souhaitez rester joignable pendant le jeu. Guidé, " +
            "réversible, aucun gain de FPS.");
    }
}
