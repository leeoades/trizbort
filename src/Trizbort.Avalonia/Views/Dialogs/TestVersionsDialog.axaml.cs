using Avalonia.Controls;
using Avalonia.Interactivity;
using Trizbort.Avalonia.ViewModels;

namespace Trizbort.Avalonia.Views.Dialogs;

/// <summary>
///   Help > Test Versions (Lee, 5 Dec 2026). Reads the list when it opens. Try It starts the download and closes: the
///   bar under the toolbar shows it coming and offers Restart to Update, as for any update.
/// </summary>
public partial class TestVersionsDialog : Window
{
    public TestVersionsDialog()
    {
        InitializeComponent();
        DialogFocus.Prepare(this);
        Opened += async (_, _) =>
        {
            if (DataContext is TestVersionsViewModel vm) await vm.LoadAsync();
        };
    }

    /// <summary>Opens the feedback form (set by whoever opens this).</summary>
    public Func<Task>? ShowFeedback { get; set; }

    private void OnTryClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not TestVersionsViewModel { CanTry: true } vm) return;
        _ = vm.TryAsync();
        Close();
    }

    private void OnLeaveClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TestVersionsViewModel vm) _ = vm.LeaveAsync();
        Close();
    }

    private async void OnFeedbackClick(object? sender, RoutedEventArgs e)
    {
        Close();
        if (ShowFeedback != null) await ShowFeedback();
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
}
