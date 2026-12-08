using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Avalonia.Views.Dialogs;
using Trizbort.Updates;

namespace Trizbort.Avalonia.ViewModels;

public partial class MainWindowViewModel
{
    /// <summary>The bar about new versions of Recast (set at start-up; null in tests that don't need it).</summary>
    [ObservableProperty]
    private UpdateBarViewModel? _updates;

    /// <summary>The status bar's test version label: Help > Test Versions (Lee, 8 Dec 2026).</summary>
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private Task OpenTestVersions() => ShowTestVersionsAsync();

    /// <summary>Help > Test Versions: fixes waiting to be merged, to try (Lee, 5 Dec 2026).</summary>
    public async Task ShowTestVersionsAsync()
    {
        if (Updates?.Updates is not { } updates || GetActiveWindow() is not { } owner) return;
        var dialog = new TestVersionsDialog
        {
            DataContext = new TestVersionsViewModel(updates),
            ShowFeedback = ShowTestFeedbackAsync
        };
        await dialog.ShowDialog(owner);
    }

    /// <summary>How's this test version? (the bar's Send Feedback, and Help > Test Versions on one).</summary>
    public async Task ShowTestFeedbackAsync()
    {
        if (Updates?.Updates is not { } updates || GetActiveWindow() is not { } owner) return;
        var dialog = new TestFeedbackDialog
        {
            DataContext = new TestFeedbackViewModel(updates.TestBuild, updates.CurrentVersion ?? string.Empty,
                updates.TestBuildIndex?.FeedbackEmail)
        };
        await dialog.ShowDialog(owner);
    }
}
