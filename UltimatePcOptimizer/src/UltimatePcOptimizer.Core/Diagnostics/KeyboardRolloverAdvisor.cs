namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Capacité de gestion des appuis simultanés d'un clavier.</summary>
public enum KeyboardRolloverCapability
{
    /// <summary>N-key rollover : tous les appuis simultanés sont distingués.</summary>
    Nkro,
    /// <summary>6 touches simultanées (limite USB HID standard).</summary>
    SixKeyRollover,
    /// <summary>Rollover limité (membrane qui peut bloquer des combinaisons).</summary>
    Limited
}

/// <summary>Verdict sur la gestion des appuis simultanés (rollover / anti-ghosting).</summary>
public enum KeyboardRolloverVerdict
{
    /// <summary>NKRO actif : optimal.</summary>
    NkroEnabledOptimal,
    /// <summary>NKRO disponible mais désactivé : à activer.</summary>
    NkroAvailableButOffEnable,
    /// <summary>6 touches simultanées : adéquat pour le jeu.</summary>
    SixKroAdequate,
    /// <summary>Rollover limité, sans symptôme : à connaître, pas d'action.</summary>
    LimitedNoSymptomAware,
    /// <summary>Rollover limité + pertes d'appuis : limite matérielle, envisager un autre clavier.</summary>
    LimitedWithGhostingUpgrade
}

/// <summary>Bilan de rollover clavier + conseil guidé.</summary>
public sealed record KeyboardRolloverAdvice(
    KeyboardRolloverVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la gestion des APPUIS SIMULTANÉS du clavier (rollover / anti-ghosting), d'après la
/// capacité du clavier, l'activation éventuelle du mode anti-ghosting, et un symptôme de pertes d'appuis
/// observé (spec fiche 67 — périphériques d'entrée + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>C'est une question de CORRECTION D'ENTRÉE (des appuis qui ne sont pas enregistrés), PAS de cadence ni
/// de latence : un clavier qui « ghost » rate une touche quand plusieurs sont pressées (se déplacer en
/// diagonale + sauter + une compétence), ce qui est un défaut concret et non une préférence.</item>
/// <item>Le NKRO (N-key rollover), ou au moins 6 touches simultanées en USB (6KRO), couvre les combinaisons
/// de jeu courantes.</item>
/// <item>Certains claviers livrent le NKRO désactivé (bascule ou « mode jeu ») ; certains claviers membrane ne
/// peuvent pas le faire du tout — c'est alors une limite matérielle.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ni de latence — le sujet est que vos appuis
/// simultanés soient bien enregistrés. Le changement n'est suggéré que pour activer un NKRO disponible mais
/// éteint, ou, en cas de pertes d'appuis confirmées sur un clavier limité, envisager un autre clavier. Distinct
/// de <see cref="KeyboardPollingAdvisor"/> (taux de scrutation) et de <see cref="MouseInputAdvisor"/> (souris).
/// Réglage guidé (logiciel/mode jeu du clavier, ou choix matériel) ; l'application ne modifie rien.</para>
/// </summary>
public static class KeyboardRolloverAdvisor
{
    private const string Guidance =
        " Réglage guidé (logiciel ou « mode jeu » du clavier, sinon choix matériel), réversible ; l'application " +
        "ne modifie rien. Le sujet est la correction des appuis simultanés, pas la cadence ni la latence : " +
        "aucune promesse de FPS.";

    public static KeyboardRolloverAdvice Advise(
        KeyboardRolloverCapability capability, bool antiGhostingEnabled, bool ghostingObserved)
    {
        switch (capability)
        {
            case KeyboardRolloverCapability.Nkro:
                if (antiGhostingEnabled)
                {
                    return new KeyboardRolloverAdvice(KeyboardRolloverVerdict.NkroEnabledOptimal, false,
                        "Le clavier gère le N-key rollover et il est actif : tous vos appuis simultanés sont " +
                        "distingués. Optimal, rien a changer." + Guidance);
                }

                return new KeyboardRolloverAdvice(KeyboardRolloverVerdict.NkroAvailableButOffEnable, true,
                    "Le clavier gère le N-key rollover mais il semble désactivé (souvent une bascule ou un " +
                    "« mode jeu ») : activez-le pour que tous les appuis simultanés soient enregistrés." +
                    Guidance);

            case KeyboardRolloverCapability.SixKeyRollover:
                return new KeyboardRolloverAdvice(KeyboardRolloverVerdict.SixKroAdequate, false,
                    "Le clavier gère 6 touches simultanées (limite USB standard) : cela couvre les combinaisons " +
                    "de jeu habituelles (déplacement + modificateurs). Adéquat, rien a changer." + Guidance);

            case KeyboardRolloverCapability.Limited:
            default:
                if (ghostingObserved)
                {
                    return new KeyboardRolloverAdvice(KeyboardRolloverVerdict.LimitedWithGhostingUpgrade, true,
                        "Le clavier a un rollover limité et des pertes d'appuis sont observées (une touche ne " +
                        "répond pas quand plusieurs sont pressées) : c'est une limite MATÉRIELLE, pas un réglage. " +
                        "Un clavier avec NKRO ou 6KRO est le correctif." + Guidance);
                }

                return new KeyboardRolloverAdvice(KeyboardRolloverVerdict.LimitedNoSymptomAware, false,
                    "Le clavier a un rollover limité mais aucune perte d'appui n'est signalée : rien à faire. " +
                    "Gardez simplement à l'esprit que des combinaisons chargées pourraient manquer une touche ; " +
                    "n'agissez qu'en cas de symptôme." + Guidance);
        }
    }
}
