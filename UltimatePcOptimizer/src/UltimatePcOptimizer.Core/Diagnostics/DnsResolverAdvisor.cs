using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État de santé de la résolution DNS.</summary>
public enum DnsHealth
{
    /// <summary>Résolution rapide.</summary>
    Fast,
    /// <summary>Résolution correcte.</summary>
    Acceptable,
    /// <summary>Résolution lente (ou échecs intermittents).</summary>
    Slow,
    /// <summary>Résolution défaillante (majorité ou totalité d'échecs).</summary>
    Failing,
    /// <summary>Aucune mesure disponible.</summary>
    Unknown
}

/// <summary>Bilan de résolution DNS + conseil guidé.</summary>
public sealed record DnsResolverAssessment(
    DnsHealth Health,
    int Checked,
    int Failed,
    double MedianMs,
    string Guidance);

/// <summary>
/// Évalue PUREMENT la santé de la résolution DNS à partir des mesures de l'audit réseau
/// (<see cref="DnsResult"/>, spec fiche 86 — DNS et résolution). L'audit mesure déjà temps et échecs ;
/// cette couche en tire un verdict unique et un conseil, car une liste de temps bruts ne dit pas à
/// l'utilisateur si son DNS va bien.
///
/// <para><b>Honnêteté (fiche 00) :</b> point clé — un DNS lent ou défaillant retarde le MATCHMAKING et
/// la CONNEXION aux serveurs, PAS la latence une fois en partie ; aucune promesse de FPS. Guidé :
/// l'application ne change jamais le résolveur, elle suggère seulement d'en essayer un réputé. Sans
/// mesure, conclut « inconnu » plutôt qu'un faux « rapide ». Le verdict prend le PIRE entre l'axe
/// latence et l'axe fiabilité (des échecs comptent plus que des millisecondes).</para>
/// </summary>
public static class DnsResolverAdvisor
{
    /// <summary>En dessous de ce temps médian (ms), la résolution est jugée rapide.</summary>
    public const double FastUnderMs = 20;
    /// <summary>En dessous de ce temps médian (ms), la résolution est jugée correcte.</summary>
    public const double AcceptableUnderMs = 50;
    /// <summary>À partir de cette proportion d'échecs, le résolveur est jugé défaillant.</summary>
    public const double FailingRatio = 0.5;

    public static DnsResolverAssessment Assess(IReadOnlyList<DnsResult> checks)
    {
        ArgumentNullException.ThrowIfNull(checks);

        var total = checks.Count;
        if (total == 0)
            return new DnsResolverAssessment(DnsHealth.Unknown, 0, 0, 0,
                "Pas de mesure DNS disponible : lancer un audit réseau pour évaluer la résolution.");

        var failed = checks.Count(c => !c.Resolved);
        var successfulTimes = checks.Where(c => c.Resolved).Select(c => c.ElapsedMs).OrderBy(x => x).ToList();
        var median = Median(successfulTimes);

        // Axe fiabilité.
        var failRatio = (double)failed / total;
        var allFailed = failed == total;

        // Axe latence (sur les résolutions réussies).
        var latencyHealth = successfulTimes.Count == 0
            ? DnsHealth.Failing
            : median < FastUnderMs ? DnsHealth.Fast
            : median < AcceptableUnderMs ? DnsHealth.Acceptable
            : DnsHealth.Slow;

        DnsHealth reliabilityHealth;
        if (allFailed || failRatio >= FailingRatio) reliabilityHealth = DnsHealth.Failing;
        else if (failed > 0) reliabilityHealth = DnsHealth.Slow; // échecs intermittents : au moins « lent »
        else reliabilityHealth = DnsHealth.Fast; // aucune pénalité de fiabilité

        var health = Worse(latencyHealth, reliabilityHealth);
        var intermittent = failed > 0 && !allFailed && failRatio < FailingRatio;

        return new DnsResolverAssessment(health, total, failed, median, Guidance(health, intermittent));
    }

    private static string Guidance(DnsHealth health, bool intermittent) => health switch
    {
        DnsHealth.Fast => "Résolution DNS rapide : rien à faire.",
        DnsHealth.Acceptable => "Résolution DNS correcte. Un résolveur public réputé peut la rendre un peu " +
            "plus régulière, sans effet sur la latence une fois en partie.",
        DnsHealth.Slow => "Résolution DNS lente" +
            (intermittent ? " et des résolutions ont échoué par intermittence" : "") +
            " : cela retarde le matchmaking et la connexion aux serveurs, pas la latence en partie. " +
            "Essayer un résolveur public réputé (guidé ; l'application ne change pas le DNS).",
        DnsHealth.Failing => "Résolution DNS défaillante : vérifier la connexion et le serveur DNS. " +
            "Un résolveur public réputé peut aider. L'application ne change pas le DNS.",
        _ => "Pas de mesure DNS disponible : lancer un audit réseau pour évaluer la résolution."
    };

    private static DnsHealth Worse(DnsHealth a, DnsHealth b) => Rank(a) >= Rank(b) ? a : b;

    // Rang croissant avec la gravité (Unknown mis à part, jamais comparé ici).
    private static int Rank(DnsHealth h) => h switch
    {
        DnsHealth.Fast => 0,
        DnsHealth.Acceptable => 1,
        DnsHealth.Slow => 2,
        DnsHealth.Failing => 3,
        _ => -1
    };

    private static double Median(IReadOnlyList<double> sorted)
    {
        if (sorted.Count == 0) return 0;
        var mid = sorted.Count / 2;
        var value = sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
        return Math.Round(value, 1);
    }
}
