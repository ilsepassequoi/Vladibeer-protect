namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur une stratégie QoS/DSCP côté PC (priorité du trafic de jeu).</summary>
public enum QosDscpVerdict
{
    /// <summary>Non configurée, pas de congestion montante : rien à faire.</summary>
    NotConfiguredFineNoCongestion,
    /// <summary>Non configurée, congestion montante : le levier est le routeur (SQM).</summary>
    NotConfiguredCongestedUseRouter,
    /// <summary>Configurée, routeur respectant le DSCP, congestion : peut réellement aider.</summary>
    ConfiguredEffective,
    /// <summary>Configurée, routeur respectant le DSCP, pas de congestion : sans effet notable maintenant.</summary>
    ConfiguredHonoredButNoCongestion,
    /// <summary>Configurée mais routeur qui ignore le DSCP : placebo.</summary>
    ConfiguredButRouterIgnoresPlacebo
}

/// <summary>Bilan d'une stratégie QoS/DSCP + conseil guidé.</summary>
public sealed record QosDscpAdvice(
    QosDscpVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, en anti-placebo, sur une stratégie QoS/DSCP CÔTÉ PC censée « prioriser le trafic de
/// jeu », d'après la présence d'une stratégie, le fait que le routeur respecte le marquage DSCP et l'existence
/// d'une congestion montante (spec fiche 85 — réseau + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Un marquage DSCP posé sur le PC n'aide QUE si (a) votre lien montant est réellement CONGESTIONNÉ ET
/// (b) votre ROUTEUR est configuré pour respecter ces marques — ce que la plupart des box grand public ne font
/// pas, et que l'internet public efface presque toujours.</item>
/// <item>Sans congestion, prioriser ne change rien : il n'y a aucune file d'attente à réordonner.</item>
/// <item>Le vrai levier contre la latence sous charge (bufferbloat) est la gestion de file côté ROUTEUR (SQM),
/// pas un marquage côté PC — voir <see cref="SqmShaperAdvisor"/> et <see cref="BufferbloatGrader"/>.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; il s'agit de latence/priorité de trafic, pas de
/// cadence. Le changement n'est suggéré que pour lever le placebo (stratégie posée alors que le routeur ignore
/// le DSCP). Distinct de <see cref="NagleAdvisor"/> (regroupement TCP) et de
/// <see cref="NetworkThrottlingIndexAdvisor"/>. Réglage guidé (stratégie QoS Windows et configuration du
/// routeur) ; l'application ne modifie rien.</para>
/// </summary>
public static class QosDscpAdvisor
{
    private const string Guidance =
        " Réglage guidé (stratégie QoS de Windows et configuration du routeur), réversible ; l'application ne " +
        "modifie rien. Il s'agit de latence/priorité de trafic, pas de cadence : aucune promesse de FPS.";

    private const string RouterLever =
        " Le vrai levier contre la latence sous charge est la gestion de file côté routeur (SQM), pas un " +
        "marquage côté PC.";

    public static QosDscpAdvice Advise(bool pcQosPolicyConfigured, bool routerHonorsDscp, bool upstreamCongested)
    {
        if (!pcQosPolicyConfigured)
        {
            if (upstreamCongested)
            {
                return new QosDscpAdvice(QosDscpVerdict.NotConfiguredCongestedUseRouter, false,
                    "Aucune stratégie QoS/DSCP côté PC, mais une congestion montante est présente." + RouterLever +
                    " Inutile de poser un marquage sur le PC si le routeur ne le respecte pas." + Guidance);
            }

            return new QosDscpAdvice(QosDscpVerdict.NotConfiguredFineNoCongestion, false,
                "Aucune stratégie QoS/DSCP côté PC et pas de congestion montante : rien à faire — sans file " +
                "d'attente saturée, prioriser ne change rien." + Guidance);
        }

        if (!routerHonorsDscp)
        {
            return new QosDscpAdvice(QosDscpVerdict.ConfiguredButRouterIgnoresPlacebo, true,
                "Stratégie QoS/DSCP posée sur le PC, mais le routeur ignore (ou efface) le marquage DSCP — comme " +
                "l'internet public : elle ne fait donc rien, c'est un placebo. Retirez-la ou traitez le sujet au " +
                "bon endroit." + RouterLever + Guidance);
        }

        if (upstreamCongested)
        {
            return new QosDscpAdvice(QosDscpVerdict.ConfiguredEffective, false,
                "Stratégie QoS/DSCP posée et routeur qui respecte le marquage, avec une congestion montante : " +
                "elle peut réellement aider à prioriser le trafic de jeu dans la file. Réglage cohérent, rien a " +
                "changer." + Guidance);
        }

        return new QosDscpAdvice(QosDscpVerdict.ConfiguredHonoredButNoCongestion, false,
            "Stratégie QoS/DSCP posée et routeur qui respecte le marquage, mais pas de congestion montante " +
            "actuellement : sans file saturée à réordonner, l'effet est nul pour l'instant. Sans danger ; utile " +
            "seulement quand le lien sature." + Guidance);
    }
}
