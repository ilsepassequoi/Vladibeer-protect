namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict d'ensemble de la chaîne de latence LOCALE (geste → écran).</summary>
public enum LocalLatencyVerdict
{
    /// <summary>Tous les maillons locaux connus sont au mieux.</summary>
    Tight,
    /// <summary>Un maillon mérite un réglage optionnel.</summary>
    Workable,
    /// <summary>Un maillon demande une vraie attention.</summary>
    NeedsAttention
}

/// <summary>Synthèse de la chaîne de latence locale : maillons + maillon le plus faible + actions.</summary>
public sealed record LocalLatencyChainSummary(
    LocalLatencyVerdict Verdict,
    InputReadiness Input,
    DpcLatencyVerdict SystemDpc,
    RefreshAdequacy Display,
    string WeakestLink,
    IReadOnlyList<string> Actions,
    string Summary);

/// <summary>
/// Compose les trois maillons LOCAUX entre le geste du joueur et ce qu'il voit/entend — le périphérique
/// d'entrée (<see cref="InputLatencyReport"/>), la latence système DPC (<see cref="DpcLatencyAdvisor"/>) et
/// la fréquence d'écran (<see cref="RefreshRateAdvisor"/>) — en UNE lecture « chaîne de latence » (spec
/// fiches 91/92, usage compétitif). Suit le même motif « maillon le plus faible + actions priorisées » que
/// <c>NetworkReadinessReport</c> et <c>InputLatencyReport</c>.
///
/// <para><b>Honnêteté (fiche 00) :</b> la lecture est QUALITATIVE — AUCUNE durée en millisecondes n'est
/// inventée (additionner les maillons donnerait un faux total), aucun FPS n'est promis. Elle couvre la
/// chaîne LOCALE seulement ; la latence RÉSEAU (serveur de jeu) est évaluée à part (`NetworkReadinessReport`).
/// Les maillons non encore mesurés (données Windows à venir : DPC, fréquence) sont signalés comme tels
/// plutôt que supposés bons ; le verdict suit le PIRE maillon connu, sans masquage. N'applique rien.</para>
/// </summary>
public static class LocalLatencyChainReport
{
    public static LocalLatencyChainSummary Compose(
        InputReadiness input,
        DpcLatencyVerdict systemDpc,
        RefreshAdequacy display)
    {
        int inputRank = input switch
        {
            InputReadiness.Ready => 0,
            InputReadiness.MinorTweaks => 1,
            _ => 2
        };

        int? dpcRank = systemDpc switch
        {
            DpcLatencyVerdict.Good => 0,
            DpcLatencyVerdict.Acceptable => 1,
            DpcLatencyVerdict.Elevated => 2,
            DpcLatencyVerdict.Problematic => 3,
            _ => null
        };

        int? displayRank = display switch
        {
            RefreshAdequacy.Good or RefreshAdequacy.Ample => 0,
            RefreshAdequacy.Adequate => 1,
            RefreshAdequacy.Low => 2,
            _ => null
        };

        // L'entrée est toujours connue : le pire maillon connu est donc toujours déterminable.
        int worst = inputRank;
        if (dpcRank is int d && d > worst) worst = d;
        if (displayRank is int r && r > worst) worst = r;

        var verdict = worst == 0 ? LocalLatencyVerdict.Tight
            : worst == 1 ? LocalLatencyVerdict.Workable
            : LocalLatencyVerdict.NeedsAttention;

        // Maillon(s) le(s) plus faible(s), seulement si un vrai point faible existe.
        var weak = new List<string>();
        if (worst > 0)
        {
            if (inputRank == worst) weak.Add("périphérique d'entrée");
            if (dpcRank == worst) weak.Add("latence système (DPC)");
            if (displayRank == worst) weak.Add("fréquence d'écran");
        }
        var weakest = string.Join(", ", weak);

        // Actions, par gravité décroissante (ordre de maillon stable à gravité égale).
        var scored = new List<(int rank, int order, string text)>();
        if (inputRank > 0)
            scored.Add((inputRank, 0, inputRank >= 2
                ? "Régler la chaîne d'entrée avant la compétition (voir le détail entrée : accélération puis scrutation)."
                : "Réglage d'entrée optionnel possible (voir le détail entrée)."));
        if (dpcRank is int dr && dr > 0)
            scored.Add((dr, 1, dr >= 3
                ? "Diagnostiquer en priorité la latence DPC (un pilote monopolise le CPU — ex. LatencyMon)."
                : dr == 2
                    ? "Diagnostiquer la latence DPC élevée (pilotes réseau/GPU/stockage, gestion d'alimentation)."
                    : "Latence DPC correcte : surveiller l'apparition de craquements sous charge."));
        if (displayRank is int rr && rr > 0)
            scored.Add((rr, 2, rr >= 2
                ? "Fréquence d'écran basse : activer la fréquence native dans Windows ; un écran plus rapide aiderait."
                : "Fréquence d'écran convenable : un écran plus rapide améliorerait la fluidité perçue."));

        var actions = scored
            .OrderByDescending(s => s.rank)
            .ThenBy(s => s.order)
            .Select(s => s.text)
            .ToArray();

        var unknowns = new List<string>();
        if (dpcRank is null) unknowns.Add("latence système (DPC)");
        if (displayRank is null) unknowns.Add("fréquence d'écran");

        var head = verdict switch
        {
            LocalLatencyVerdict.Tight => "Chaîne de latence locale au mieux sur les maillons connus.",
            LocalLatencyVerdict.Workable => $"Chaîne de latence locale correcte ; point à surveiller : {weakest}.",
            _ => $"Chaîne de latence locale à améliorer ; maillon le plus faible : {weakest}."
        };

        var scope = " Cette lecture couvre la chaîne LOCALE (périphérique → système → écran) entre votre geste et " +
            "ce que vous voyez ; la latence RÉSEAU (serveur de jeu) est évaluée à part. Aucune durée en " +
            "millisecondes n'est additionnée, aucun FPS promis.";

        var partial = unknowns.Count > 0
            ? $" Maillons non encore mesurés (données Windows à venir) : {string.Join(", ", unknowns)} — lecture partielle."
            : string.Empty;

        return new LocalLatencyChainSummary(verdict, input, systemDpc, display, weakest, actions, head + scope + partial);
    }
}
