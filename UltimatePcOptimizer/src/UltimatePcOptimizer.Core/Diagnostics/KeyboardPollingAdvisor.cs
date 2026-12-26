namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le taux de scrutation (polling) du clavier.</summary>
public enum KeyboardPollingVerdict
{
    /// <summary>Taux lisible ≤ 0 : inconnu, aucun conseil.</summary>
    Unknown,
    /// <summary>Taux bas (≤ 125 Hz) : petite amélioration possible vers 500–1000 Hz.</summary>
    Low,
    /// <summary>Taux standard (125–1000 Hz) : bon, rien à poursuivre.</summary>
    Standard,
    /// <summary>Taux très élevé (&gt; 1000 Hz) : bénéfice négligeable pour un clavier (anti-surcote).</summary>
    VeryHighOverhype
}

/// <summary>Bilan du taux de scrutation clavier + conseil guidé.</summary>
public sealed record KeyboardPollingAdvice(
    KeyboardPollingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon anti-surcote, sur le TAUX DE SCRUTATION (polling) du clavier, d'après la
/// valeur en Hz (spec fiche 23/compl. — périphériques d'entrée + règle de vérité fiche 00). Distinct de
/// <see cref="MouseInputAdvisor"/> (souris) : la grande différence est que les événements CLAVIER sont
/// DISCRETS et épars (appuis/relâchers), là où la souris produit un flux continu de déplacements — donc le
/// taux de scrutation compte ENCORE MOINS pour un clavier.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Un taux bas (≤ 125 Hz) ajoute un peu de latence ; passer à 500–1000 Hz est une amélioration légère
/// et peu coûteuse, mais l'effet sur un clavier reste modeste.</item>
/// <item>Entre 250 et 1000 Hz, c'est déjà bon : rien à poursuivre.</item>
/// <item>Au-delà de 1000 Hz (4000/8000 Hz), le bénéfice réel pour un clavier est négligeable et cela ajoute
/// de la charge d'interruptions CPU : 1000 Hz suffit largement — ne surpayez pas un clavier « 8000 Hz » en
/// attendant un gain.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; cadré en LATENCE d'entrée, jamais en cadence.
/// Le changement n'est suggéré que pour un taux bas. Réglage guidé (logiciel/firmware du clavier) ;
/// l'application ne modifie rien. Un taux ≤ 0 est déclaré inconnu, jamais deviné.</para>
/// </summary>
public static class KeyboardPollingAdvisor
{
    /// <summary>Au-dessous (inclus), le taux est jugé bas.</summary>
    public const int LowThresholdHz = 125;
    /// <summary>Au-dessus, le taux est jugé « très élevé » (anti-surcote).</summary>
    public const int StandardCeilingHz = 1000;

    private const string Guidance =
        " Réglage guidé (logiciel/firmware du clavier) ; l'application ne modifie rien. Le sujet est la latence " +
        "d'entrée, pas la cadence : aucune promesse de FPS.";

    public static KeyboardPollingAdvice Advise(int pollingHz)
    {
        if (pollingHz <= 0)
        {
            return new KeyboardPollingAdvice(KeyboardPollingVerdict.Unknown, false,
                "Taux de scrutation du clavier inconnu (valeur illisible) : aucun conseil fiable sans mesure." +
                Guidance);
        }

        if (pollingHz <= LowThresholdHz)
        {
            return new KeyboardPollingAdvice(KeyboardPollingVerdict.Low, true,
                $"Taux de scrutation bas ({pollingHz} Hz) : passer à 500–1000 Hz réduit un peu la latence des " +
                "appuis. L'amélioration est légère et peu coûteuse ; sur un clavier, l'effet reste modeste " +
                "(les appuis sont des événements discrets, pas un flux continu comme la souris)." + Guidance);
        }

        if (pollingHz <= StandardCeilingHz)
        {
            return new KeyboardPollingAdvice(KeyboardPollingVerdict.Standard, false,
                $"Taux de scrutation correct ({pollingHz} Hz) : c'est déjà bon pour un clavier, rien à " +
                "poursuivre." + Guidance);
        }

        return new KeyboardPollingAdvice(KeyboardPollingVerdict.VeryHighOverhype, false,
            $"Taux de scrutation très élevé ({pollingHz} Hz) : pour un CLAVIER, le bénéfice réel au-delà de " +
            "1000 Hz est négligeable (les appuis sont discrets), et cela ajoute de la charge d'interruptions " +
            "CPU. 1000 Hz suffit largement — inutile de surpayer un clavier « 8000 Hz » en attendant un gain." +
            Guidance);
    }
}
