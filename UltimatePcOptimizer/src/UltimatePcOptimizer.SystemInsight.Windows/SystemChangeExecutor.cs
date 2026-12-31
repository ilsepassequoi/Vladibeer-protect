using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Backup;
using UltimatePcOptimizer.Core.Logging;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.SystemInsight.Windows;

/// <summary>
/// Applies a single typed, reversible change and nothing else (spec fiche 09: never a
/// shell built from text; fiche 10: each privileged request typed and validated).
/// Handles registry values and the power plan. Before every change it captures the
/// prior value to the backup store so it can be rolled back (fiche 99/101).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class SystemChangeExecutor : IChangeExecutor, IChangeRestorer
{
    private readonly IBackupStore _backup;
    private readonly IOperationLog _log;
    private readonly Guid _sessionId;

    public SystemChangeExecutor(IBackupStore backup, IOperationLog? log = null, Guid? sessionId = null)
    {
        _backup = backup;
        _log = log ?? NullOperationLog.Instance;
        _sessionId = sessionId ?? Guid.NewGuid();
    }

    public async Task<ChangeResult> ApplyAsync(Recommendation rec, CancellationToken ct = default)
    {
        var change = rec.Change;
        if (change is null)
            return new ChangeResult(rec.RuleId, ChangeOutcome.NotSupported,
                "Recommandation en procédure guidée : aucune action automatique.", null);

        return change.Kind switch
        {
            ChangeKind.RegistryValue => await ApplyRegistryAsync(rec, change, ct).ConfigureAwait(false),
            ChangeKind.PowerPlan => await ApplyPowerPlanAsync(rec, change, ct).ConfigureAwait(false),
            _ => new ChangeResult(rec.RuleId, ChangeOutcome.NotSupported,
                $"Type de changement {change.Kind} pas encore pris en charge automatiquement.", null)
        };
    }

    // ---- Registry ------------------------------------------------------------

    private async Task<ChangeResult> ApplyRegistryAsync(Recommendation rec, PlannedChange change, CancellationToken ct)
    {
        var tx = Guid.NewGuid().ToString("N");
        if (!TryParseRegistry(change.Target, out var root, out var subPath, out var valueName))
            return new ChangeResult(rec.RuleId, ChangeOutcome.Failed, "Cible de registre invalide.", null);

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(root, RegistryView.Default);
            string? prior;
            using (var readKey = baseKey.OpenSubKey(subPath))
                prior = readKey?.GetValue(valueName)?.ToString();

            if (prior == change.DesiredValue)
                return new ChangeResult(rec.RuleId, ChangeOutcome.AlreadyAtDesiredValue,
                    "La valeur était déjà celle souhaitée ; aucune modification.", null);

            var token = await _backup.CaptureAsync(new BackupEntry(
                change.BackupKey, rec.RuleId, prior, change.DesiredValue, DateTimeOffset.UtcNow, _sessionId), ct)
                .ConfigureAwait(false);

            using var writeKey = baseKey.CreateSubKey(subPath, writable: true);
            if (writeKey is null)
                return new ChangeResult(rec.RuleId, ChangeOutcome.PermissionDenied,
                    "Ouverture en écriture refusée (élévation requise ?).", token);

            var kind = int.TryParse(change.DesiredValue, out var dw) ? RegistryValueKind.DWord : RegistryValueKind.String;
            writeKey.SetValue(valueName, kind == RegistryValueKind.DWord ? dw : change.DesiredValue, kind);

            _log.Write(LogLevel.Info, "change.registry", $"{change.Target} -> {change.DesiredValue}", tx);
            return new ChangeResult(rec.RuleId, ChangeOutcome.Applied,
                $"Appliqué. Valeur précédente sauvegardée ({token}).", token);
        }
        catch (UnauthorizedAccessException)
        {
            _log.Write(LogLevel.Error, "change.registry", "accès refusé", tx, "ACCESS_DENIED");
            return new ChangeResult(rec.RuleId, ChangeOutcome.PermissionDenied,
                "Accès refusé : cette modification requiert des droits plus élevés.", null);
        }
        catch (Exception ex)
        {
            _log.Write(LogLevel.Error, "change.registry", ex.Message, tx, "SYSTEM_ERROR");
            return new ChangeResult(rec.RuleId, ChangeOutcome.Failed, $"Échec : {ex.Message}", null);
        }
    }

    // ---- Power plan ----------------------------------------------------------

    private async Task<ChangeResult> ApplyPowerPlanAsync(Recommendation rec, PlannedChange change, CancellationToken ct)
    {
        var tx = Guid.NewGuid().ToString("N");
        if (!Guid.TryParse(change.DesiredValue, out var desired))
            return new ChangeResult(rec.RuleId, ChangeOutcome.Failed, "GUID de plan d'alimentation invalide.", null);

        try
        {
            var current = GetActiveScheme();
            if (current is not null && string.Equals(current, desired.ToString(), StringComparison.OrdinalIgnoreCase))
                return new ChangeResult(rec.RuleId, ChangeOutcome.AlreadyAtDesiredValue,
                    "Ce plan d'alimentation est déjà actif.", null);

            var token = await _backup.CaptureAsync(new BackupEntry(
                change.BackupKey, rec.RuleId, current, change.DesiredValue, DateTimeOffset.UtcNow, _sessionId), ct)
                .ConfigureAwait(false);

            var rc = PowerSetActiveScheme(IntPtr.Zero, ref desired);
            if (rc != 0)
                return new ChangeResult(rec.RuleId, ChangeOutcome.Failed,
                    $"Changement de plan refusé (code {rc}). Le plan existe-t-il sur cette machine ?", token);

            _log.Write(LogLevel.Info, "change.powerplan", $"-> {desired}", tx);
            return new ChangeResult(rec.RuleId, ChangeOutcome.Applied,
                $"Plan d'alimentation appliqué. Plan précédent sauvegardé ({token}).", token);
        }
        catch (Exception ex)
        {
            _log.Write(LogLevel.Error, "change.powerplan", ex.Message, tx, "SYSTEM_ERROR");
            return new ChangeResult(rec.RuleId, ChangeOutcome.Failed, $"Échec : {ex.Message}", null);
        }
    }

    // ---- Restore (fiche 101) -------------------------------------------------

    public async Task<ChangeResult> RestoreAsync(string backupToken, CancellationToken ct = default)
    {
        var entry = await _backup.GetAsync(backupToken, ct).ConfigureAwait(false);
        if (entry is null)
            return new ChangeResult("<restore>", ChangeOutcome.Failed, "Entrée de sauvegarde introuvable.", null);

        // Power-plan backups are keyed by the active-plan key.
        if (entry.BackupKey == TuningKeys.ActivePowerPlan)
        {
            if (entry.PriorValue is null || !Guid.TryParse(entry.PriorValue, out var prior))
                return new ChangeResult(entry.RuleId, ChangeOutcome.Failed, "Plan précédent inconnu.", backupToken);
            var rc = PowerSetActiveScheme(IntPtr.Zero, ref prior);
            return rc == 0
                ? new ChangeResult(entry.RuleId, ChangeOutcome.Applied, "Plan d'alimentation restauré.", backupToken)
                : new ChangeResult(entry.RuleId, ChangeOutcome.Failed, $"Restauration refusée (code {rc}).", backupToken);
        }

        if (!TryParseRegistry(entry.BackupKey, out var root, out var subPath, out var valueName))
            return new ChangeResult(entry.RuleId, ChangeOutcome.Failed, "Clé de sauvegarde invalide.", null);

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(root, RegistryView.Default);
            using var key = baseKey.CreateSubKey(subPath, writable: true);
            if (key is null)
                return new ChangeResult(entry.RuleId, ChangeOutcome.PermissionDenied, "Écriture refusée.", backupToken);

            if (entry.PriorValue is null)
                key.DeleteValue(valueName, throwOnMissingValue: false);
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

    /// <summary>
    /// Parses a registry target. Two forms are accepted:
    ///  - "HIVE\Sub\Key\ValueName" (value name is the last segment), and
    ///  - "HIVE\Sub\Key|ValueName" where the value name may itself contain
    ///    backslashes or a colon (e.g. a full exe path, for AppCompatFlags\Layers).
    /// </summary>
    internal static bool TryParseRegistry(string target, out RegistryHive hive, out string subPath, out string valueName)
    {
        hive = RegistryHive.CurrentUser; subPath = ""; valueName = "";

        string keyPart;
        int pipe = target.IndexOf('|');
        if (pipe >= 0)
        {
            keyPart = target[..pipe];
            valueName = target[(pipe + 1)..];
            var keySegs = keyPart.Split('\\');
            if (keySegs.Length < 2) return false;
            hive = ParseHive(keySegs[0]);
            subPath = string.Join('\\', keySegs[1..]);
            return subPath.Length > 0 && valueName.Length > 0;
        }

        var parts = target.Split('\\');
        if (parts.Length < 3) return false;
        hive = ParseHive(parts[0]);
        valueName = parts[^1];
        subPath = string.Join('\\', parts[1..^1]);
        return subPath.Length > 0 && valueName.Length > 0;
    }

    private static RegistryHive ParseHive(string s) => s.ToUpperInvariant() switch
    {
        "HKCU" or "HKEY_CURRENT_USER" => RegistryHive.CurrentUser,
        "HKLM" or "HKEY_LOCAL_MACHINE" => RegistryHive.LocalMachine,
        _ => RegistryHive.CurrentUser
    };

    private static string? GetActiveScheme()
    {
        IntPtr ptr = IntPtr.Zero;
        try
        {
            if (PowerGetActiveScheme(IntPtr.Zero, out ptr) != 0 || ptr == IntPtr.Zero) return null;
            return Marshal.PtrToStructure<Guid>(ptr).ToString();
        }
        finally { if (ptr != IntPtr.Zero) LocalFree(ptr); }
    }

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetActiveScheme(IntPtr userRootPowerKey, out IntPtr activePolicyGuid);
    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveScheme(IntPtr userRootPowerKey, ref Guid schemeGuid);
    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);
}
