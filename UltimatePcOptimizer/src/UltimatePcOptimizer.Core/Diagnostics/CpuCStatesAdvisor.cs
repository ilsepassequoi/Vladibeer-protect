using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les états de repos du processeur (C-States, réglage BIOS/UEFI).</summary>
public enum CpuCStatesVerdict
{
    /// <summary>Activés, aucun pic mesuré : état par défaut sain.</summary>
    EnabledHealthyDefault,
    /// <summary>Activés et des pics de latence observés : expérience ciblée possible.</summary>
    EnabledSpikesConsiderExperiment,
    /// <summary>Désactivés sans raison mesurée : reconsidérer la réactivation.</summary>
    DisabledReconsiderReenable,
    /// <summary>Désactivés et des pics avaient été observés : compromis informé raisonnable.</summary>
    DisabledKeptReasonable
}

/// <summary>Bilan des C-States + conseil guidé.</summary>
public sealed record CpuCStatesAdvice(
    CpuCStatesVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT, sans dogme, sur les C-STATES du processeur (états de repos en BIOS/UEFI), d'après leur
/// activation et l'observation ou non de pics de latence, selon le scénario (spec fiche 19 — CPU/BIOS + règle
/// de vérité fiche 00). Anti-overhype d'un quasi-mythe (« désactiver les C-States pour plus de FPS »).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Les C-States laissent les cœurs inactifs descendre en basse consommation ; les réveiller ajoute une
/// latence minime qui peut, RAREMENT, se voir comme des micro-pics dans des usages très sensibles.</item>
/// <item>Les désactiver supprime cette latence de réveil mais coûte de la consommation et de la chaleur ; pour
/// la quasi-totalité des joueurs le bénéfice est négligeable et non mesurable.</item>
/// <item>Ce n'est PAS un levier de cadence : laissés par défaut (activés), ils conviennent à presque tout le
/// monde. On ne les désactive qu'en EXPÉRIENCE CIBLÉE si des pics sont réellement mesurés.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; le sujet est une latence de réveil rare, pas la
/// cadence. Changement suggéré seulement pour tenter l'expérience quand des pics sont observés, ou pour
/// réactiver des C-States coupés sans raison mesurée. Distinct de <see cref="CoreParkingAdvisor"/> (parking de
/// cœurs côté OS) : ici c'est un réglage BIOS. L'application ne modifie PAS le BIOS ; guidé et réversible.</para>
/// </summary>
public static class CpuCStatesAdvisor
{
    private const string Guidance =
        " Réglage BIOS/UEFI guidé, réversible ; l'application ne modifie rien. Le sujet est une latence de " +
        "réveil rare, pas la cadence : aucune promesse de FPS.";

    public static CpuCStatesAdvice Advise(bool cStatesEnabled, bool latencySpikesObserved, UsageScenario scenario)
    {
        if (cStatesEnabled)
        {
            if (!latencySpikesObserved)
            {
                return new CpuCStatesAdvice(CpuCStatesVerdict.EnabledHealthyDefault, false, scenario,
                    "C-States activés et aucun pic de latence observé : c'est l'état par défaut sain. Ils " +
                    "économisent consommation et chaleur, et leur coût en latence est négligeable pour la " +
                    "quasi-totalité des usages. Rien a changer." + Guidance);
            }

            string competitiveNote = scenario is UsageScenario.Competitive or UsageScenario.Mixed
                ? " En contexte compétitif, c'est le seul cas où l'essai se justifie vraiment."
                : string.Empty;

            return new CpuCStatesAdvice(CpuCStatesVerdict.EnabledSpikesConsiderExperiment, true, scenario,
                "C-States activés ET des pics de latence observés : vous POUVEZ, en expérience ciblée, " +
                "désactiver les C-States (ou limiter au C1) pour tester si la latence de réveil en est la " +
                "cause. Réactivez si le gain n'est pas mesurable — les couper coûte consommation et chaleur." +
                competitiveNote + Guidance);
        }

        // C-States désactivés
        if (!latencySpikesObserved)
        {
            return new CpuCStatesAdvice(CpuCStatesVerdict.DisabledReconsiderReenable, true, scenario,
                "C-States désactivés sans pic mesuré pour le justifier : reconsidérez la réactivation. Elle " +
                "récupère l'efficacité (consommation, chaleur) et le bénéfice de latence de les couper est " +
                "négligeable pour la plupart des usages." + Guidance);
        }

        return new CpuCStatesAdvice(CpuCStatesVerdict.DisabledKeptReasonable, false, scenario,
            "C-States désactivés et des pics avaient été observés : si les couper a mesurablement supprimé " +
            "les pics, les laisser désactivés est un compromis informé raisonnable (vous acceptez le coût en " +
            "consommation et chaleur)." + Guidance);
    }
}
