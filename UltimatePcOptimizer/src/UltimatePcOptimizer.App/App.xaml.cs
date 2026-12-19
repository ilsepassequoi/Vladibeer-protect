using System.IO;
using System.Windows;
using UltimatePcOptimizer.App.Services;
using UltimatePcOptimizer.App.ViewModels;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Backup;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Logging;
using UltimatePcOptimizer.Core.Preferences;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.SystemInsight.Windows;

namespace UltimatePcOptimizer.App;

/// <summary>
/// Composition root. Dependencies are wired by hand (no DI container needed at this
/// size). This is the only place that knows the concrete Windows implementations;
/// everything else depends on Core abstractions, so the app stays testable (fiche 09).
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "UltimatePcOptimizer");
        Directory.CreateDirectory(dataDir);

        var logDir = Path.Combine(dataDir, "logs");
        UltimatePcOptimizer.Core.Logging.LogRetention.PruneDailyLogs(logDir, keepDays: 30, DateTime.Now); // fiche 14
        var log = new FileOperationLog(logDir);
        var backup = new JsonBackupStore(Path.Combine(dataDir, "backups"));
        _ = backup.PruneAsync(500); // keep local backup data bounded (fiche 11/14), best-effort

        ISystemInventoryProvider inventory = new WindowsInventoryProvider();
        var engine = new RuleEngine(RuleCatalog.Default());
        var audit = new AuditService(inventory, engine, log);
        var executor = new SystemChangeExecutor(backup, log);
        var network = new NetworkAuditService(new SystemNetworkProbe());
        var restore = new WindowsSystemRestore();
        var sampler = new WindowsMetricsSampler();
        var history = new JsonAuditHistoryStore(Path.Combine(dataDir, "history"));
        var prefs = new JsonPreferenceStore(dataDir);

        var main = new MainViewModel(audit, executor, backup, dataDir, network, restore, sampler, history, prefs);
        var window = new MainWindow { DataContext = main };
        window.Show();
    }
}

/// <summary>
/// Simple rotating file log (spec fiche 14). Redacts nothing because it only ever
/// receives non-secret operation metadata by contract — never values that could
/// be passwords/tokens/keys.
/// </summary>
public sealed class FileOperationLog : IOperationLog
{
    private readonly string _dir;
    private readonly object _gate = new();

    public FileOperationLog(string directory)
    {
        _dir = directory;
        Directory.CreateDirectory(_dir);
    }

    public void Write(LogLevel level, string operation, string result, string transactionId, string? errorCode = null)
    {
        // Fiche 14: never write secrets or personal data to the journal.
        operation = LogRedactor.Redact(operation);
        result = LogRedactor.Redact(result);
        var line = $"{DateTimeOffset.UtcNow:O}\t{level}\t{operation}\t{errorCode ?? "-"}\t{transactionId}\t{result}";
        var path = Path.Combine(_dir, $"upo-{DateTime.UtcNow:yyyyMMdd}.log");
        lock (_gate)
        {
            try { File.AppendAllText(path, line + Environment.NewLine); }
            catch { /* logging must never crash the app */ }
        }
    }
}
