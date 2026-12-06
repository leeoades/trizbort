using Avalonia.Controls;
using Avalonia.Interactivity;
using Trizbort.Avalonia.Localisation;
using Trizbort.Avalonia.ViewModels;

namespace Trizbort.Avalonia.Views.Dialogs;

/// <summary>
///   How's this test version? Post on GitHub copies the feedback and opens the bug's page (GitHub can't be given a
///   comment to fill in, so it's pasted); Email opens the tester's email program with it written.
/// </summary>
public partial class TestFeedbackDialog : Window
{
    public TestFeedbackDialog()
    {
        InitializeComponent();
        DialogFocus.Prepare(this);
    }

    private async void OnPostClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not TestFeedbackViewModel { Page: { } page } vm) return;
        if (Clipboard != null) await Clipboard.SetTextAsync(vm.Report);
        SentText.Text = Strings.Get("testFeedback.copiedPasteItInto",
            "Copied. Paste it into a comment on the page that's opened, then press Comment.");
        await Launcher.LaunchUriAsync(new Uri(page));
    }

    private async void OnEmailClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not TestFeedbackViewModel { MailTo: { } mail }) return;
        await Launcher.LaunchUriAsync(new Uri(mail));
        SentText.Text = Strings.Get("testFeedback.sendItFromYourEmail", "Send it from your email program.");
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
}
