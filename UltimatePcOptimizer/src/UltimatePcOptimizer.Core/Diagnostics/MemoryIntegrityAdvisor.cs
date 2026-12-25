using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'Intégrité de la mémoire (HVCI / Core Isolation, sécurité basée sur la virtualisation).</summary>
public enum MemoryIntegrityVerdict
{
    /// <summary>Plateforme ne prenant pas en charge la VBS : réglage indisponible.</summary>
    NotSupported,
    /// <summary>Intégrité de la mémoire activée : à garder par défaut (sécurité), compromis à mesurer avant tout arbitrage.</summary>
    EnabledSecurityFirst,
    /// <summary>Intégrité de la mémoire désactivée : envisager de l'activer (gain de sécurité, coût souvent faible).</summary>
    DisabledConsiderEnabling
}

/// <summary>Bilan de l'Intégrité de la mémoire + conseil guidé.</summary>
public sealed record MemoryIntegrityAdvice(
    MemoryIntegrityVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'Intégrité de la mémoire (Core Isolation / HVCI, sécurité basée sur la
/// virtualisation — VBS) selon qu'elle est prise en charge, activée, et selon le scénario (spec fiche
/// sécurité 102 + règle de vérité fiche 00). C'est un VRAI compromis : la VBS protège le noyau contre des
/// logiciels malveillants de bas niveau, mais sur certaines machines (surtout anciennes) elle a un coût
/// processeur mesurable, parfois visible sur les creux de débit d'images (1% low) dans les jeux limités par
/// le CPU.
///
/// <para><b>Honnêteté (fiche 00) :</b> l'application ne pousse JAMAIS à désactiver une protection de
/// sécurité par principe. Elle rappelle le compromis des deux côtés, sans promettre aucun gain chiffré (pas
/// de FPS) : désactiver la VBS n'« ajoute pas de FPS » — au mieux cela retire un surcoût, à MESURER, au prix
/// d'une protection noyau réduite, ce que l'utilisateur doit accepter en connaissance de cause. Quand elle
/// est désactivée, le conseil va dans le sens SÛR (l'activer), jamais l'inverse. L'application ne modifie
/// pas le réglage : elle oriente, de façon guidée et réversible, vers Sécurité Windows → Sécurité de
/// l'appareil → Isolation du cœur → Intégrité de la mémoire. Plateforme non compatible → verdict dédié.</para>
/// </summary>
public static class MemoryIntegrityAdvisor
{
    private const string Guidance =
        " Réglage guidé : Sécurité Windows → Sécurité de l'appareil → Isolation du cœur → Intégrité de la " +
        "mémoire (un redémarrage est requis ; des pilotes anciens peuvent devoir être mis à jour). " +
        "L'application ne modifie rien. Aucune promesse de FPS.";

    public static MemoryIntegrityAdvice Advise(bool platformSupportsVbs, bool memoryIntegrityEnabled, UsageScenario scenario)
    {
        if (!platformSupportsVbs)
        {
            return new MemoryIntegrityAdvice(MemoryIntegrityVerdict.NotSupported, false,
                "Votre plateforme n'est pas détectée comme compatible avec la sécurité basée sur la " +
                "virtualisation (VBS) : l'Intégrité de la mémoire est indisponible. Rien à régler. " +
                "Aucune promesse de FPS.");
        }

        if (memoryIntegrityEnabled)
        {
            string note = scenario is UsageScenario.Competitive
                ? " En compétition, certains la désactivent pour grappiller sur les creux de débit d'images : " +
                  "ne le faites que si VOUS mesurez une vraie régression sur VOTRE machine ET que vous acceptez " +
                  "sciemment la protection noyau réduite — ce n'est pas une case « perf » à cocher les yeux fermés."
                : " Sur un processeur récent, le coût est généralement faible ; gardez-la activée sauf raison " +
                  "précise et mesurée.";
            return new MemoryIntegrityAdvice(MemoryIntegrityVerdict.EnabledSecurityFirst, false,
                "L'Intégrité de la mémoire est activée : c'est une protection du noyau contre des logiciels " +
                "malveillants de bas niveau. Elle peut avoir un coût processeur mesurable sur certaines machines, " +
                "mais la désactiver n'ajoute pas de FPS — au mieux cela retire ce surcoût, à mesurer, au prix " +
                "d'une sécurité moindre." + note + Guidance);
        }

        return new MemoryIntegrityAdvice(MemoryIntegrityVerdict.DisabledConsiderEnabling, true,
            "L'Intégrité de la mémoire est désactivée. L'activer renforce la protection du noyau contre des " +
            "logiciels malveillants de bas niveau ; sur un processeur récent, le coût de performance est " +
            "généralement négligeable (des pilotes anciens peuvent toutefois la bloquer tant qu'ils ne sont pas " +
            "mis à jour). C'est le sens recommandé pour la sécurité ; le choix final vous revient, et " +
            "l'application ne changera rien d'elle-même." + Guidance);
    }
}
