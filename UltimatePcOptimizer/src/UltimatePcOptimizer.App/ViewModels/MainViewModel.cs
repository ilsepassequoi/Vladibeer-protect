using System.Collections.ObjectModel;
using UltimatePcOptimizer.App.Services;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Backup;
using UltimatePcOptimizer.Core.Diagnostics;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class NavItem
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required string Glyph { get; init; } // Segoe MDL2 Assets glyph
    public bool Implemented { get; init; }
}

/// <summary>
/// Shell view model: sidebar navigation, the selected usage scenario (fiche 02) and
/// the currently shown page. Sections not yet implemented show an honest "à venir"
/// placeholder instead of pretending to work (fiche 00 règle de vérité).
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    public DiagnosticViewModel Diagnostic { get; }
    public DashboardViewModel Dashboard { get; }

    public ObservableCollection<NavItem> Sections { get; } = new()
    {
        new NavItem { Key = "home",       Label = "Accueil",     Glyph = "\uE80F", Implemented = true },
        new NavItem { Key = "diagnostic", Label = "Diagnostic",  Glyph = "\uE9D9", Implemented = true },
        new NavItem { Key = "windows",    Label = "Windows",     Glyph = "\uE770", Implemented = true },
        new NavItem { Key = "nvidia",     Label = "NVIDIA",      Glyph = "\uE7F4", Implemented = true },
        new NavItem { Key = "games",      Label = "Jeux",        Glyph = "\uE7FC", Implemented = true },
        new NavItem { Key = "streaming",  Label = "Streaming",   Glyph = "\uE714", Implemented = true },
        new NavItem { Key = "network",    Label = "Réseau",      Glyph = "\uE968", Implemented = true },
        new NavItem { Key = "hardware",   Label = "Matériel",    Glyph = "\uE950", Implemented = true },
        new NavItem { Key = "monitoring", Label = "Monitoring",  Glyph = "\uE9D2", Implemented = true },
        new NavItem { Key = "backups",    Label = "Sauvegardes", Glyph = "\uE777", Implemented = true },
        new NavItem { Key = "settings",   Label = "Paramètres",  Glyph = "\uE713", Implemented = true },
    };

    private object _current = default!;
    public object Current { get => _current; private set => Set(ref _current, value); }

    private readonly BackupsViewModel _backups;
    private readonly NetworkViewModel _network;
    private readonly MonitoringViewModel _monitoring;
    private readonly HardwareViewModel _hardware;
    private readonly SettingsViewModel _settings;
    private readonly GamesViewModel _games;
    private readonly StreamingViewModel _streaming;
    private readonly WindowsViewModel _windows;
    private readonly NvidiaViewModel _nvidia;

    public RelayCommand<string> NavigateCommand { get; }

    public MainViewModel(
        AuditService audit, IChangeExecutor executor, IBackupStore backup, string dataDir,
        NetworkAuditService network, ISystemRestore restore, IMetricsSampler sampler,
        JsonAuditHistoryStore history, UltimatePcOptimizer.Core.Preferences.IPreferenceStore prefs)
    {
        Diagnostic = new DiagnosticViewModel(audit, executor, dataDir, restore, history, prefs);
        Dashboard = new DashboardViewModel(Diagnostic);
        _backups = new BackupsViewModel(backup, executor as IChangeRestorer);
        _network = new NetworkViewModel(network, dataDir);
        _monitoring = new MonitoringViewModel(sampler);
        _hardware = new HardwareViewModel(Diagnostic);
        _settings = new SettingsViewModel(prefs, dataDir);
        _games = new GamesViewModel(Diagnostic);
        _streaming = new StreamingViewModel(Diagnostic);
        _windows = new WindowsViewModel(Diagnostic);
        _nvidia = new NvidiaViewModel(Diagnostic);

        NavigateCommand = new RelayCommand<string>(Navigate);
        Current = Dashboard;
    }

    private void Navigate(string? key)
    {
        Current = key switch
        {
            "home" => Dashboard,
            "diagnostic" => Diagnostic,
            "windows" => _windows,
            "nvidia" => _nvidia,
            "network" => _network,
            "monitoring" => _monitoring,
            "hardware" => _hardware,
            "games" => _games,
            "streaming" => _streaming,
            "backups" => _backups,
            "settings" => _settings,
            _ => new PlaceholderViewModel(
                Sections.FirstOrDefault(s => s.Key == key)?.Label ?? "Section")
        };
    }
}

/// <summary>Honest placeholder for a section whose module is specified but not yet built.</summary>
public sealed class PlaceholderViewModel : ViewModelBase
{
    public string Title { get; }
    public string Message { get; }
    public PlaceholderViewModel(string title)
    {
        Title = title;
        Message =
            $"Le module « {title} » est spécifié dans le cahier des charges mais n'est pas " +
            "encore implémenté dans cette version. Conformément à la règle de vérité (fiche 00), " +
            "il n'est pas présenté comme opérationnel tant qu'il n'est pas développé et testé.";
    }
}
