using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Action que l'application doit proposer à l'utilisateur pour une mise à jour.</summary>
public enum UpdatePlanAction
{
    /// <summary>Rien à faire (à jour, ou build plus récent que le manifeste).</summary>
    None,

    /// <summary>Une mise à jour est disponible ; elle est proposée, jamais imposée.</summary>
    OfferOptional,

    /// <summary>La version installée n'est plus supportée : mise à jour requise.</summary>
    RequireUpdate,

    /// <summary>Le manifeste est invalide : on ne propose aucune mise à jour (sécurité).</summary>
    BlockedInvalidManifest
}

/// <summary>
/// Orchestration honnête de la décision de mise à jour (spec fiche 17, chaîne de confiance). Elle
/// applique la règle « valider avant de faire confiance » : le manifeste est d'abord validé
/// (<see cref="ReleaseManifestValidator"/>) ; s'il est incohérent, <b>aucune</b> mise à jour n'est
/// proposée, même si une version plus récente y figure. Sinon, la décision de version
/// (<see cref="UpdateChecker"/>) détermine s'il faut proposer (optionnel) ou exiger la mise à jour.
///
/// <para>Logique pure qui compose des briques déjà testées ; elle ne télécharge rien. Les étapes
/// suivantes (téléchargement, vérification d'intégrité SHA-256, vérification de signature
/// Authenticode côté Windows 🔲, installation) restent soumises à la confirmation de l'utilisateur —
/// l'application ne se met jamais à jour toute seule.</para>
/// </summary>
public static class UpdatePlanner
{
    /// <summary>Construit le plan de mise à jour à partir de la version installée et d'un manifeste.</summary>
    public static UpdatePlan Plan(AppVersion current, ReleaseManifest manifest)
    {
        if (current is null) throw new ArgumentNullException(nameof(current));
        if (manifest is null) throw new ArgumentNullException(nameof(manifest));

        var manifestValidation = ReleaseManifestValidator.Validate(manifest);
        var decision = UpdateChecker.Decide(current, manifest);

        // Valider avant de faire confiance : un manifeste invalide bloque tout.
        if (!manifestValidation.IsValid)
        {
            return new UpdatePlan(
                UpdatePlanAction.BlockedInvalidManifest,
                decision,
                manifestValidation,
                "Manifeste de mise à jour invalide ou incohérent : aucune mise à jour n'est proposée " +
                "tant qu'il n'est pas corrigé. Rien n'est téléchargé.");
        }

        UpdatePlanAction action = decision.Status switch
        {
            UpdateStatus.MandatoryUpdate => UpdatePlanAction.RequireUpdate,
            UpdateStatus.UpdateAvailable => UpdatePlanAction.OfferOptional,
            _ => UpdatePlanAction.None
        };

        string summary = action switch
        {
            UpdatePlanAction.RequireUpdate =>
                decision.Summary + " Étapes à la confirmation : téléchargement, vérification de " +
                "l'intégrité SHA-256, vérification de la signature, puis installation.",
            UpdatePlanAction.OfferOptional =>
                decision.Summary + " À la confirmation : téléchargement, vérification de l'intégrité " +
                "SHA-256, vérification de la signature, puis installation.",
            _ => decision.Summary
        };

        return new UpdatePlan(action, decision, manifestValidation, summary);
    }
}

/// <summary>Résultat de <see cref="UpdatePlanner.Plan"/>.</summary>
/// <param name="Action">None / OfferOptional / RequireUpdate / BlockedInvalidManifest.</param>
/// <param name="Decision">La décision de version sous-jacente (pour information).</param>
/// <param name="ManifestValidation">Le résultat de validation du manifeste.</param>
/// <param name="Summary">Phrase honnête prête à afficher.</param>
public sealed record UpdatePlan(
    UpdatePlanAction Action,
    UpdateDecision Decision,
    ManifestValidation ManifestValidation,
    string Summary)
{
    /// <summary>Vrai quand une mise à jour doit être proposée ou exigée (manifeste valide).</summary>
    public bool ShouldProceed => Action is UpdatePlanAction.OfferOptional or UpdatePlanAction.RequireUpdate;

    /// <summary>Vrai quand la mise à jour est requise (version sous le minimum supporté).</summary>
    public bool IsMandatory => Action == UpdatePlanAction.RequireUpdate;
}
