using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur les effets audio (« Améliorations du son ») du périphérique de sortie.</summary>
public enum AudioEnhancementsVerdict
{
    /// <summary>Effets déjà désactivés : signal non traité.</summary>
    DisabledUnprocessed,
    /// <summary>Effets actifs en compétition : désactivation à envisager (repères directionnels plus nets).</summary>
    EnabledCompetitiveConsiderOff,
    /// <summary>Effets actifs hors compétition : affaire de goût, rien d'imposé.</summary>
    EnabledOptionalPreference
}

/// <summary>Bilan des effets audio + conseil guidé.</summary>
public sealed record AudioEnhancementsAdvice(
    AudioEnhancementsVerdict Verdict,
    bool ChangeSuggested,
    UsageScenario Scenario,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur les EFFETS AUDIO de Windows (« Améliorations du son » / anciennement onglet
/// « Améliorations » : égalisation du volume, renforcement des basses, effets d'ambiance du pilote), d'après
/// qu'ils sont actifs et selon le scénario (spec fiche audio + règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Ces effets COLORENT le son et peuvent ajouter un peu de latence ; pour l'écoute compétitive (repères
/// directionnels, pas de semelles masqués), beaucoup préfèrent un signal NON TRAITÉ → désactivation à
/// envisager.</item>
/// <item>Hors compétition, c'est une affaire de GOÛT : les laisser ou non ne se juge pas, rien n'est
/// imposé.</item>
/// <item>Déjà désactivés → signal non traité, rien à faire.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ni de gain de performance ; le sujet est la
/// CLARTÉ/latence audio, pas la cadence. Le changement n'est suggéré qu'en compétition. Distinct de
/// <see cref="SpatialAudioAdvisor"/> (virtualisation spatiale HRTF), de <see cref="AudioExclusiveModeAdvisor"/>
/// (contournement du mixeur) et de <see cref="AudioSampleRateAdvisor"/> (format par défaut). Réglage guidé
/// (Paramètres &gt; Son &gt; périphérique, administrateur non requis, réversible) ; l'application ne modifie
/// rien.</para>
/// </summary>
public static class AudioEnhancementsAdvisor
{
    private const string Guidance =
        " Réglage guidé (Paramètres > Son > périphérique de sortie > Améliorations du son), réversible ; " +
        "l'application ne modifie rien. Le sujet est la clarté/latence audio, pas la cadence : aucune promesse " +
        "de FPS.";

    public static AudioEnhancementsAdvice Advise(bool enhancementsEnabled, UsageScenario scenario)
    {
        if (!enhancementsEnabled)
        {
            return new AudioEnhancementsAdvice(AudioEnhancementsVerdict.DisabledUnprocessed, false, scenario,
                "Les effets audio sont déjà désactivés : le signal est non traité, rien à faire." + Guidance);
        }

        if (scenario == UsageScenario.Competitive)
        {
            return new AudioEnhancementsAdvice(AudioEnhancementsVerdict.EnabledCompetitiveConsiderOff, true, scenario,
                "Des effets audio sont actifs (égalisation du volume, basses, ambiance). En compétition, les " +
                "désactiver rend les repères directionnels plus nets (signal non traité, pas de pas masqués) et " +
                "évite une petite latence de traitement — désactivation à envisager." + Guidance);
        }

        return new AudioEnhancementsAdvice(AudioEnhancementsVerdict.EnabledOptionalPreference, false, scenario,
            "Des effets audio sont actifs. Hors compétition, c'est une affaire de goût : les garder pour un " +
            "rendu plus riche ou les couper pour un son brut, à votre convenance. Rien n'est imposé." + Guidance);
    }
}
