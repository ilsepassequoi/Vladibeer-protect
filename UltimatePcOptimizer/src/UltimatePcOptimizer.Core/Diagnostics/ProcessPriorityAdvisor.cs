namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de priorité processus qu'un utilisateur pourrait vouloir forcer pour un jeu.</summary>
public enum ProcessPriorityChoice
{
    /// <summary>Priorité normale (valeur par défaut gérée par Windows).</summary>
    Normal,

    /// <summary>Au-dessus de la normale.</summary>
    AboveNormal,

    /// <summary>Haute.</summary>
    High,

    /// <summary>Temps réel (la plus agressive).</summary>
    Realtime
}

/// <summary>Verdict du conseiller de priorité processus.</summary>
public enum ProcessPriorityVerdict
{
    /// <summary>Choix recommandé.</summary>
    Recommended,

    /// <summary>Acceptable mais généralement inutile.</summary>
    Optional,

    /// <summary>Déconseillé.</summary>
    Discouraged,

    /// <summary>Fortement déconseillé (risque de saccades ou de gel).</summary>
    StronglyDiscouraged
}

/// <summary>
/// Conseiller <b>anti-placebo</b> sur la priorité processus d'un jeu (règle de vérité, fiche 00).
/// « Mettre le jeu en priorité Haute / Temps réel pour gagner des FPS » est un tweak très répandu
/// et largement un mythe : Windows donne déjà la priorité à l'application de premier plan. Forcer
/// « Temps réel » peut au contraire priver l'audio, l'entrée et le système, et provoquer des
/// saccades voire des gels. Ce conseiller pousse donc à laisser la priorité normale.
///
/// <para>Logique pure (ne lit ni ne change aucun processus). Un éventuel réglage resterait
/// <b>guidé</b> et de toute façon non persistant entre les redémarrages ; l'application ne force
/// pas la priorité d'un processus. Honnête : aucune promesse de FPS.</para>
/// </summary>
public static class ProcessPriorityAdvisor
{
    /// <summary>Conseille sur un choix de priorité <paramref name="choice"/>.</summary>
    public static ProcessPriorityAdvice Advise(ProcessPriorityChoice choice)
    {
        (ProcessPriorityVerdict verdict, string advice) = choice switch
        {
            ProcessPriorityChoice.Realtime => (
                ProcessPriorityVerdict.StronglyDiscouraged,
                "Priorité « Temps réel » fortement déconseillée : elle peut priver l'audio, la souris/clavier " +
                "et les services système de temps processeur, et provoquer des saccades, des coupures de son " +
                "voire un gel. Elle n'apporte pas de FPS. Revenez à la priorité normale."),

            ProcessPriorityChoice.High => (
                ProcessPriorityVerdict.Discouraged,
                "Priorité « Haute » déconseillée en général : Windows donne déjà la priorité au jeu au premier " +
                "plan, et la forcer peut priver les tâches d'arrière-plan sans gain de FPS fiable. Laissez " +
                "plutôt la priorité normale."),

            ProcessPriorityChoice.AboveNormal => (
                ProcessPriorityVerdict.Optional,
                "Priorité « Au-dessus de la normale » : effet marginal et généralement inutile, car le jeu de " +
                "premier plan est déjà favorisé. Sans risque notable, mais sans gain de FPS attendu."),

            _ => (
                ProcessPriorityVerdict.Recommended,
                "Priorité normale : c'est le réglage recommandé. Windows priorise déjà l'application de premier " +
                "plan ; laisser la priorité normale évite de perturber le reste du système, sans perdre de FPS.")
        };

        bool changeDiscouraged = verdict is ProcessPriorityVerdict.Discouraged or ProcessPriorityVerdict.StronglyDiscouraged;
        return new ProcessPriorityAdvice(verdict, choice, changeDiscouraged, advice);
    }
}

/// <summary>Résultat de <see cref="ProcessPriorityAdvisor.Advise"/>.</summary>
/// <param name="Verdict">Recommended / Optional / Discouraged / StronglyDiscouraged.</param>
/// <param name="Choice">Le choix de priorité évalué.</param>
/// <param name="ChangeDiscouraged">Vrai quand ce choix est (fortement) déconseillé.</param>
/// <param name="Advice">Explication honnête, guidée, destinée à l'utilisateur.</param>
public sealed record ProcessPriorityAdvice(
    ProcessPriorityVerdict Verdict,
    ProcessPriorityChoice Choice,
    bool ChangeDiscouraged,
    string Advice);
