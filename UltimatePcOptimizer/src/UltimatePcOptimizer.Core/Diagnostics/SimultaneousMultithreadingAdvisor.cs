namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le SMT / Hyper-Threading (deux threads par cœur physique).</summary>
public enum SmtVerdict
{
    /// <summary>SMT activé (défaut) : à laisser.</summary>
    EnabledDefaultHealthy,
    /// <summary>SMT désactivé pour « gagner des images » : quasi-mythe, réactivation conseillée.</summary>
    DisabledReconsiderReenable
}

/// <summary>Bilan du SMT / Hyper-Threading + conseil guidé.</summary>
public sealed record SmtAdvice(
    SmtVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon anti-placebo, sur le SMT (AMD) / Hyper-Threading (Intel) — qui laisse chaque
/// cœur physique exécuter DEUX threads — d'après qu'il est activé ou non (spec fiche 19 — CPU + règle de vérité
/// fiche 00). Débunke le mythe « désactiver le SMT/HT pour gagner des images ».
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Les jeux modernes exploitent beaucoup de threads, et le streaming/encodage encore plus : le SMT/HT
/// AIDE ces charges. Le désactiver réduit le plus souvent les performances multi-thread, sans gain de
/// cadence.</item>
/// <item>Les exceptions (quelques vieux titres, un bug d'ordonnancement précis) existent mais ne sont PAS le
/// cas par défaut : on ne désactive pas le SMT « par précaution ».</item>
/// <item>Activé = le bon état ; désactivé sans raison documentée = réactivation conseillée.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est le débit multi-thread et la
/// régularité, pas un nombre d'images garanti. Le changement n'est suggéré que lorsque le SMT est désactivé.
/// Distinct de <see cref="CpuCoreAdvisor"/> (adéquation du nombre de cœurs, qui ne fait que SIGNALER l'état du
/// SMT) et de <see cref="CpuAffinityAdvisor"/> (affinité par processus). Réglage guidé (BIOS/UEFI, réversible) ;
/// l'application ne touche pas au BIOS. Entrée booléenne toujours valide.</para>
/// </summary>
public static class SimultaneousMultithreadingAdvisor
{
    private const string Guidance =
        " Réglage guidé (BIOS/UEFI : SMT / Hyper-Threading), réversible ; l'application ne touche pas au BIOS. " +
        "Le sujet est le débit multi-thread et la régularité, pas un nombre d'images garanti : aucune promesse " +
        "de FPS.";

    public static SmtAdvice Advise(bool smtEnabled)
    {
        if (smtEnabled)
        {
            return new SmtAdvice(SmtVerdict.EnabledDefaultHealthy, false,
                "Le SMT / Hyper-Threading est activé (le défaut) : c'est le bon état. Les jeux modernes et " +
                "surtout le streaming/encodage exploitent ces threads supplémentaires — rien à changer." +
                Guidance);
        }

        return new SmtAdvice(SmtVerdict.DisabledReconsiderReenable, true,
            "Le SMT / Hyper-Threading est désactivé. Si c'était pour « gagner des images », c'est un " +
            "quasi-mythe : le désactiver réduit le plus souvent les performances multi-thread (jeux modernes, " +
            "streaming/encodage) sans gain de cadence. Réactivez-le, sauf raison de dépannage documentée " +
            "(vieux titre ou bug d'ordonnancement précis)." + Guidance);
    }
}
