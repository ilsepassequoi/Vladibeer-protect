namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la valeur de vitesse du pointeur Windows (<c>MouseSensitivity</c>, 1 à 20).</summary>
public enum PointerSpeedVerdict
{
    /// <summary>Position médiane (10) : 1:1, aucun rééchantillonnage — réglage idéal.</summary>
    OneToOne,
    /// <summary>En dessous de la médiane (1 à 9) : Windows divise les mouvements (comptes perdus).</summary>
    BelowDividing,
    /// <summary>Au-dessus de la médiane (11 à 20) : Windows multiplie les mouvements (pixels sautés).</summary>
    AboveMultiplying,
    /// <summary>Valeur hors plage (&lt; 1 ou &gt; 20) : anormale.</summary>
    OutOfRange
}

/// <summary>Bilan de la vitesse du pointeur + conseil guidé.</summary>
public sealed record PointerSpeedAdvice(
    PointerSpeedVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la vitesse du pointeur Windows — la valeur <c>MouseSensitivity</c> (HKCU\Control
/// Panel\Mouse, de 1 à 20, où 10 correspond au curseur en position médiane) — spec fiche 65/compl. (souris)
/// + règle de vérité fiche 00. Seule la position médiane (10) est en 1:1 : Windows transmet alors les
/// mouvements de la souris sans les rééchelonner.
///
/// <para>Point honnête, distinct de <c>PointerPrecisionAdvisor</c> (qui traite l'accélération « améliorer la
/// précision du pointeur ») :
/// <list type="bullet">
/// <item>En dessous de la médiane, Windows DIVISE les comptes de la souris : des mouvements sont perdus, le
/// curseur devient moins précis.</item>
/// <item>Au-dessus de la médiane, Windows MULTIPLIE les comptes : des pixels sont sautés, la précision et la
/// constance se dégradent.</item>
/// <item>La position médiane (1:1) est le bon point de départ ; la sensibilité se règle ENSUITE dans le jeu,
/// idéalement en entrée brute (« raw input »), qui contourne de toute façon ce curseur pour la visée en jeu
/// (mais pas pour le bureau et les menus).</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de précision et de constance du
/// curseur, pas d'images par seconde. Réglage utilisateur (HKCU, pas d'administrateur), guidé et réversible
/// via les paramètres de la souris ; l'application ne le modifie pas. Une valeur hors plage (&lt; 1 ou &gt; 20)
/// est signalée comme anormale plutôt qu'interprétée.</para>
/// </summary>
public static class PointerSpeedAdvisor
{
    /// <summary>Valeur <c>MouseSensitivity</c> correspondant au 1:1 (curseur médian).</summary>
    public const int OneToOneValue = 10;

    /// <summary>Valeur minimale valide de <c>MouseSensitivity</c>.</summary>
    public const int MinValue = 1;

    /// <summary>Valeur maximale valide de <c>MouseSensitivity</c>.</summary>
    public const int MaxValue = 20;

    private const string Guidance =
        " Réglage utilisateur (HKCU Control Panel\\Mouse\\MouseSensitivity, ou Paramètres > Souris), sans " +
        "administrateur ; l'application ne le modifie pas, elle oriente. Aucune promesse de FPS.";

    public static PointerSpeedAdvice Advise(int mouseSensitivity)
    {
        if (mouseSensitivity < MinValue || mouseSensitivity > MaxValue)
        {
            return new PointerSpeedAdvice(PointerSpeedVerdict.OutOfRange, true,
                $"La vitesse du pointeur (MouseSensitivity = {mouseSensitivity}) est hors de la plage attendue " +
                $"({MinValue} à {MaxValue}) : c'est anormal. Ramenez-la à la position médiane (10 = 1:1)." +
                Guidance);
        }

        if (mouseSensitivity == OneToOneValue)
        {
            return new PointerSpeedAdvice(PointerSpeedVerdict.OneToOne, false,
                "La vitesse du pointeur est à la position médiane (10 = 1:1) : Windows transmet les mouvements " +
                "sans les rééchelonner. C'est le bon point de départ pour une visée précise ; réglez ensuite la " +
                "sensibilité DANS le jeu, idéalement en entrée brute (« raw input »)." + Guidance);
        }

        if (mouseSensitivity < OneToOneValue)
        {
            return new PointerSpeedAdvice(PointerSpeedVerdict.BelowDividing, true,
                $"La vitesse du pointeur ({mouseSensitivity}) est en dessous de la médiane : Windows DIVISE les " +
                "mouvements de la souris et des comptes sont perdus, ce qui réduit la précision sur le bureau et " +
                "dans les jeux sans entrée brute. Remettez la position médiane (10 = 1:1), puis réglez la " +
                "sensibilité en jeu." + Guidance);
        }

        return new PointerSpeedAdvice(PointerSpeedVerdict.AboveMultiplying, true,
            $"La vitesse du pointeur ({mouseSensitivity}) est au-dessus de la médiane : Windows MULTIPLIE les " +
            "mouvements et saute des pixels, ce qui dégrade la précision et la constance. Remettez la position " +
            "médiane (10 = 1:1), puis réglez la sensibilité en jeu (entrée brute de préférence)." + Guidance);
    }
}
