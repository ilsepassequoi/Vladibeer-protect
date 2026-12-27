namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'effet d'un second écran pendant le jeu.</summary>
public enum SecondaryMonitorVerdict
{
    /// <summary>Un seul écran : rien à considérer.</summary>
    NoSecondMonitorNothingToDo,
    /// <summary>Second écran, pas de contenu lourd, aucun symptôme : rien à faire.</summary>
    PresentNoSymptomFine,
    /// <summary>Contenu lourd sur le second écran mais aucun symptôme : simple information.</summary>
    PresentHeavyContentNoSymptom,
    /// <summary>Saccades + contenu lourd sur le second écran : fermer/mettre en pause ce contenu.</summary>
    StutterCloseSecondaryContent,
    /// <summary>Saccades + fréquences différentes : aligner les fréquences ou désactiver en dernier recours.</summary>
    StutterMatchRefreshOrDisable,
    /// <summary>Saccades sans cause liée au second écran : chercher ailleurs.</summary>
    StutterCauseElsewhere
}

/// <summary>Bilan de l'effet du second écran + conseil guidé.</summary>
public sealed record SecondaryMonitorAdvice(
    SecondaryMonitorVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur l'effet d'un SECOND ÉCRAN pendant le jeu, d'après sa
/// présence, une éventuelle différence de fréquence avec l'écran principal, la lecture de contenu lourd/animé
/// dessus, et un symptôme de saccades observé (spec fiche 23 — écrans + règle de vérité fiche 00).
///
/// <para>Position honnête (anti-placebo) :
/// <list type="bullet">
/// <item>On ne désactive PAS un second écran « par précaution » : il est utile (communication, supervision,
/// streaming) et, sans symptôme, il ne pose pas de problème.</item>
/// <item>Les vrais leviers, UNIQUEMENT en cas de saccades confirmées : fermer/mettre en pause un contenu
/// lourd ou animé sur le second écran (vidéo, animations de navigateur consomment du GPU), ou aligner les
/// fréquences des deux écrans — une différence de fréquence est une cause connue de micro-saccades sur certains
/// systèmes. Désactiver le second écran pendant le jeu reste un DERNIER recours.</item>
/// <item>Si des saccades existent sans contenu lourd ni écart de fréquence, le second écran n'est
/// probablement pas en cause : chercher ailleurs (compilation de shaders, thermique, pilotes).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de micro-saccades éventuelles et
/// d'usage GPU de fond, pas d'un gain de cadence. Le changement n'est suggéré qu'en réaction à des saccades
/// confirmées avec une cause identifiée. Distinct de <see cref="MultiPlaneOverlayAdvisor"/> (contournement d'un
/// bug de scintillement) et de <see cref="RefreshRateSelectionAdvisor"/> (fréquence de l'écran principal vs son
/// max). Réglage guidé ; l'application ne modifie rien.</para>
/// </summary>
public static class SecondaryMonitorAdvisor
{
    private const string Guidance =
        " Réglage guidé, réversible ; l'application ne modifie rien. Il s'agit de micro-saccades éventuelles et " +
        "d'usage GPU de fond, pas d'un gain de cadence : aucune promesse de FPS.";

    public static SecondaryMonitorAdvice Advise(
        bool secondMonitorPresent, bool refreshMismatch, bool heavyContentOnSecondary, bool stutterObserved)
    {
        if (!secondMonitorPresent)
        {
            return new SecondaryMonitorAdvice(SecondaryMonitorVerdict.NoSecondMonitorNothingToDo, false,
                "Un seul écran est détecté : il n'y a pas de second écran à considérer." + Guidance);
        }

        if (stutterObserved)
        {
            if (heavyContentOnSecondary)
            {
                return new SecondaryMonitorAdvice(SecondaryMonitorVerdict.StutterCloseSecondaryContent, true,
                    "Saccades observées avec un contenu lourd ou animé en cours sur le second écran (vidéo, " +
                    "animations de navigateur) : fermez-le ou mettez-le en pause pendant le jeu — c'est le " +
                    "correctif le plus ciblé, ce contenu consomme du GPU." + Guidance);
            }

            if (refreshMismatch)
            {
                return new SecondaryMonitorAdvice(SecondaryMonitorVerdict.StutterMatchRefreshOrDisable, true,
                    "Saccades observées et le second écran tourne à une fréquence différente de l'écran " +
                    "principal : essayez d'aligner leurs fréquences, ou, en dernier recours, désactivez le second " +
                    "écran pendant le jeu — c'est une cause connue de micro-saccades sur certains systèmes." +
                    Guidance);
            }

            return new SecondaryMonitorAdvice(SecondaryMonitorVerdict.StutterCauseElsewhere, false,
                "Saccades observées, mais sans contenu lourd sur le second écran ni écart de fréquence : il n'est " +
                "probablement pas en cause. Cherchez ailleurs (compilation de shaders, thermique, pilotes)." +
                Guidance);
        }

        if (heavyContentOnSecondary)
        {
            return new SecondaryMonitorAdvice(SecondaryMonitorVerdict.PresentHeavyContentNoSymptom, false,
                "Un contenu lourd ou animé tourne sur le second écran mais aucune saccade n'est signalée : rien à " +
                "changer. Gardez simplement à l'esprit que ce contenu consomme un peu de GPU ; agissez seulement " +
                "si des saccades apparaissent." + Guidance);
        }

        return new SecondaryMonitorAdvice(SecondaryMonitorVerdict.PresentNoSymptomFine, false,
            "Second écran présent, sans contenu lourd ni saccade : rien à faire. Ne le désactivez pas « pour " +
            "gagner des images » — sans symptôme, il ne nuit pas et reste utile (communication, supervision, " +
            "streaming)." + Guidance);
    }
}
