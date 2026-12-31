using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Outcome of comparing the installed version against a release manifest.</summary>
public enum UpdateStatus
{
    /// <summary>Installed version equals the latest.</summary>
    UpToDate,
    /// <summary>A newer version exists; updating is optional.</summary>
    UpdateAvailable,
    /// <summary>Installed version is below the minimum supported; updating is required.</summary>
    MandatoryUpdate,
    /// <summary>Installed version is newer than the manifest's latest (a dev/pre-release build).</summary>
    AheadOfLatest,
}

/// <summary>
/// Decides, from the installed version and a release manifest, whether an update applies
/// (spec fiche 17, trust chain). This is only the <b>version decision</b>: fetching the
/// package and verifying its SHA-256 and signature are done by the installer, and the app
/// never updates itself silently (the user confirms). Pure and unit-tested; a downgrade is
/// never proposed.
/// </summary>
public static class UpdateChecker
{
    public static UpdateDecision Decide(AppVersion current, ReleaseManifest manifest)
    {
        if (current is null) throw new ArgumentNullException(nameof(current));
        if (manifest is null) throw new ArgumentNullException(nameof(manifest));

        int cmp = current.CompareTo(manifest.LatestVersion);

        if (cmp > 0)
            return new UpdateDecision(UpdateStatus.AheadOfLatest, current, manifest.LatestVersion,
                $"Version installée {current} plus récente que la dernière publiée {manifest.LatestVersion} " +
                "(build de développement) : aucune mise à jour proposée.");

        if (cmp == 0)
            return new UpdateDecision(UpdateStatus.UpToDate, current, manifest.LatestVersion,
                $"À jour (version {current}).");

        // current < latest → an update exists; mandatory when below the minimum supported.
        bool mandatory = current.CompareTo(manifest.MinimumSupportedVersion) < 0;
        return mandatory
            ? new UpdateDecision(UpdateStatus.MandatoryUpdate, current, manifest.LatestVersion,
                $"Mise à jour requise : la version {current} n'est plus prise en charge " +
                $"(minimum {manifest.MinimumSupportedVersion}). Dernière version : {manifest.LatestVersion}.")
            : new UpdateDecision(UpdateStatus.UpdateAvailable, current, manifest.LatestVersion,
                $"Mise à jour disponible : {current} → {manifest.LatestVersion}. Installation sur confirmation.");
    }
}

/// <summary>
/// The update decision. <see cref="ShouldOffer"/> is true only when a newer version applies;
/// <see cref="IsMandatory"/> marks an installed version below the minimum supported.
/// <see cref="Summary"/> is a ready-to-show, honest French sentence.
/// </summary>
public sealed record UpdateDecision(
    UpdateStatus Status,
    AppVersion Current,
    AppVersion Latest,
    string Summary)
{
    public bool ShouldOffer => Status is UpdateStatus.UpdateAvailable or UpdateStatus.MandatoryUpdate;
    public bool IsMandatory => Status == UpdateStatus.MandatoryUpdate;
}
