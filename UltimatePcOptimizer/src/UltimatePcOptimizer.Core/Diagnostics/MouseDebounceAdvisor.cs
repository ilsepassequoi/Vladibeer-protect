namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le temps d'anti-rebond (debounce) des clics de la souris.</summary>
public enum MouseDebounceVerdict
{
    /// <summary>Pas de chatter, pas de chasse à la latence : le réglage par défaut convient.</summary>
    DefaultFine,
    /// <summary>Switches sains et recherche de la latence de clic minimale : abaisser prudemment.</summary>
    LowerForLatencyIfHealthy,
    /// <summary>Double-clics parasites (chatter) : remonter en dépannage, vrai correctif = switches.</summary>
    RaiseOrReplaceForChatter
}

/// <summary>Bilan du temps d'anti-rebond + conseil guidé.</summary>
public sealed record MouseDebounceAdvice(
    MouseDebounceVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le symptôme, sur le TEMPS D'ANTI-REBOND (debounce) des clics de la souris —
/// le filtre temporel qui rejette le « chatter » d'un switch (un seul clic physique enregistré comme deux) —
/// d'après la présence de double-clics parasites et la recherche d'une latence de clic minimale (spec fiche 67
/// — entrées/périphériques + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Abaisser le debounce réduit MARGINALEMENT la latence de clic, mais augmente le risque de chatter
/// (double-clics involontaires), surtout sur des switches usés.</item>
/// <item>Le remonter corrige le chatter au prix d'un chouïa de latence — c'est un DÉPANNAGE : le vrai
/// correctif d'un switch qui « chatter » est de le remplacer ou de faire jouer la garantie (RMA).</item>
/// <item>Le réglage par défaut convient à la grande majorité ; on ne le « chasse » pas sans besoin.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — le debounce touche la latence/fiabilité du
/// clic, pas la cadence. Guidé et réversible (logiciel de la souris) ; l'application ne modifie rien.
/// Distinct de <see cref="MouseInputAdvisor"/> (fréquence d'interrogation / polling), qui est un autre axe.</para>
/// </summary>
public static class MouseDebounceAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (logiciel de la souris) ; l'application ne modifie rien. Le debounce " +
        "touche la latence et la fiabilité du clic, pas la cadence : aucune promesse de FPS.";

    public static MouseDebounceAdvice Advise(bool doubleClickChatterObserved, bool wantsLowestClickLatency)
    {
        if (doubleClickChatterObserved)
        {
            return new MouseDebounceAdvice(MouseDebounceVerdict.RaiseOrReplaceForChatter, true,
                "Double-clics parasites (chatter) : remontez le temps d'anti-rebond pour les faire cesser — " +
                "mais c'est un dépannage. Le vrai correctif d'un switch qui chatter est de le remplacer ou de " +
                "faire jouer la garantie (RMA). N'abaissez pas le debounce tant que le chatter est présent." +
                Guidance);
        }

        if (wantsLowestClickLatency)
        {
            return new MouseDebounceAdvice(MouseDebounceVerdict.LowerForLatencyIfHealthy, true,
                "Switches sains (aucun chatter) et recherche de la latence de clic minimale : vous pouvez " +
                "abaisser prudemment le temps d'anti-rebond pour un gain marginal de latence. Revenez en " +
                "arrière au moindre double-clic involontaire." + Guidance);
        }

        return new MouseDebounceAdvice(MouseDebounceVerdict.DefaultFine, false,
            "Pas de chatter et pas de besoin particulier de latence de clic minimale : le réglage " +
            "d'anti-rebond par défaut convient. Ne le « chassez » pas sans symptôme." + Guidance);
    }
}
