using System.Collections.ObjectModel;
using UltimatePcOptimizer.App.Services;

namespace UltimatePcOptimizer.App.ViewModels;

public sealed class GameCard
{
    public required string Name { get; init; }
    public required string DetectedVia { get; init; }
    public required string Location { get; init; }
    public required string Actions { get; init; }
}

/// <summary>
/// Games page (spec fiches 06/63/69). Read-only view of detected games and the per-game
/// actions currently available (from the last audit's recommendations). It never touches
/// game files or anti-cheat (fiche 68); applying actions is done from the Diagnostic page.
/// </summary>
public sealed class GamesViewModel : ViewModelBase
{
    private readonly DiagnosticViewModel _diagnostic;

    public ObservableCollection<GameCard> Games { get; } = new();

    private string _status = "";
    public string Status { get => _status; set => Set(ref _status, value); }

    public RelayCommand RefreshCommand { get; }

    public GamesViewModel(DiagnosticViewModel diagnostic)
    {
        _diagnostic = diagnostic;
        _diagnostic.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DiagnosticViewModel.HasReport)) Load();
        };
        RefreshCommand = new RelayCommand(() => _diagnostic.RunAuditCommand.Execute(null));
        Load();
    }

    private void Load()
    {
        Games.Clear();
        var report = _diagnostic.Report;
        if (report is null)
        {
            Status = "Lancez un diagnostic (profil Compétition ou Mixte) pour détecter vos jeux.";
            return;
        }

        foreach (var g in report.Inventory.DetectedGames)
        {
            // Per-game actions = recommendations whose rule id targets this game id.
            var actions = report.Recommendations
                .Where(r => r.RuleId.Contains("." + g.Id, System.StringComparison.Ordinal))
                .Select(r => "• " + r.Title)
                .ToList();

            Games.Add(new GameCard
            {
                Name = g.Name,
                DetectedVia = g.DetectedVia,
                Location = g.ExecutablePath ?? g.InstallPath ?? "emplacement inconnu",
                Actions = actions.Count > 0
                    ? string.Join("\n", actions)
                    : "Aucune action spécifique disponible pour ce jeu dans cette version.",
            });
        }

        Status = Games.Count == 0
            ? "Aucun jeu connu détecté (catalogue limité)."
            : $"{Games.Count} jeu(x) détecté(s). Les actions s'appliquent depuis la page Diagnostic.";
    }
}
