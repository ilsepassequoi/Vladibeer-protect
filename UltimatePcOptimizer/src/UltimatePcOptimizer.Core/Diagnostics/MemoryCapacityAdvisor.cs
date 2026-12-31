using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict de capacité mémoire pour le scénario d'usage.</summary>
public enum MemoryCapacityVerdict
{
    /// <summary>Juste : en dessous du confort pour l'usage visé, pagination probable sous charge.</summary>
    Tight,
    /// <summary>Suffisant, mais sans grande marge.</summary>
    Adequate,
    /// <summary>Confortable pour l'usage visé.</summary>
    Comfortable,
    /// <summary>Large : au-delà, gain marginal pour le jeu.</summary>
    Ample,
    /// <summary>Capacité indisponible.</summary>
    Unknown
}

/// <summary>Bilan de capacité mémoire + conseil guidé.</summary>
public sealed record MemoryCapacityAssessment(MemoryCapacityVerdict Verdict, double TotalGib, string Guidance);

/// <summary>
/// Conseille PUREMENT sur la CAPACITÉ mémoire selon le scénario (spec fiches 21/44). Distinct de la
/// pression mémoire en temps réel (<c>MemoryPressureRule</c>) : ici on juge la quantité installée face à
/// ce que le jeu — et, en streaming, OBS + navigateur + chat — demandent. Les seuils dépendent du
/// scénario : streamer réclame plus de RAM que jouer seul.
///
/// <para><b>Honnêteté (fiche 00) :</b> cadré en PAGINATION et à-coups (quand la RAM est pleine, Windows
/// pagine → micro-saccades), jamais en gain de FPS ; purement informatif — l'application n'ajoute pas de
/// RAM, elle situe la capacité ; une capacité inconnue reste « inconnue » plutôt qu'un faux verdict. Les
/// seuils sont documentés (base confortable 16 Gio pour le jeu, 32 Gio pour le streaming).</para>
/// </summary>
public static class MemoryCapacityAdvisor
{
    private const double BytesPerGib = 1024d * 1024d * 1024d;

    public static MemoryCapacityAssessment Assess(long totalBytes, UsageScenario scenario)
    {
        if (totalBytes <= 0)
            return new MemoryCapacityAssessment(MemoryCapacityVerdict.Unknown, 0,
                "Capacité mémoire indisponible : impossible de situer la RAM installée.");

        var gib = Math.Round(totalBytes / BytesPerGib, 1);
        var roundedGib = (int)Math.Round(totalBytes / BytesPerGib); // RAM nominale en Gio entiers

        var streaming = scenario is UsageScenario.Streaming or UsageScenario.Mixed;
        int tightBelow = streaming ? 16 : 8;
        int comfortableAt = streaming ? 32 : 16;
        int ampleAt = streaming ? 64 : 32;

        MemoryCapacityVerdict verdict =
            roundedGib < tightBelow ? MemoryCapacityVerdict.Tight
            : roundedGib < comfortableAt ? MemoryCapacityVerdict.Adequate
            : roundedGib < ampleAt ? MemoryCapacityVerdict.Comfortable
            : MemoryCapacityVerdict.Ample;

        return new MemoryCapacityAssessment(verdict, gib, Guidance(verdict, gib, streaming, comfortableAt));
    }

    private static string Guidance(MemoryCapacityVerdict verdict, double gib, bool streaming, int comfortableAt) =>
        verdict switch
        {
            MemoryCapacityVerdict.Tight => streaming
                ? $"RAM juste pour diffuser : {gib:0.#} Gio. Jeu + OBS + navigateur + chat tiennent mal sous " +
                  "16 Gio ; 32 Gio est confortable pour streamer. Moins de pagination et d'à-coups, pas un gain de FPS."
                : $"RAM juste pour le jeu moderne : {gib:0.#} Gio. Sous 16 Gio, certains jeux paginent " +
                  "(micro-saccades) quand la RAM est pleine ; 16 Gio est la base confortable. Pas un gain de FPS, " +
                  "mais moins d'à-coups liés à la pagination.",
            MemoryCapacityVerdict.Adequate =>
                $"RAM suffisante : {gib:0.#} Gio. Convenable pour l'usage visé ; passer à {comfortableAt} Gio " +
                "apporte de la marge en multitâche. Cadré en pagination, pas en FPS.",
            MemoryCapacityVerdict.Comfortable =>
                $"RAM confortable : {gib:0.#} Gio. Rien à faire côté capacité pour l'usage visé.",
            MemoryCapacityVerdict.Ample =>
                $"RAM large : {gib:0.#} Gio. Au-delà, le gain pour le jeu seul est marginal ; la capacité n'est " +
                "pas un facteur limitant.",
            _ => "Capacité mémoire indisponible : impossible de situer la RAM installée."
        };
}
