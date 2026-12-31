using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Propriété avancée d'une carte réseau pouvant influer sur la latence (spec fiches 82/83).</summary>
public enum AdapterPropertyKind
{
    /// <summary>Energy Efficient Ethernet (802.3az) : met le lien en veille basse conso entre les trames.</summary>
    EnergyEfficientEthernet,
    /// <summary>Green Ethernet : réduit l'alimentation du lien selon la longueur du câble / l'inactivité.</summary>
    GreenEthernet,
    /// <summary>Selective Suspend : met en veille une carte réseau USB inactive.</summary>
    SelectiveSuspend,
    /// <summary>Interrupt Moderation : regroupe les interruptions (compromis latence ↔ charge CPU).</summary>
    InterruptModeration,
    /// <summary>Flow Control (802.3x) : pause matérielle en cas de congestion (compromis).</summary>
    FlowControl
}

/// <summary>Action conseillée pour une propriété de carte réseau.</summary>
public enum AdapterTuningAction
{
    /// <summary>Désactiver : gain net de latence/gigue, sans contrepartie réelle sur un poste fixe sur secteur.</summary>
    TurnOff,
    /// <summary>Laisser tel quel : soit déjà optimal, soit un vrai compromis à ne pas basculer à l'aveugle.</summary>
    LeaveAsIs
}

/// <summary>État courant d'une propriété avancée (tel que rapporté par Windows).</summary>
public sealed record AdapterPropertyState(AdapterPropertyKind Kind, bool Enabled);

/// <summary>Conseil pour une propriété. <see cref="Note"/> est prêt à afficher.</summary>
public sealed record AdapterTuningItem(AdapterPropertyKind Kind, AdapterTuningAction Action, string Note);

/// <summary>Résultat de <see cref="NetworkAdapterTuningAdvisor.Advise"/>.</summary>
public sealed record AdapterTuningAdvice(IReadOnlyList<AdapterTuningItem> Items, string Summary);

/// <summary>
/// Conseille PUREMENT le réglage des propriétés avancées d'une carte réseau pour le jeu compétitif /
/// le streaming (fiches 82/83). Complète <see cref="NetworkLinkAdvisor"/> (santé du lien physique),
/// <see cref="NagleAdvisor"/> (pile TCP) et <see cref="WifiLinkAdvisor"/> (qualité du signal).
///
/// <para><b>Honnêteté (fiche 00) :</b> on ne recommande de désactiver QUE les fonctions d'économie
/// d'énergie qui endorment ou ralentissent le lien (Energy Efficient Ethernet, Green Ethernet,
/// Selective Suspend) — gain net de latence/gigue au réveil, sans contrepartie réelle sur un poste
/// fixe sur secteur, et réversible. Les vrais compromis (Interrupt Moderation, Flow Control) sont
/// laissés TELS QUELS avec une note honnête : les basculer à l'aveugle peut augmenter la charge CPU
/// ou dégrader le comportement en congestion. Aucun effet garanti sur les FPS en jeu : c'est de la
/// latence/gigue. Guidé : l'application ne modifie pas la carte réseau ; la lecture et l'application
/// réelles sont des étapes Windows 🔲.</para>
/// </summary>
public static class NetworkAdapterTuningAdvisor
{
    private static bool IsPowerSaving(AdapterPropertyKind k) =>
        k is AdapterPropertyKind.EnergyEfficientEthernet
          or AdapterPropertyKind.GreenEthernet
          or AdapterPropertyKind.SelectiveSuspend;

    private static bool IsDemanding(UsageScenario s) =>
        s is UsageScenario.Competitive or UsageScenario.Streaming or UsageScenario.Mixed;

    private static string DisplayName(AdapterPropertyKind k) => k switch
    {
        AdapterPropertyKind.EnergyEfficientEthernet => "Energy Efficient Ethernet (802.3az)",
        AdapterPropertyKind.GreenEthernet => "Green Ethernet",
        AdapterPropertyKind.SelectiveSuspend => "Selective Suspend",
        AdapterPropertyKind.InterruptModeration => "Interrupt Moderation",
        _ => "Flow Control (802.3x)",
    };

    public static AdapterTuningAdvice Advise(IReadOnlyList<AdapterPropertyState> current, UsageScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(current);

        var items = new List<AdapterTuningItem>(current.Count);
        int turnOff = 0;

        foreach (var state in current)
        {
            string name = DisplayName(state.Kind);
            AdapterTuningAction action;
            string note;

            if (IsPowerSaving(state.Kind))
            {
                if (!state.Enabled)
                {
                    action = AdapterTuningAction.LeaveAsIs;
                    note = $"« {name} » est déjà désactivé : rien à faire.";
                }
                else if (IsDemanding(scenario))
                {
                    action = AdapterTuningAction.TurnOff;
                    turnOff++;
                    note = $"« {name} » peut endormir ou ralentir le lien et ajouter une micro-latence / de la " +
                           "gigue au réveil. Le désactiver est sans risque sur un poste fixe sur secteur et " +
                           "réversible (propriété avancée de la carte réseau).";
                }
                else
                {
                    action = AdapterTuningAction.LeaveAsIs;
                    note = $"« {name} » est activé ; hors usage compétitif / streaming, le gain à le désactiver " +
                           "est négligeable — optionnel.";
                }
            }
            else // compromis réel : ne pas basculer à l'aveugle
            {
                action = AdapterTuningAction.LeaveAsIs;
                note = state.Kind == AdapterPropertyKind.InterruptModeration
                    ? $"« {name} » est un vrai compromis : le désactiver peut réduire la latence mais augmente " +
                      "nettement la charge CPU (interruptions). À laisser par défaut sauf test mesuré."
                    : $"« {name} » est un vrai compromis : utile contre la perte de trames en congestion, mais " +
                      "peut ajouter de la latence sous charge. À laisser par défaut sauf test mesuré.";
            }

            items.Add(new AdapterTuningItem(state.Kind, action, note));
        }

        string summary = turnOff > 0
            ? $"{turnOff} réglage(s) d'économie d'énergie de la carte réseau gagneraient à être désactivés pour " +
              "réduire la latence et la gigue (aucun effet garanti sur les FPS en jeu). Les autres propriétés " +
              "sont de vrais compromis, laissées telles quelles."
            : "Aucun réglage d'économie d'énergie de la carte réseau à changer. Les propriétés présentant un " +
              "vrai compromis sont laissées telles quelles (pas de bascule à l'aveugle).";

        return new AdapterTuningAdvice(items, summary);
    }
}
