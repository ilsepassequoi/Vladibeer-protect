namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le taux de scrutation (polling rate) de la souris.</summary>
public enum MousePollingVerdict
{
    /// <summary>Taux bas : une augmentation est conseillée.</summary>
    TooLow,

    /// <summary>Taux correct ; un léger mieux reste possible.</summary>
    Acceptable,

    /// <summary>Bon taux pour le jeu compétitif.</summary>
    Good,

    /// <summary>Au-delà de 1000 Hz : gain marginal, coût CPU en hausse.</summary>
    DiminishingReturns
}

/// <summary>
/// Conseiller sur le taux de scrutation de la souris (thème entrée / latence, pertinent pour le
/// jeu compétitif). Un taux plus élevé (ex. 1000 Hz au lieu de 125 Hz) réduit et régularise
/// légèrement la latence d'entrée. Au-delà de 1000 Hz, le gain devient marginal et peut augmenter
/// l'usage CPU.
///
/// <para>Logique pure : il raisonne sur une valeur en Hz lue ailleurs (logiciel de la souris /
/// Windows, marqué 🔲). Le réglage se fait dans le logiciel du constructeur : conseil <b>guidé</b>,
/// l'application ne le change pas. Honnête : il s'agit de latence et de régularité d'entrée, jamais
/// d'un gain de FPS.</para>
/// </summary>
public static class MouseInputAdvisor
{
    /// <summary>En dessous de ce taux (Hz), la latence d'entrée gagne nettement à être augmentée.</summary>
    public const int LowThresholdHz = 250;

    /// <summary>À partir de ce taux (Hz), la souris est considérée « bonne » pour le compétitif.</summary>
    public const int GoodThresholdHz = 500;

    /// <summary>Au-delà de ce taux (Hz), le gain devient marginal (rendements décroissants).</summary>
    public const int DiminishingReturnsThresholdHz = 1000;

    /// <summary>Conseille sur un taux de scrutation mesuré <paramref name="pollingHz"/> (en Hz).</summary>
    /// <param name="pollingHz">Taux de scrutation en Hz. Doit être strictement positif.</param>
    public static MouseInputAdvice Advise(int pollingHz)
    {
        if (pollingHz <= 0)
            throw new ArgumentOutOfRangeException(nameof(pollingHz), "Le taux de scrutation doit être strictement positif.");

        MousePollingVerdict verdict =
            pollingHz < LowThresholdHz ? MousePollingVerdict.TooLow
            : pollingHz < GoodThresholdHz ? MousePollingVerdict.Acceptable
            : pollingHz <= DiminishingReturnsThresholdHz ? MousePollingVerdict.Good
            : MousePollingVerdict.DiminishingReturns;

        string advice = verdict switch
        {
            MousePollingVerdict.TooLow =>
                $"Taux de scrutation bas ({pollingHz} Hz). Le passer à 500–1000 Hz réduit et régularise " +
                "légèrement la latence d'entrée. Réglage à faire dans le logiciel de la souris — guidé, " +
                "sans incidence sur les FPS.",
            MousePollingVerdict.Acceptable =>
                $"Taux correct ({pollingHz} Hz). Monter à 1000 Hz apporterait un léger mieux sur la " +
                "régularité de la latence d'entrée, sans effet sur les FPS. Réglage guidé (logiciel de la souris).",
            MousePollingVerdict.Good =>
                $"Bon taux de scrutation ({pollingHz} Hz) pour le jeu compétitif. Rien à changer.",
            _ =>
                $"Taux très élevé ({pollingHz} Hz). Au-delà de 1000 Hz, le gain de latence devient marginal " +
                "et peut augmenter l'usage CPU ; 1000 Hz suffit pour la plupart des configurations. Aucun effet sur les FPS."
        };

        return new MouseInputAdvice(verdict, pollingHz, ChangeSuggested: verdict == MousePollingVerdict.TooLow, advice);
    }
}

/// <summary>Résultat de <see cref="MouseInputAdvisor.Advise"/>.</summary>
/// <param name="Verdict">TooLow / Acceptable / Good / DiminishingReturns.</param>
/// <param name="PollingHz">Le taux de scrutation pris en compte (Hz).</param>
/// <param name="ChangeSuggested">Vrai seulement quand une augmentation est activement conseillée.</param>
/// <param name="Advice">Explication honnête, guidée, destinée à l'utilisateur.</param>
public sealed record MouseInputAdvice(
    MousePollingVerdict Verdict,
    int PollingHz,
    bool ChangeSuggested,
    string Advice);
