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
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MapThemeViewModel vm)
            {
                WarningText.Text = MapThemeViewModel.ApplyWarning(vm.HasIndividualStyles);
            }
        };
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

    private async void OnSaveLookClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MapThemeViewModel vm) return;
        try
        {
            vm.SaveCurrentLook();
            ThemeList.ScrollIntoView(vm.SelectedEntry!);
            // ready to be named
            Dispatcher.UIThread.Post(() =>
            {
                NameBox.Focus();
                NameBox.SelectAll();
            }, DispatcherPriority.Background);
        }
        catch (Exception ex)
        {
            await ShowErrorAsync("Save Theme Error", $"Failed to save the theme:\n{ex.Message}");
        }
    }

    private async void OnExportThemeClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MapThemeViewModel { SelectedEntry: { IsMine: true } entry }) return;
        var storageService = App.Services?.GetService<IStorageService>();
        if (storageService == null) return;

        var path = await storageService.SaveThemeFileAsync(this, entry.Name);
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            MapThemeViewModel.ExportTheme(entry, path);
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

    private void OnApplyClick(object? sender, RoutedEventArgs e)
    {
        Close(true);
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        Close(false);
    }
}
