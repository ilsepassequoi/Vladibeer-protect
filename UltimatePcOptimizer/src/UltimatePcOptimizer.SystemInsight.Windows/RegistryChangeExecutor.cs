using System.Runtime.Versioning;
using Microsoft.Win32;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Backup;
using UltimatePcOptimizer.Core.Logging;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.SystemInsight.Windows;

/// <summary>
/// Applies a single typed registry change and nothing else (spec fiche 09: never a
/// shell built from text; fiche 10: each privileged request typed and validated).
/// Before writing, it captures the prior value to the backup store so the change
/// can be rolled back (fiche 99/101). HKCU changes need no elevation; HKLM does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class RegistryChangeExecutor : IChangeExecutor
{
    private readonly IBackupStore _backup;
    private readonly IOperationLog _log;
    private readonly Guid _sessionId;

    public RegistryChangeExecutor(IBackupStore backup, IOperationLog? log = null, Guid? sessionId = null)
    {
        _backup = backup;
        _log = log ?? NullOperationLog.Instance;
        _sessionId = sessionId ?? Guid.NewGuid();
    }

    public async Task<ChangeResult> ApplyAsync(Recommendation rec, CancellationToken ct = default)
    {
        var tx = Guid.NewGuid().ToString("N");
        var change = rec.Change;

        if (change is null)
            return new ChangeResult(rec.RuleId, ChangeOutcome.NotSupported,
                "Recommandation en procédure guidée : aucune action automatique.", null);

        if (change.Kind != ChangeKind.RegistryValue)
        {
            _log.Write(LogLevel.Warning, "change.apply", $"kind {change.Kind} non pris en charge par cet exécuteur", tx);
            return new ChangeResult(rec.RuleId, ChangeOutcome.NotSupported,
                $"Type de changement {change.Kind} non pris en charge par l'exécuteur registre.", null);
        }

        if (!TryParse(change.Target, out var root, out var subPath, out var valueName))
            return new ChangeResult(rec.RuleId, ChangeOutcome.Failed, "Cible de registre invalide.", null);

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(root, RegistryView.Default);

            // Read current value first (fiche 99: sauvegarde avant changement).
            string? prior;
            using (var readKey = baseKey.OpenSubKey(subPath))
                prior = readKey?.GetValue(valueName)?.ToString();

            if (prior == change.DesiredValue)
            {
                _log.Write(LogLevel.Info, "change.apply", "déjà à la valeur souhaitée", tx);
                return new ChangeResult(rec.RuleId, ChangeOutcome.AlreadyAtDesiredValue,
                    "La valeur était déjà celle souhaitée ; aucune modification.", null);
            }

            var token = await _backup.CaptureAsync(new BackupEntry(
                change.BackupKey, rec.RuleId, prior, change.DesiredValue, DateTimeOffset.UtcNow, _sessionId), ct)
                .ConfigureAwait(false);

            using var writeKey = baseKey.CreateSubKey(subPath, writable: true);
            if (writeKey is null)
                return new ChangeResult(rec.RuleId, ChangeOutcome.PermissionDenied,
                    "Ouverture en écriture refusée (élévation requise ?).", token);

            // Preserve the existing value kind where possible; default to DWord for 0/1 flags.
            var kind = int.TryParse(change.DesiredValue, out var dw) ? RegistryValueKind.DWord : RegistryValueKind.String;
            object toWrite = kind == RegistryValueKind.DWord ? dw : change.DesiredValue;
            writeKey.SetValue(valueName, toWrite, kind);

            _log.Write(LogLevel.Info, "change.apply", $"{change.Target} -> {change.DesiredValue}", tx);
            return new ChangeResult(rec.RuleId, ChangeOutcome.Applied,
                $"Appliqué. Valeur précédente sauvegardée ({token}).", token);
        }
        catch (UnauthorizedAccessException)
        {
            _log.Write(LogLevel.Error, "change.apply", "accès refusé", tx, "ACCESS_DENIED");
            return new ChangeResult(rec.RuleId, ChangeOutcome.PermissionDenied,
                "Accès refusé : cette modification requiert des droits plus élevés.", null);
        }
        catch (Exception ex)
        {
            _log.Write(LogLevel.Error, "change.apply", ex.Message, tx, "SYSTEM_ERROR");
            return new ChangeResult(rec.RuleId, ChangeOutcome.Failed, $"Échec : {ex.Message}", null);
        }
    }

    /// <summary>Restores a previously captured value (spec fiche 101 restauration sélective).</summary>
    public async Task<ChangeResult> RestoreAsync(string backupToken, CancellationToken ct = default)
    {
        var entry = await _backup.GetAsync(backupToken, ct).ConfigureAwait(false);
        if (entry is null)
            return new ChangeResult("<restore>", ChangeOutcome.Failed, "Entrée de sauvegarde introuvable.", null);

        if (!TryParse(entry.BackupKey, out var root, out var subPath, out var valueName))
            return new ChangeResult(entry.RuleId, ChangeOutcome.Failed, "Clé de sauvegarde invalide.", null);

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(root, RegistryView.Default);
            using var key = baseKey.CreateSubKey(subPath, writable: true);
            if (key is null)
                return new ChangeResult(entry.RuleId, ChangeOutcome.PermissionDenied, "Écriture refusée.", backupToken);

            if (entry.PriorValue is null)
                key.DeleteValue(valueName, throwOnMissingValue: false); // did not exist before
            else
            {
                var kind = int.TryParse(entry.PriorValue, out var dw) ? RegistryValueKind.DWord : RegistryValueKind.String;
                key.SetValue(valueName, kind == RegistryValueKind.DWord ? dw : entry.PriorValue, kind);
            }
            return new ChangeResult(entry.RuleId, ChangeOutcome.Applied, "Valeur restaurée.", backupToken);
        }
        catch (Exception ex)
        {
            return new ChangeResult(entry.RuleId, ChangeOutcome.Failed, $"Échec de restauration : {ex.Message}", backupToken);
        }
    }

    /// <summary>Parses "HKCU\Path\To\Key\ValueName" into hive, subkey path and value name.</summary>
    internal static bool TryParse(string target, out RegistryHive hive, out string subPath, out string valueName)
    {
        hive = RegistryHive.CurrentUser; subPath = ""; valueName = "";
        var parts = target.Split('\\');
        if (parts.Length < 3) return false;

        hive = parts[0].ToUpperInvariant() switch
        {
            "HKCU" or "HKEY_CURRENT_USER" => RegistryHive.CurrentUser,
            "HKLM" or "HKEY_LOCAL_MACHINE" => RegistryHive.LocalMachine,
            _ => RegistryHive.CurrentUser
        };
        valueName = parts[^1];
        subPath = string.Join('\\', parts[1..^1]);
        return subPath.Length > 0 && valueName.Length > 0;
    }
}
