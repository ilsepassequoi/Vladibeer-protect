namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'intervalle entre images clés (keyframe interval) pour le streaming.</summary>
public enum KeyframeVerdict
{
    /// <summary>Intervalle idéal (2 secondes).</summary>
    Ideal,

    /// <summary>Intervalle acceptable mais la convention reste 2 secondes.</summary>
    Acceptable,

    /// <summary>Réglé sur « auto » : à fixer explicitement pour la stabilité.</summary>
    Auto,

    /// <summary>Trop élevé : problèmes de recherche (seek) et de latence, compatibilité plateforme.</summary>
    TooHigh
}

/// <summary>
/// Conseiller sur l'intervalle entre images clés pour le streaming (thème streaming, section H,
/// fiches 72/74). Les plateformes (Twitch, YouTube) recommandent un intervalle de <b>2 secondes</b> :
/// un intervalle trop long dégrade la recherche dans le direct et la latence, et « auto » produit un
/// GOP variable que certaines plateformes gèrent mal.
///
/// <para>Logique pure et déterministe : un <b>calculateur</b> pour la page Streaming. Le réglage se
/// fait dans OBS — conseil <b>guidé</b>, jamais appliqué automatiquement. Cela concerne la
/// compatibilité et la latence du direct, pas les FPS en jeu.</para>
/// </summary>
public static class StreamKeyframeAdvisor
{
    /// <summary>Intervalle recommandé (secondes), convention commune Twitch/YouTube.</summary>
    public const int RecommendedIntervalSeconds = 2;

    /// <summary>Au-delà de cet intervalle (secondes), on considère le réglage trop élevé.</summary>
    public const int MaxReasonableSeconds = 4;

    /// <summary>
    /// Évalue un intervalle entre images clés <paramref name="intervalSeconds"/> (0 = auto).
    /// </summary>
    /// <param name="intervalSeconds">Intervalle configuré en secondes ; 0 signifie « auto ». Doit être ≥ 0.</param>
    public static KeyframeAdvice Advise(int intervalSeconds)
    {
        if (intervalSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(intervalSeconds), "L'intervalle doit être positif ou nul (0 = auto).");

        KeyframeVerdict verdict =
            intervalSeconds == 0 ? KeyframeVerdict.Auto
            : intervalSeconds == RecommendedIntervalSeconds ? KeyframeVerdict.Ideal
            : intervalSeconds <= MaxReasonableSeconds ? KeyframeVerdict.Acceptable
            : KeyframeVerdict.TooHigh;

        string advice = verdict switch
        {
            KeyframeVerdict.Auto =>
                "Intervalle d'images clés sur « auto » : fixez-le explicitement à 2 secondes. « Auto » " +
                "produit un GOP variable que certaines plateformes gèrent mal (compatibilité, latence du direct).",
            KeyframeVerdict.Ideal =>
                "Intervalle d'images clés de 2 secondes : c'est la valeur recommandée (Twitch/YouTube). Rien à changer.",
            KeyframeVerdict.Acceptable =>
                $"Intervalle d'images clés de {intervalSeconds} s : acceptable, mais la convention est 2 secondes " +
                "(meilleure recherche dans le direct et compatibilité). Réglage dans OBS, sans effet sur les FPS.",
            _ =>
                $"Intervalle d'images clés de {intervalSeconds} s : trop élevé. Au-delà de " +
                $"{MaxReasonableSeconds} s, la recherche dans le direct et la latence se dégradent et certaines " +
                "plateformes transcodent mal. Réglez 2 secondes dans OBS."
        };

        return new KeyframeAdvice(verdict, intervalSeconds, RecommendedIntervalSeconds, advice);
    }
}

/// <summary>Résultat de <see cref="StreamKeyframeAdvisor.Advise"/>.</summary>
/// <param name="Verdict">Ideal / Acceptable / Auto / TooHigh.</param>
/// <param name="ConfiguredSeconds">L'intervalle configuré pris en compte (0 = auto).</param>
/// <param name="RecommendedSeconds">L'intervalle recommandé (2 s).</param>
/// <param name="Advice">Explication honnête, guidée, destinée à l'utilisateur.</param>
public sealed record KeyframeAdvice(
    KeyframeVerdict Verdict,
    int ConfiguredSeconds,
    int RecommendedSeconds,
    string Advice);
