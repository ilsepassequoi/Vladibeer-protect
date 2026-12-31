namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Goulot dominant qui fait perdre des images à un direct.</summary>
public enum StreamHealthBottleneck
{
    /// <summary>Aucune perte notable.</summary>
    Healthy,
    /// <summary>Pertes réseau : la ligne ne soutient pas le débit.</summary>
    Network,
    /// <summary>Retard d'encodage : l'encodeur ne suit pas.</summary>
    Encoding,
    /// <summary>Retard de rendu : le GPU est saturé.</summary>
    Rendering,
    /// <summary>Plusieurs goulots simultanés.</summary>
    Multiple,
    /// <summary>Pas assez de données pour juger.</summary>
    Undetermined
}

/// <summary>Gravité indicative.</summary>
public enum StreamHealthSeverity { None, Info, Warning, Serious }

/// <summary>
/// Statistiques d'images d'un direct, telles qu'OBS les expose. Trois causes de perte DISTINCTES :
/// réseau (images abandonnées faute de débit montant), encodage (images sautées car l'encodeur est en
/// retard), rendu (images manquées car le GPU ne compose pas assez vite — jeu + OBS se disputent le GPU).
/// </summary>
public sealed record StreamFrameStats(
    long TotalFrames,
    long RenderLaggedFrames,
    long EncodeLaggedFrames,
    long NetworkDroppedFrames);

/// <summary>Diagnostic de santé du flux + conseil guidé.</summary>
public sealed record StreamHealthAssessment(
    StreamHealthBottleneck Bottleneck,
    StreamHealthSeverity Severity,
    double RenderLaggedPercent,
    double EncodeLaggedPercent,
    double NetworkDroppedPercent,
    string Guidance);

/// <summary>
/// Diagnostique PUREMENT la santé d'un direct à partir des compteurs d'images d'OBS (spec section H,
/// streaming) : isole le goulot DOMINANT parmi réseau / encodage / rendu, car chacun se corrige
/// différemment — confondre « images perdues » (réseau) et « images sautées » (encodage/GPU) envoie le
/// streamer régler le mauvais paramètre.
///
/// <para><b>Honnêteté (fiche 00) :</b> concerne la qualité du DIRECT (images perdues/retardées à la
/// diffusion), jamais les FPS en jeu ; ne touche à rien (réglages faits dans OBS / le jeu / le réseau) ;
/// sans données suffisantes conclut « indéterminé » plutôt qu'un faux « sain ». Seuils documentés :
/// une catégorie est signalée dès 1 % d'images perdues (gênant en direct), sérieuse à partir de 5 %.</para>
/// </summary>
public static class StreamHealthAdvisor
{
    private const double FlagThresholdPercent = 1.0;
    private const double SeriousThresholdPercent = 5.0;

    public static StreamHealthAssessment Assess(StreamFrameStats stats)
    {
        ArgumentNullException.ThrowIfNull(stats);

        if (stats.TotalFrames <= 0)
            return new StreamHealthAssessment(StreamHealthBottleneck.Undetermined, StreamHealthSeverity.Info,
                0, 0, 0,
                "Pas assez de données (flux non démarré ou trop court) pour juger la santé du flux.");

        var render = Percent(stats.RenderLaggedFrames, stats.TotalFrames);
        var encode = Percent(stats.EncodeLaggedFrames, stats.TotalFrames);
        var network = Percent(stats.NetworkDroppedFrames, stats.TotalFrames);

        var flagged = 0;
        if (render >= FlagThresholdPercent) flagged++;
        if (encode >= FlagThresholdPercent) flagged++;
        if (network >= FlagThresholdPercent) flagged++;

        StreamHealthBottleneck bottleneck;
        string guidance;

        if (flagged == 0)
        {
            bottleneck = StreamHealthBottleneck.Healthy;
            guidance = "Flux sain : images rendues, encodées et transmises sans perte notable.";
        }
        else if (flagged > 1)
        {
            bottleneck = StreamHealthBottleneck.Multiple;
            guidance = "Plusieurs goulots simultanés (réseau, encodage et/ou rendu). Traiter d'abord le " +
                "plus sévère d'après les pourcentages par catégorie. Réglages faits dans OBS / le jeu / le réseau.";
        }
        else if (network >= FlagThresholdPercent)
        {
            bottleneck = StreamHealthBottleneck.Network;
            guidance = "Pertes réseau : la connexion ne soutient pas le débit. Étape guidée : baisser le " +
                "débit binaire dans OBS, privilégier l'Ethernet, vérifier le débit montant disponible. " +
                "Réglages faits dans OBS / le réseau.";
        }
        else if (encode >= FlagThresholdPercent)
        {
            bottleneck = StreamHealthBottleneck.Encoding;
            guidance = "Retard d'encodage : l'encodeur ne suit pas. Étape guidée : utiliser un encodeur " +
                "matériel (NVENC / AMF / QSV) ou un préréglage plus rapide, ou baisser la résolution / le " +
                "nombre d'images par seconde de sortie. Réglages faits dans OBS.";
        }
        else
        {
            bottleneck = StreamHealthBottleneck.Rendering;
            guidance = "Retard de rendu : le GPU est saturé (le jeu et OBS se disputent le GPU). Étape " +
                "guidée : baisser la qualité graphique du jeu, limiter la cadence du jeu, ou décharger " +
                "l'encodage sur un encodeur matériel. Réglages faits dans le jeu / OBS.";
        }

        var severity = bottleneck switch
        {
            StreamHealthBottleneck.Healthy => StreamHealthSeverity.None,
            _ => Max(render, encode, network) >= SeriousThresholdPercent
                ? StreamHealthSeverity.Serious
                : StreamHealthSeverity.Warning
        };

        return new StreamHealthAssessment(bottleneck, severity, render, encode, network, guidance);
    }

    private static double Percent(long part, long total)
    {
        if (part <= 0) return 0;
        return Math.Round((double)part / total * 100.0, 2);
    }

    private static double Max(double a, double b, double c) => Math.Max(a, Math.Max(b, c));
}
