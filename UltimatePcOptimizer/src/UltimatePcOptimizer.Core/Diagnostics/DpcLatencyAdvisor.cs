namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de latence DPC (temps réel noyau).</summary>
public enum DpcLatencyVerdict
{
    /// <summary>Basse : traitement temps réel non perturbé.</summary>
    Good,
    /// <summary>Correcte : sous le seuil de gêne audio.</summary>
    Acceptable,
    /// <summary>Élevée : craquements audio / micro-saccades possibles.</summary>
    Elevated,
    /// <summary>Problématique : coupures audio probables, un pilote monopolise le CPU.</summary>
    Problematic,
    /// <summary>Mesure indisponible ou invalide.</summary>
    Unknown
}

/// <summary>Bilan de latence DPC + sa mesure.</summary>
public sealed record DpcLatencyAdvice(
    DpcLatencyVerdict Verdict,
    double MaxLatencyMicroseconds,
    string Advice);

/// <summary>
/// Interprète PUREMENT la latence DPC (Deferred Procedure Call) MAXIMALE observée, en microsecondes
/// (style LatencyMon), un diagnostic classique pour le jeu compétitif et le streaming (spec fiche 27 /
/// latence système). Une latence DPC haute signifie qu'un PILOTE garde le processeur trop longtemps et
/// perturbe le traitement temps réel — d'où des craquements audio et des micro-saccades.
///
/// <para><b>Honnêteté (fiche 00) :</b> le problème est une affaire de PILOTES et de traitement temps réel,
/// PAS de nombre de FPS — l'avis le dit explicitement et n'en promet aucun. L'application ne touche à aucun
/// pilote : elle oriente seulement vers un diagnostic (ex. LatencyMon) et des pistes guidées
/// (mise à jour / retour arrière d'un pilote, économie d'énergie de la carte réseau). Seuils documentés ;
/// mesure ≤ 0 ou non finie → inconnu, jamais un faux « bon ».</para>
/// </summary>
public static class DpcLatencyAdvisor
{
    /// <summary>En dessous : latence basse (bon).</summary>
    public const double GoodBelowUs = 500.0;
    /// <summary>En dessous : latence correcte.</summary>
    public const double AcceptableBelowUs = 1000.0;
    /// <summary>En dessous : latence élevée ; au-delà, problématique.</summary>
    public const double ElevatedBelowUs = 2000.0;

    public static DpcLatencyAdvice Assess(double maxDpcLatencyMicroseconds)
    {
        if (maxDpcLatencyMicroseconds <= 0
            || double.IsNaN(maxDpcLatencyMicroseconds)
            || double.IsInfinity(maxDpcLatencyMicroseconds))
        {
            return new DpcLatencyAdvice(DpcLatencyVerdict.Unknown, maxDpcLatencyMicroseconds,
                "Mesure de latence DPC indisponible ou invalide (attendue > 0 µs) : impossible de juger.");
        }

        var us = maxDpcLatencyMicroseconds;
        var verdict =
            us < GoodBelowUs ? DpcLatencyVerdict.Good
            : us < AcceptableBelowUs ? DpcLatencyVerdict.Acceptable
            : us < ElevatedBelowUs ? DpcLatencyVerdict.Elevated
            : DpcLatencyVerdict.Problematic;

        return new DpcLatencyAdvice(verdict, us, Advice(verdict, us));
    }

    private static string Advice(DpcLatencyVerdict verdict, double us) => verdict switch
    {
        DpcLatencyVerdict.Good =>
            $"Latence DPC maximale basse (~{us:0} µs) : le traitement temps réel (audio, entrée) n'est pas " +
            "perturbé par les pilotes. Rien à faire.",
        DpcLatencyVerdict.Acceptable =>
            $"Latence DPC correcte (~{us:0} µs) : sous le seuil de gêne audio. À surveiller si des craquements " +
            "apparaissent sous charge.",
        DpcLatencyVerdict.Elevated =>
            $"Latence DPC élevée (~{us:0} µs) : des craquements audio et des micro-saccades peuvent apparaître. " +
            "Causes fréquentes : pilote de carte réseau/Wi-Fi, pilote GPU, pilote de stockage, ou gestion " +
            "d'alimentation agressive. Piste : identifier le pilote en cause (ex. LatencyMon), le mettre à jour " +
            "ou revenir en arrière, désactiver l'économie d'énergie de la carte réseau. Ce n'est pas une " +
            "question de FPS.",
        _ =>
            $"Latence DPC problématique (~{us:0} µs) : forte probabilité de coupures audio et d'à-coups temps " +
            "réel — un pilote monopolise le processeur trop longtemps. À diagnostiquer en priorité (ex. " +
            "LatencyMon), puis mettre à jour ou remplacer le pilote en cause ; l'application ne modifie aucun " +
            "pilote. Ce n'est pas un problème de FPS."
    };
}
