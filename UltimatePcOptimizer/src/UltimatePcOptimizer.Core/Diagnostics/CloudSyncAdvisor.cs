namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la synchronisation cloud en arrière-plan pendant le jeu.</summary>
public enum CloudSyncVerdict
{
    /// <summary>Aucun client de synchronisation actif : rien à faire.</summary>
    NoSyncClientNothingToDo,
    /// <summary>Client actif + gros transferts probables + compétition/streaming : mettre en pause le temps de la session.</summary>
    PauseDuringPlay,
    /// <summary>Client actif sans gros transfert attendu, en compétition/streaming : pause facultative par précaution.</summary>
    OptionalPauseLightSync,
    /// <summary>Client actif en usage détendu : laisser, c'est utile ; ne couper que sur gêne constatée.</summary>
    RunningFineCasual
}

/// <summary>Bilan de la synchronisation cloud + conseil guidé.</summary>
public sealed record CloudSyncAdvice(
    CloudSyncVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur les clients de SYNCHRONISATION CLOUD (OneDrive, Dropbox, Google Drive…) qui
/// tournent en arrière-plan, selon qu'un client soit actif, que de gros transferts soient probables et que la
/// session soit compétitive/streaming (spec fiche 85 — saturation de ligne/activité de fond + règle de vérité
/// fiche 00).
///
/// <para>Position honnête : la synchronisation cloud travaille en arrière-plan (analyse de fichiers, envois)
/// et consomme des E/S disque, un peu de CPU et surtout de la bande passante MONTANTE. Pendant le jeu, cela
/// peut provoquer des à-coups disque et, si un gros envoi sature le lien montant, de la latence et de la
/// gigue (bufferbloat). Le bon geste est de METTRE EN PAUSE la synchro le temps d'une session compétitive ou
/// d'un stream (la plupart des clients ont « pause 2 h » ou une pause automatique en plein écran/jeu), puis de
/// la reprendre — surtout PAS de désinstaller, c'est utile hors jeu.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un levier d'ACTIVITÉ DE FOND (à-coups
/// disque et saturation du lien montant), pas un gain de cadence. Réversible et guidé (icône du client de
/// synchro) ; l'application ne met rien en pause elle-même. La latence sous charge se mesure et se traite
/// aussi côté routeur, voir <see cref="BufferbloatGrader"/> et <see cref="SqmShaperAdvisor"/>.</para>
/// </summary>
public static class CloudSyncAdvisor
{
    private const string Guidance =
        " Réversible et guidé (icône du client de synchronisation) ; l'application ne met rien en pause " +
        "elle-même. Levier d'activité de fond (E/S disque, lien montant), pas de cadence : aucune promesse de " +
        "FPS.";

    public static CloudSyncAdvice Advise(
        bool syncClientRunning, bool largeOrActiveTransfersLikely, bool competitiveOrStreaming)
    {
        if (!syncClientRunning)
        {
            return new CloudSyncAdvice(CloudSyncVerdict.NoSyncClientNothingToDo, false,
                "Aucun client de synchronisation cloud actif détecté : rien à faire de ce côté." + Guidance);
        }

        if (competitiveOrStreaming && largeOrActiveTransfersLikely)
        {
            return new CloudSyncAdvice(CloudSyncVerdict.PauseDuringPlay, true,
                "Un client de synchronisation cloud est actif et de gros transferts sont probables : en " +
                "compétition ou en stream, cela peut causer des à-coups disque et saturer votre lien montant " +
                "(latence et gigue). Mettez la synchro en pause le temps de la session, puis reprenez-la. Ne " +
                "la désinstallez pas — elle reste utile hors jeu." + Guidance);
        }

        if (competitiveOrStreaming)
        {
            return new CloudSyncAdvice(CloudSyncVerdict.OptionalPauseLightSync, false,
                "Un client de synchronisation cloud tourne, mais sans gros transfert attendu : une synchro " +
                "légère est généralement sans conséquence. Mettre la synchro en pause pendant une partie " +
                "classée ou un stream reste une précaution sûre si vous constatez des à-coups. Facultatif." +
                Guidance);
        }

        return new CloudSyncAdvice(CloudSyncVerdict.RunningFineCasual, false,
            "Un client de synchronisation cloud tourne en usage détendu : laissez-le, la synchro de fond est " +
            "utile. Ne la mettez en pause que si vous remarquez des à-coups ou qu'un envoi sature votre " +
            "ligne." + Guidance);
    }
}
