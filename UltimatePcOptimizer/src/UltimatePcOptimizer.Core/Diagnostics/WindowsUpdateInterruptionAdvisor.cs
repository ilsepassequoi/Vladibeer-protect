using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Conseil sur l'interruption par un redémarrage de Windows Update.</summary>
public enum UpdateInterruptionVerdict
{
    /// <summary>Heures d'activité configurées : interruption déjà évitée.</summary>
    Protected,
    /// <summary>Configurer les heures d'activité (jeu/stream).</summary>
    ConfigureActiveHours,
    /// <summary>Comportement par défaut raisonnable en usage général.</summary>
    DefaultAcceptable
}

/// <summary>Bilan de l'interruption Windows Update + conseil guidé.</summary>
public sealed record WindowsUpdateInterruptionAdvice(
    UpdateInterruptionVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le risque qu'un redémarrage de Windows Update interrompe une partie ou un direct,
/// et sur les parades SANS toucher à la sécurité : régler les « heures d'activité » et, avant un gros
/// événement, suspendre temporairement les mises à jour (spec fiche 34 / expérience de jeu Windows).
///
/// <para><b>Honnêteté (fiche 00) :</b> le sujet est l'INTERRUPTION (un redémarrage inopiné), PAS la
/// performance — aucune promesse de FPS. Point de sécurité ferme et répété : on ne DÉSACTIVE JAMAIS Windows
/// Update ni son service (la machine resterait sans correctifs) ; on utilise seulement les réglages prévus,
/// guidés et réversibles. L'application ne modifie rien ; elle guide vers Paramètres > Windows Update.</para>
/// </summary>
public static class WindowsUpdateInterruptionAdvisor
{
    private const string NeverDisable =
        " NE désactivez PAS Windows Update ni son service : la machine resterait sans correctifs de sécurité.";

    public static WindowsUpdateInterruptionAdvice Advise(bool activeHoursConfigured, UsageScenario scenario)
    {
        if (activeHoursConfigured)
        {
            return new WindowsUpdateInterruptionAdvice(UpdateInterruptionVerdict.Protected, false,
                "Des heures d'activité sont configurées : Windows évite de redémarrer automatiquement pendant vos " +
                "plages d'usage. C'est la bonne protection contre une interruption en pleine partie ; rien à " +
                "changer." + NeverDisable);
        }

        if (scenario == UsageScenario.Competitive || scenario == UsageScenario.Streaming || scenario == UsageScenario.Mixed)
        {
            return new WindowsUpdateInterruptionAdvice(UpdateInterruptionVerdict.ConfigureActiveHours, true,
                "Aucune heure d'activité configurée : un redémarrage de Windows Update peut survenir en pleine " +
                "partie ou en plein direct. Réglez les « heures d'activité » (Paramètres > Windows Update > " +
                "Options avancées) sur vos plages de jeu/stream ; avant un gros événement, vous pouvez aussi " +
                "« suspendre les mises à jour » quelques jours." + NeverDisable + " Guidé et réversible ; cela " +
                "évite une interruption, sans rien promettre sur les FPS.");
        }

        return new WindowsUpdateInterruptionAdvice(UpdateInterruptionVerdict.DefaultAcceptable, false,
            "Pas d'heures d'activité configurées. En usage général, le comportement par défaut de Windows Update " +
            "est raisonnable ; si un redémarrage vous a déjà interrompu, réglez les « heures d'activité »." +
            NeverDisable + " Simple préférence.");
    }
}
