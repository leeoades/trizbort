using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Trizbort.Avalonia.Services;
using Trizbort.Avalonia.ViewModels;

namespace Trizbort.Avalonia.Views.Dialogs;

/// <summary>
///   Choose a theme from the list (this map's look, the built-in themes and the user's own), see it in the picture
///   beside, and apply it. Importing or saving the map's look adds a theme to My themes for good. Lee, 29 Nov 2026.
/// </summary>
public partial class MapThemeDialog : Window
{
    public MapThemeDialog()
    {
        InitializeComponent();
        DialogFocus.Prepare(this);
    }

    private async void OnImportThemeClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MapThemeViewModel vm) return;
        var storageService = App.Services?.GetService<IStorageService>();
        if (storageService == null) return;

        var path = await storageService.OpenThemeFileAsync(this);
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            vm.ImportTheme(path);
            ThemeList.ScrollIntoView(vm.SelectedEntry!);
        }
        catch (Exception ex)
        {
            await ShowErrorAsync("Import Theme Error", $"Failed to import theme:\n{ex.Message}");
        }
    }

    private async void OnExportThemeClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MapThemeViewModel vm) return;
        var storageService = App.Services?.GetService<IStorageService>();
        if (storageService == null) return;

        var path = await storageService.SaveThemeFileAsync(this, vm.SuggestedExportName);
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            vm.ExportCurrentLook(path);
            ThemeList.ScrollIntoView(vm.SelectedEntry!);
        }
        catch (Exception ex)
        {
            await ShowErrorAsync("Export Theme Error", $"Failed to export theme:\n{ex.Message}");
        }
    }

    private async void OnDeleteThemeClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MapThemeViewModel { SelectedEntry: { IsMine: true } entry } vm) return;
        var dialogService = App.Services?.GetService<IDialogService>();
        if (dialogService != null &&
            !await dialogService.ShowConfirmationAsync(this, "Delete Theme",
                $"Delete the theme '{entry.Name}'? Maps that use its look keep it; it just leaves this list."))
            return;
        try
        {
            vm.DeleteTheme(entry);
        }
        catch (Exception ex)
        {
            await ShowErrorAsync("Delete Theme Error", $"Failed to delete theme:\n{ex.Message}");
        }
    }

    private async Task ShowErrorAsync(string title, string message)
    {
        var dialogService = App.Services?.GetService<IDialogService>();
        if (dialogService != null) await dialogService.ShowMessageAsync(this, title, message);
    }

    private async void OnApplyClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MapThemeViewModel { CanApply: true } vm) return;
        vm.ReplaceIndividualStyles = false;
        if (vm.HasIndividualStyles)
        {
            // only asked when some rooms or lines have styling a theme would otherwise leave alone
            var answer = await AskReplaceAsync();
            if (answer == null) return;
            vm.ReplaceIndividualStyles = answer.Value;
        }

        Close(true);
    }

    /// <summary>Change rooms' own colours and shapes too (true), keep them (false), or go back (null).</summary>
    private async Task<bool?> AskReplaceAsync()
    {
        bool? answer = null;
        var ask = new Window
        {
            Title = "Apply Theme",
            Width = 460,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };
        var change = new Button { Content = "_Change Them", IsDefault = true };
        var keep = new Button { Content = "_Keep Them" };
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        change.Click += (_, _) => { answer = true; ask.Close(); };
        keep.Click += (_, _) => { answer = false; ask.Close(); };
        cancel.Click += (_, _) => ask.Close();
        ask.Content = new StackPanel
        {
            Margin = new global::Avalonia.Thickness(20),
            Spacing = 16,
            Children =
            {
                new TextBlock { Text = MapThemeViewModel.ReplaceQuestion, TextWrapping = global::Avalonia.Media.TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = global::Avalonia.Layout.Orientation.Horizontal,
                    HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { change, keep, cancel }
                }
            }
        };
        await ask.ShowDialog(this);
        return answer;
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}
