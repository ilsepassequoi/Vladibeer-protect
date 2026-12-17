using System.Management;
using System.Runtime.Versioning;
using UltimatePcOptimizer.Core.Abstractions;

namespace UltimatePcOptimizer.SystemInsight.Windows;

/// <summary>
/// Creates a Windows System Restore point before a batch of changes (spec fiche 100).
/// Uses the documented SystemRestore WMI class. Best-effort: System Protection may be
/// off, or the call may need elevation — the result says so and the caller proceeds.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsSystemRestore : ISystemRestore
{
    // RESTOREPOINTINFO constants
    private const uint APPLICATION_INSTALL = 0;
    private const uint BEGIN_SYSTEM_CHANGE = 100;

    public Task<RestorePointResult> CreateAsync(string description, CancellationToken ct = default)
        => Task.Run(() => Create(description), ct);

    private static RestorePointResult Create(string description)
    {
        try
        {
            var scope = new ManagementScope(@"\\.\root\default");
            scope.Connect();

            using var cls = new ManagementClass(scope, new ManagementPath("SystemRestore"), null);
            using var inParams = cls.GetMethodParameters("CreateRestorePoint");
            inParams["Description"] = string.IsNullOrWhiteSpace(description) ? "Ultimate PC Optimizer" : description;
            inParams["RestorePointType"] = APPLICATION_INSTALL;
            inParams["EventType"] = BEGIN_SYSTEM_CHANGE;

            using var outParams = cls.InvokeMethod("CreateRestorePoint", inParams, null);
            var rc = Convert.ToInt32(outParams?["ReturnValue"] ?? -1);
            return rc == 0
                ? new RestorePointResult(true, "Point de restauration système créé.")
                : new RestorePointResult(false,
                    $"Point de restauration non créé (code {rc}). " +
                    "La protection du système est peut-être désactivée, ou l'élévation est requise.");
        }
        catch (Exception ex)
        {
            return new RestorePointResult(false,
                $"Point de restauration indisponible ({ex.GetType().Name}). Les sauvegardes par réglage restent actives.");
        }
    }
}
