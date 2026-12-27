namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la fréquence d'affichage ACTUELLEMENT sélectionnée vs le maximum de la dalle.</summary>
public enum RefreshRateSelectionVerdict
{
    /// <summary>Valeurs invalides : impossible de juger.</summary>
    Unknown,
    /// <summary>Déjà réglée au maximum de la dalle : optimal.</summary>
    AtMaxOptimal,
    /// <summary>Réglée sous le maximum : à monter au maximum.</summary>
    BelowMaxRaiseIt,
    /// <summary>Sélection au-dessus du maximum annoncé : données incohérentes.</summary>
    SelectionAboveMaxInconsistent
}

/// <summary>Bilan de la fréquence d'affichage sélectionnée + conseil guidé.</summary>
public sealed record RefreshRateSelectionAdvice(
    RefreshRateSelectionVerdict Verdict,
    bool ChangeSuggested,
    int PanelMaxHz,
    int SelectedHz,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la fréquence d'affichage ACTUELLEMENT SÉLECTIONNÉE par rapport au MAXIMUM de la dalle,
/// d'après deux valeurs en Hz (spec fiche 23 — écrans et fréquence réelle vs max + règle de vérité fiche 00).
/// Répond au cas très courant : un écran à haute fréquence resté réglé à 60 Hz par Windows ou un câble/port.
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Régler la dalle sous sa fréquence maximale laisse de la fluidité de mouvement « sur la table » sans
/// aucune contrepartie : le réglage lui-même ne coûte rien, on monte simplement l'affichage à son maximum
/// (Paramètres d'affichage avancés).</item>
/// <item>Ce N'EST PAS un levier de cadence : la fréquence d'affichage est le nombre de rafraîchissements par
/// seconde de l'écran ; elle fixe le PLAFOND de fluidité perçue et d'images visibles, mais la monter n'augmente
/// pas le nombre d'images que le GPU produit (il faut aussi que le GPU en rende assez pour en profiter).</item>
/// <item>Cause fréquente : Windows ou un câble/port HDMI qui retombe à 60 Hz sur un écran à haute fréquence.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de nombre d'images — il s'agit de la fréquence
/// d'affichage, pas de la cadence rendue. Le changement n'est suggéré que si l'affichage est réglé SOUS son
/// maximum. Distinct de <see cref="RefreshRateAdvisor"/> (adéquation du MAXIMUM de la dalle au scénario, une
/// caractéristique matérielle) et de <see cref="AdaptiveSyncAdvisor"/> / <see cref="VSyncAdvisor"/>. Réglage
/// guidé (Paramètres &gt; Affichage &gt; Affichage avancé &gt; Fréquence de rafraîchissement) ; l'application ne
/// modifie rien.</para>
/// </summary>
public static class RefreshRateSelectionAdvisor
{
    /// <summary>Écart en Hz en deçà duquel sélection et maximum sont considérés égaux (arrondis 59/60).</summary>
    public const int EqualityToleranceHz = 1;

    private const string Guidance =
        " Réglage guidé (Paramètres > Affichage > Affichage avancé > Fréquence de rafraîchissement), réversible ; " +
        "l'application ne modifie rien. Il s'agit de la fréquence d'affichage, pas de la cadence rendue : aucune " +
        "promesse de nombre d'images.";

    public static RefreshRateSelectionAdvice Advise(int panelMaxHz, int selectedHz)
    {
        if (panelMaxHz <= 0 || selectedHz <= 0)
        {
            return new RefreshRateSelectionAdvice(RefreshRateSelectionVerdict.Unknown, false, panelMaxHz, selectedHz,
                "Fréquence maximale de la dalle ou fréquence sélectionnée inconnue : impossible de juger sans ces " +
                "valeurs. Aucune conclusion affichée plutôt qu'une supposition." + Guidance);
        }

        if (selectedHz - panelMaxHz > EqualityToleranceHz)
        {
            return new RefreshRateSelectionAdvice(RefreshRateSelectionVerdict.SelectionAboveMaxInconsistent, false,
                panelMaxHz, selectedHz,
                "La fréquence sélectionnée dépasse le maximum annoncé de la dalle : les valeurs sont incohérentes " +
                "(une dalle ne s'affiche pas au-dessus de son maximum). Vérifiez la détection avant d'agir." +
                Guidance);
        }

        if (panelMaxHz - selectedHz > EqualityToleranceHz)
        {
            return new RefreshRateSelectionAdvice(RefreshRateSelectionVerdict.BelowMaxRaiseIt, true,
                panelMaxHz, selectedHz,
                $"L'affichage est réglé à {selectedHz} Hz alors que la dalle peut monter à {panelMaxHz} Hz : " +
                "montez-le à son maximum dans les paramètres d'affichage avancés. C'est gratuit et plus fluide ; " +
                "cause fréquente : Windows ou un câble/port HDMI resté à 60 Hz." + Guidance);
        }

        return new RefreshRateSelectionAdvice(RefreshRateSelectionVerdict.AtMaxOptimal, false,
            panelMaxHz, selectedHz,
            $"L'affichage est déjà réglé au maximum de la dalle ({selectedHz} Hz) : rien a changer de ce côté." +
            Guidance);
    }
}
