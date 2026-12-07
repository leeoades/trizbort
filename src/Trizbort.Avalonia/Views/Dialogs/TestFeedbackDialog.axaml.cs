using Avalonia.Controls;
using Avalonia.Interactivity;
using Trizbort.Avalonia.Localisation;
using Trizbort.Avalonia.ViewModels;

namespace Trizbort.Avalonia.Views.Dialogs;

/// <summary>
///   Send Feedback on a test version: Copy puts the version on the clipboard, Open the Page shows the test version's
///   page in the browser to comment on, and Email opens the tester's email program with the version filled in.
/// </summary>
public partial class TestFeedbackDialog : Window
{
    public TestFeedbackDialog()
    {
        InitializeComponent();
        DialogFocus.Prepare(this);
    }

    private async void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not TestFeedbackViewModel vm) return;
        if (Clipboard != null) await Clipboard.SetTextAsync(vm.Details);
        CopiedText.Text = Strings.Get("testFeedback.copiedPasteItInto",
            "Copied. Paste it into your comment, so we know what you tried.");
    }

    private async void OnOpenPageClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not TestFeedbackViewModel { Page: { } page }) return;
        await Launcher.LaunchUriAsync(new Uri(page));
    }

    private async void OnEmailClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not TestFeedbackViewModel { MailTo: { } mail }) return;
        await Launcher.LaunchUriAsync(new Uri(mail));
        CopiedText.Text = Strings.Get("testFeedback.sendItFromYourEmail", "Send it from your email program.");
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
}
