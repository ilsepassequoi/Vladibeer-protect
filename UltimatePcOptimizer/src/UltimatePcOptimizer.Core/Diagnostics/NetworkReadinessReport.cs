using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict de préparation réseau pour le jeu en ligne / le streaming.</summary>
public enum NetworkReadiness
{
    /// <summary>Prête : qualité et latence sous charge toutes deux au vert.</summary>
    Ready,
    /// <summary>Utilisable : correcte, sans drapeau rouge, améliorable.</summary>
    Usable,
    /// <summary>Limite : un point pénalise sensiblement le jeu en ligne.</summary>
    Marginal,
    /// <summary>Pas prête : un problème sérieux à corriger d'abord.</summary>
    NotReady
}

/// <summary>Synthèse de préparation réseau + l'action la plus utile.</summary>
public sealed record NetworkReadinessResult(
    NetworkReadiness Readiness,
    ConnectionQuality Quality,
    BufferbloatGrade Bufferbloat,
    string PrimaryStep,
    string Summary);

/// <summary>
/// Compose PUREMENT la note de qualité de connexion (<see cref="ConnectionQualityGrader"/>, fiche 84 —
/// latence/gigue/pertes) et la note de bufferbloat (<see cref="BufferbloatGrader"/>, fiche 85 — latence
/// SOUS CHARGE) en UNE préparation réseau et UNE action prioritaire. Les deux notes existent séparément,
/// mais le joueur a besoin d'une réponse unique « ma connexion est-elle prête ? » et d'un geste à faire
/// en premier.
///
/// <para><b>Honnêteté (fiche 00) :</b> la préparation est le PIRE des deux axes (une latence à vide
/// excellente mais une latence sous charge catastrophique n'est pas « prête ») ; le scénario oriente la
/// formulation de l'étape, jamais le verdict (la mesure est ce qu'elle est) ; tout est cadré en
/// latence/gigue/pertes, jamais en FPS, et aucune action n'est appliquée (routeur/réglages laissés à
/// l'utilisateur).</para>
/// </summary>
public static class NetworkReadinessReport
{
    public static NetworkReadinessResult Evaluate(
        ConnectionQualityResult quality, BufferbloatResult bufferbloat, UsageScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(quality);
        ArgumentNullException.ThrowIfNull(bufferbloat);

        var qRank = QualityRank(quality.Overall);
        var bRank = BufferbloatRank(bufferbloat.Grade);
        var overall = RankToReadiness(Math.Max(qRank, bRank));

        // Problème dominant → une seule étape prioritaire.
        bool bufferbloatDominates =
            bRank > qRank
            || (bRank == qRank && bRank > 0 && scenario is UsageScenario.Competitive or UsageScenario.Mixed);

        string step;
        if (qRank == 0 && bRank == 0)
            step = "Rien d'essentiel : privilégier l'Ethernet et garder la ligne peu chargée pendant les sessions.";
        else if (bufferbloatDominates)
            step = "Latence sous charge dégradée (bufferbloat) : activer une gestion de file d'attente (SQM, " +
                "cake/fq_codel) sur le routeur et limiter le débit à ~90 % de la ligne — c'est elle qui " +
                "pénalise le jeu en ligne quand la ligne est chargée. Réglage sur le routeur.";
        else
            step = QualityStep(quality);

        return new NetworkReadinessResult(overall, quality.Overall, bufferbloat.Grade, step,
            BuildSummary(overall, quality.Overall, bufferbloat.Grade, scenario));
    }

    private static int QualityRank(ConnectionQuality q) => q switch
    {
        ConnectionQuality.Excellent => 0,
        ConnectionQuality.Good => 1,
        ConnectionQuality.Fair => 2,
        _ => 3 // Poor
    };

    private static int BufferbloatRank(BufferbloatGrade g) => g switch
    {
        BufferbloatGrade.A => 0,
        BufferbloatGrade.B => 1,
        BufferbloatGrade.C => 2,
        _ => 3 // D, F
    };

    private static NetworkReadiness RankToReadiness(int rank) => rank switch
    {
        0 => NetworkReadiness.Ready,
        1 => NetworkReadiness.Usable,
        2 => NetworkReadiness.Marginal,
        _ => NetworkReadiness.NotReady
    };

    // Choisit l'étape selon le pire sous-axe de la qualité (pertes > gigue > latence).
    private static string QualityStep(ConnectionQualityResult q)
    {
        if (QualityRank(q.Loss) >= QualityRank(q.Jitter) && QualityRank(q.Loss) >= QualityRank(q.Latency)
            && QualityRank(q.Loss) > 0)
            return "Pertes de paquets : privilégier l'Ethernet, vérifier le câble ou le signal Wi-Fi et la " +
                "saturation de la ligne. Les pertes se traduisent par des à-coups et des tirs « avalés ».";

        if (QualityRank(q.Jitter) >= QualityRank(q.Latency) && QualityRank(q.Jitter) > 0)
            return "Gigue élevée : privilégier l'Ethernet et réduire la charge réseau concurrente " +
                "(téléchargements, autres appareils). La régularité compte plus que la latence brute.";

        return "Latence élevée : choisir un serveur de jeu plus proche et privilégier l'Ethernet. " +
            "Au-delà, la latence dépend surtout du fournisseur et de la distance au serveur.";
    }

    private static string BuildSummary(
        NetworkReadiness readiness, ConnectionQuality quality, BufferbloatGrade bufferbloat, UsageScenario scenario)
    {
        var verdict = readiness switch
        {
            NetworkReadiness.Ready => "Connexion prête",
            NetworkReadiness.Usable => "Connexion utilisable",
            NetworkReadiness.Marginal => "Connexion limite",
            _ => "Connexion pas prête"
        };
        var focus = scenario is UsageScenario.Competitive or UsageScenario.Mixed
            ? " En compétition, la régularité (gigue, latence sous charge) prime sur la latence brute."
            : scenario == UsageScenario.Streaming
                ? " Pour le streaming, la stabilité du débit montant compte autant que ces mesures."
                : string.Empty;
        return $"{verdict} : qualité {quality}, bufferbloat {bufferbloat}. Le verdict suit le pire des deux " +
            $"axes.{focus}";
    }
}
