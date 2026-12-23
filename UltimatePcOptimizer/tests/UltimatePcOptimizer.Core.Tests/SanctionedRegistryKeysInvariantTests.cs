using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

/// <summary>
/// Invariant de sécurité (fiches 09/10) : CHAQUE cible de registre que le catalogue émet doit tomber
/// dans la liste blanche <see cref="SanctionedRegistryKeys"/>, vérifiée par <see cref="RegistryWriteTargetPolicy"/>.
/// Rend la garde opérationnelle : une future règle qui viserait une clé non prévue casse l'invariant.
/// </summary>
public class SanctionedRegistryKeysInvariantTests
{
    // Les constantes de cible réellement déclarées par les règles (source de vérité, pas une copie).
    public static TheoryData<string> DeclaredRegistryTargets() => new()
    {
        TuningKeys.GameModeTarget,
        TuningKeys.GameDvrTarget,
        TuningKeys.VisualFxTarget,
        TuningKeys.BackgroundAppsTarget,
        TuningKeys.AdvertisingIdTarget,
        TuningKeys.AppLaunchTrackingTarget,
        TuningKeys.HagsTarget,
        // Convention « clé|nom_de_valeur » : le nom de valeur est un chemin d'exécutable.
        GameProfileRule.LayersKey + @"|C:\Jeux\Exemple\jeu.exe",
    };

    [Theory]
    [MemberData(nameof(DeclaredRegistryTargets))]
    public void Every_declared_registry_target_is_sanctioned(string target)
    {
        var decision = RegistryWriteTargetPolicy.Evaluate(target, SanctionedRegistryKeys.All);
        Assert.True(decision.IsSafe,
            $"Cible de registre non sanctionnée : « {target} » → {decision.Verdict}. " +
            "Revoir SanctionedRegistryKeys en conscience plutôt que d'élargir à l'aveugle.");
    }

    [Fact]
    public void The_sanctioned_list_has_no_duplicates()
    {
        var all = SanctionedRegistryKeys.All;
        Assert.Equal(all.Count, all.Distinct(System.StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Each_sanctioned_key_is_itself_a_valid_confinement_prefix()
    {
        // Une clé sanctionnée doit pouvoir servir de préfixe (ruche connue + au moins une sous-clé) :
        // sinon RegistryWriteTargetPolicy lèverait au moment de l'évaluation.
        foreach (var key in SanctionedRegistryKeys.All)
        {
            var d = RegistryWriteTargetPolicy.Evaluate(key, new[] { key });
            Assert.True(d.IsSafe); // une clé est « dans » elle-même
        }
    }

    [Fact]
    public void A_key_just_outside_a_sanctioned_subtree_is_refused()
    {
        // Un frère du GameConfigStore ne doit pas passer.
        var d = RegistryWriteTargetPolicy.Evaluate(
            @"HKCU\System\GameConfigStoreOther\X", SanctionedRegistryKeys.All);
        Assert.Equal(RegistryWriteVerdict.OutsideAllowedKeys, d.Verdict);
    }

    [Fact]
    public void Any_registry_change_the_catalog_produces_is_sanctioned()
    {
        // Balayage du vrai catalogue : toute recommandation à changement de registre doit viser une
        // clé sanctionnée. Tient même si l'inventaire par défaut n'en déclenche aucune, et attrape
        // toute future règle qui en produirait une hors périmètre.
        var engine = new RuleEngine(RuleCatalog.Default());
        foreach (var scenario in new[]
        {
            UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
        })
        {
            var eval = engine.Evaluate(new RuleContext(Build.Inventory(), scenario));
            foreach (var rec in eval.Recommendations)
            {
                if (rec.Change is { Kind: ChangeKind.RegistryValue } change)
                {
                    var d = RegistryWriteTargetPolicy.Evaluate(change.Target, SanctionedRegistryKeys.All);
                    Assert.True(d.IsSafe,
                        $"Règle {rec.RuleId} vise une clé non sanctionnée : « {change.Target} » → {d.Verdict}.");
                }
            }
        }
    }
}
