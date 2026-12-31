namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>À quel point un événement Windows répertorié mérite l'attention.</summary>
public enum EventRelevance
{
    /// <summary>Signal potentiellement sérieux : vaut un coup d'œil, surtout s'il revient.</summary>
    WorthInvestigating,
    /// <summary>Normal / cantonné à une application : informatif, pas un problème système.</summary>
    Informational,
    /// <summary>Bruit connu (cosmétique, très fréquent) : généralement sans conséquence.</summary>
    KnownNoise,
    /// <summary>Non répertorié : aucun contexte en langage clair disponible.</summary>
    Unknown
}

/// <summary>Contexte en langage clair pour un couple (source, identifiant) d'événement.</summary>
public sealed record EventInterpretation(bool Recognized, EventRelevance Relevance, string Note);

/// <summary>
/// Donne PUREMENT un contexte en langage clair à un événement Windows répertorié (spec fiche 27 —
/// journaux système) : <see cref="EventLogAnalyzer"/> regroupe les erreurs par (source + identifiant)
/// mais ne dit pas à l'utilisateur ce qu'elles signifient ni lesquelles méritent l'attention. Ce
/// catalogue, volontairement PETIT et limité à des identifiants Windows canoniques et bien documentés,
/// y ajoute une note et une pertinence.
///
/// <para><b>Honnêteté (fiche 00) :</b> c'est un CONTEXTE, pas un diagnostic — les notes disent « peut
/// indiquer », « à surveiller », jamais « votre disque est mort » ni une cause certaine ; ne promet
/// aucun correctif ni aucun FPS ; distingue explicitement le bruit connu (ex. DCOM 10016) d'un vrai
/// drapeau rouge. Un événement non répertorié est honnêtement rendu « non répertorié » plutôt
/// qu'interprété au doigt mouillé.</para>
/// </summary>
public static class KnownEventInterpreter
{
    private sealed record Entry(string[] Sources, int[] EventIds, EventRelevance Relevance, string Note);

    // Sources en minuscules ; on accepte les orthographes courtes et longues (ex. « kernel-power » et
    // « microsoft-windows-kernel-power ») par égalité, jamais par sous-chaîne (éviter les faux positifs
    // comme « disk » qui attraperait « diskdiagnostic »).
    private static readonly Entry[] Catalog =
    {
        new(new[] { "disk" }, new[] { 7, 11, 51, 153 }, EventRelevance.WorthInvestigating,
            "Erreur d'E/S disque signalée par Windows (périphérique, contrôleur ou opération de " +
            "pagination). Récurrente → vérifier le câble/port SATA et l'état SMART du disque."),

        new(new[] { "ntfs" }, new[] { 55 }, EventRelevance.WorthInvestigating,
            "Incohérence de structure NTFS détectée. Lancer « chkdsk » et vérifier l'état du disque."),

        new(new[] { "microsoft-windows-kernel-power", "kernel-power" }, new[] { 41 },
            EventRelevance.WorthInvestigating,
            "Arrêt inattendu : le système n'a pas été éteint proprement (coupure, plantage ou surchauffe). " +
            "Récurrent → examiner alimentation, température et pilotes."),

        new(new[] { "microsoft-windows-whea-logger", "whea-logger" }, new[] { 1, 17, 18, 19 },
            EventRelevance.WorthInvestigating,
            "Erreur matérielle signalée (WHEA). Récurrente → surveiller RAM, CPU, PCIe et la température."),

        new(new[] { "service control manager" }, new[] { 7000, 7009, 7011, 7043 },
            EventRelevance.WorthInvestigating,
            "Un service n'a pas démarré ou a expiré. Peut ralentir le démarrage ou désactiver une fonction ; " +
            "suivi guidé seulement."),

        new(new[] { "application error" }, new[] { 1000 }, EventRelevance.Informational,
            "Plantage d'un programme (crash applicatif). Concerne l'application nommée, pas forcément le système."),

        new(new[] { "application hang" }, new[] { 1002 }, EventRelevance.Informational,
            "Un programme a cessé de répondre. Concerne l'application, pas forcément le système."),

        new(new[] { "windows error reporting" }, new[] { 1001 }, EventRelevance.Informational,
            "Rapport d'erreur Windows, à la suite d'un plantage déjà signalé par ailleurs."),

        new(new[] { "microsoft-windows-dns-client", "dns client" }, new[] { 1014 },
            EventRelevance.Informational,
            "Expiration de résolution DNS pour un nom. Souvent transitoire ; si récurrent, voir le serveur DNS."),

        new(new[] { "microsoft-windows-distributedcom", "distributedcom", "dcom" }, new[] { 10016 },
            EventRelevance.KnownNoise,
            "Avertissement DCOM de permissions. Très courant et généralement cosmétique ; rarement un vrai " +
            "problème de performance ou de jeu."),

        new(new[] { "microsoft-windows-kernel-eventtracing", "kernel-eventtracing" }, new[] { 2, 3 },
            EventRelevance.KnownNoise,
            "Avertissement de session de traçage (ETW). Bruit fréquent, notamment au démarrage, sans impact " +
            "pratique."),
    };

    public static EventInterpretation Interpret(string source, int eventId)
    {
        ArgumentNullException.ThrowIfNull(source);
        var normalized = source.Trim().ToLowerInvariant();

        foreach (var entry in Catalog)
        {
            if (Array.IndexOf(entry.EventIds, eventId) < 0) continue;
            if (Array.IndexOf(entry.Sources, normalized) < 0) continue;
            return new EventInterpretation(true, entry.Relevance, entry.Note);
        }

        return new EventInterpretation(false, EventRelevance.Unknown,
            "Événement non répertorié : aucun contexte en langage clair disponible. Consulter la source et " +
            "l'identifiant dans la documentation Windows.");
    }

    /// <summary>Interprète directement un groupe produit par <see cref="EventLogAnalyzer"/>.</summary>
    public static EventInterpretation Interpret(EventLogIssueGroup group)
    {
        ArgumentNullException.ThrowIfNull(group);
        return Interpret(group.Source, group.EventId);
    }
}
