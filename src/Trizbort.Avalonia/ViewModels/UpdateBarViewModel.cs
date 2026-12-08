using Trizbort.Avalonia.Localisation;
using Trizbort.Avalonia.Services;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trizbort.Domain.AppSettings;
using Trizbort.Updates;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>
///   The bar under the toolbar that says a new version of Recast is out, downloading or ready, and offers what to do
///   next, as the user chose in App Settings (Lee, 26 Nov 2026). It also offers to restart now or later after a new
///   language is chosen in App Settings, which is used from the next start (Lee, 4 Dec 2026).
/// </summary>
public sealed partial class UpdateBarViewModel : ObservableObject
{
    public const string ReleasesPage = "https://github.com/leeoades/trizbort/releases";

    private readonly UpdateCoordinator _updates;
    private readonly Func<string, Task> _openLink;
    private readonly Action _closeWindow;
    private readonly Func<Task>? _openFeedback;

    /// <summary>The note that a test version is running was put away (Hide): it's back next time Recast starts.</summary>
    private bool _testNoteDismissed;

    /// <summary>The language Recast will be in after it restarts (as App Settings lists it), or null.</summary>
    private string? _restartForLanguage;

    private bool _languageRestartDismissed;

    /// <param name="updates">What's happening.</param>
    /// <param name="openLink">Opens a web page.</param>
    /// <param name="closeWindow">Closes Recast's window, asking about unsaved changes as usual.</param>
    /// <param name="showFeedback">Opens the test version's feedback form.</param>
    public UpdateBarViewModel(UpdateCoordinator updates, Func<string, Task> openLink, Action closeWindow,
        Func<Task>? showFeedback = null)
    {
        _updates = updates;
        _openLink = openLink;
        _closeWindow = closeWindow;
        _openFeedback = showFeedback;
        _updates.Changed += (_, _) =>
        {
            if (Dispatcher.UIThread.CheckAccess()) Refresh();
            else Dispatcher.UIThread.Post(Refresh);
        };
        Refresh();
    }

    public UpdateCoordinator Updates => _updates;

    /// <summary>The app's own bar, once it has started (App Settings offers the restart for a new language on it).</summary>
    public static UpdateBarViewModel? Current { get; set; }

    /// <summary>Restart Now was chosen for a new language: Recast opens again as it closes.</summary>
    public bool RelaunchOnExit { get; private set; }

    /// <summary>The bar is offering to restart for a new language (rather than saying anything about updates).</summary>
    public bool OffersLanguageRestart => _restartForLanguage != null && !_languageRestartDismissed;

    [ObservableProperty] private bool _isVisible;
    [ObservableProperty] private string _message = string.Empty;
    [ObservableProperty] private bool _showDownload;
    [ObservableProperty] private bool _showRestart;
    [ObservableProperty] private string _restartText = "Restart to Update";
    [ObservableProperty] private string _restartTip = string.Empty;
    [ObservableProperty] private bool _showWhatsNew;
    [ObservableProperty] private bool _showReleases;
    [ObservableProperty] private bool _showTryAgain;
    [ObservableProperty] private bool _showProgress;
    [ObservableProperty] private int _progress;
    [ObservableProperty] private string _dismissText = "Not Now";
    [ObservableProperty] private bool _showFeedback;
    [ObservableProperty] private bool _showLeaveTest;

    /// <summary>
    ///   On a test version once its bar is hidden: a small label in the status bar saying which, that opens Help > Test
    ///   Versions (Send Feedback, Back to the Normal Version). Lee, 8 Dec 2026.
    /// </summary>
    [ObservableProperty] private bool _showTestLabel;

    [ObservableProperty] private string _testLabel = string.Empty;

    /// <summary>Looks for a new version now (Help > Check for Updates), and says what it found.</summary>
    public Task CheckNowAsync() => _updates.CheckAsync(true);

    [RelayCommand]
    private Task Download() => _updates.DownloadAsync();

    /// <summary>
    ///   After App Settings changed the language to <paramref name="language" />: Restart Now, or Later (it's used the
    ///   next time Recast starts). Null takes the offer away (changed back to the language Recast is in).
    /// </summary>
    public void OfferRestartForLanguage(string? language)
    {
        _restartForLanguage = language;
        _languageRestartDismissed = false;
        if (language == null) RelaunchOnExit = false;
        Refresh();
    }

    /// <summary>Closing Recast was called off (the user stayed, to keep unsaved changes): don't reopen when they do close.</summary>
    public void CloseCancelled() => RelaunchOnExit = false;

    /// <summary>
    ///   As Recast closes: installs a downloaded update if it should, and reopens Recast after Restart Now for a new
    ///   language. With an update ready too, it's installed and Recast reopens from that. Returns whether it reopens.
    /// </summary>
    public bool OnClosing(Action relaunch)
    {
        if (RelaunchOnExit) _updates.RestartToUpdate();
        var installed = _updates.OnClosing();
        if (!RelaunchOnExit) return installed;
        if (!installed) relaunch();
        return true;
    }

    [RelayCommand]
    private void Restart()
    {
        if (OffersLanguageRestart)
            RelaunchOnExit = true;
        else
            _updates.RestartToUpdate();
        _closeWindow();
    }

    [RelayCommand]
    private Task WhatsNew()
    {
        // a test build: its pull request's page, where what it changes is said
        var build = _updates.Update?.Build ?? (_updates.State == UpdateState.Updated ? _updates.TestBuild : null);
        if (!string.IsNullOrEmpty(build?.Page)) return _openLink(build.Page);
        return _openLink(_updates.Update is { } update && !TestBuilds.PrOf(update.Version).HasValue
            ? $"{ReleasesPage}/tag/recast-v{update.Version}"
            : ReleasesPage);
    }

    [RelayCommand]
    private Task Feedback() => _openFeedback?.Invoke() ?? Task.CompletedTask;

    /// <summary>Back to the Normal Version: the newest release, downloaded, then Restart to Go Back.</summary>
    [RelayCommand]
    private Task LeaveTest() => _updates.LeaveTestBuildAsync();

    [RelayCommand]
    private Task Releases() => _openLink(ReleasesPage);

    [RelayCommand]
    private Task TryAgain() => _updates.CheckAsync(true);

    [RelayCommand]
    private void Dismiss()
    {
        if (OffersLanguageRestart)
        {
            _languageRestartDismissed = true;
            Refresh();
        }
        else if (ShowsTestNote)
        {
            // hides "just updated" with it: they were one message (Lee, 7 Dec 2026)
            _testNoteDismissed = true;
            if (_updates.State == UpdateState.Updated && !_updates.Dismissed) _updates.Dismiss();
            Refresh();
        }
        else
        {
            _updates.Dismiss();
        }
    }

    /// <summary>
    ///   Nothing else to say, on a test version: says which, with Send Feedback and Back to the Normal Version. Just
    ///   after updating to it, it's the one message, not followed by "Recast is now test build ..." saying it again
    ///   (Lee, 7 Dec 2026).
    /// </summary>
    private bool ShowsTestNote =>
        _updates.OnTestBuild && !_testNoteDismissed && !OffersLanguageRestart &&
        (_updates.State is UpdateState.None or UpdateState.Updated || _updates.Dismissed);

    /// <summary>"Test build 2 of "Notes: align lists too"", or the version when the list doesn't have it.</summary>
    private static string TestBuildName(TestBuild build) =>
        Strings.Text("updateBar.testBuildOf", "test build {0} of “{1}”", build.Build, build.Title ?? $"#{build.Pr}");

    private void Refresh()
    {
        var version = _updates.Update?.Version ?? string.Empty;
        var automatic = _updates.Mode == UpdateMode.Automatic;
        ShowDownload = ShowRestart = ShowWhatsNew = ShowReleases = ShowTryAgain = ShowProgress = false;
        ShowFeedback = ShowLeaveTest = false;
        DismissText = "OK";
        RestartText = Strings.Get("updateBar.restartToUpdate", "Restart to Update");
        RestartTip = Strings.Get("mainWindow.closeRecastInstallTheNew",
            "Close Recast, install the new version and open it again. You're asked about unsaved changes first.");
        Progress = _updates.Progress;
        ShowTestLabel = _updates.OnTestBuild && _testNoteDismissed;
        TestLabel = _updates.TestBuild is { } build
            ? Strings.Text("updateBar.testBuildLabel", "Test build {0}", build.Build)
            : Strings.Get("updateBar.testVersionLabel", "Test version");

        if (OffersLanguageRestart)
        {
            Message = Strings.Text("updateBar.recastWillBeInLanguage", "Recast will be in {0} after it restarts.", _restartForLanguage!);
            if (_updates.State == UpdateState.Ready && _updates.Update != null)
                Message += Strings.Text("updateBar.recastWillBeInstalledToo", " Recast {0} will be installed too.", version);
            ShowRestart = true;
            RestartText = Strings.Get("updateBar.restartNow", "Restart Now");
            RestartTip = Strings.Get("updateBar.closeRecastAndOpenIt",
                "Close Recast and open it again in the new language. You're asked about unsaved changes first.");
            DismissText = Strings.Get("updateBar.later", "Later");
            IsVisible = true;
            return;
        }

        if (ShowsTestNote)
        {
            // a test version is running: which, and how to say how it went or leave it (Lee, 5 Dec 2026)
            var justUpdated = _updates.State == UpdateState.Updated && !_updates.Dismissed;
            Message = _updates.TestBuild is { } running
                ? justUpdated
                    ? Strings.Text("updateBar.recastIsNowTestBuild", "Recast is now {0}. Try it, then say how it went.", TestBuildName(running))
                    : Strings.Text("updateBar.youreTryingATest", "You're trying a test version: {0}.", TestBuildName(running))
                : Strings.Text("updateBar.youreTryingATest2", "You're trying a test version of Recast ({0}).", _updates.CurrentVersion);
            ShowWhatsNew = justUpdated;
            ShowFeedback = _openFeedback != null;
            ShowLeaveTest = _updates.CanUpdate;
            DismissText = Strings.Get("updateBar.hide", "Hide");
            IsVisible = true;
            return;
        }

        // a test build's own words for what's ready, downloading or out
        var test = _updates.Update?.Build;
        var leaving = _updates.Update?.GoesBack == true && _updates.OnTestBuild;
        switch (_updates.State)
        {
            case UpdateState.Checking:
                Message = Strings.Get("updateBar.lookingForANewVersion", "Looking for a new version of Recast...");
                break;
            case UpdateState.Available when leaving:
                Message = Strings.Text("updateBar.thisTestVersionHasFinished",
                    "This test version has finished. Go back to the normal version, Recast {0}?", version);
                ShowDownload = true;
                DismissText = Strings.Get("updateBar.notNow", "Not Now");
                break;
            case UpdateState.Available when test != null:
                Message = Strings.Text("updateBar.testBuildIsOut", "A new {0} is out.", TestBuildName(test)) + Changed(test);
                ShowDownload = ShowWhatsNew = true;
                DismissText = Strings.Get("updateBar.notNow", "Not Now");
                break;
            case UpdateState.Available:
                Message = Strings.Text("updateBar.recastIsOut", "Recast {0} is out.", version);
                ShowDownload = ShowWhatsNew = true;
                DismissText = Strings.Get("updateBar.notNow", "Not Now");
                break;
            case UpdateState.Downloading:
                Message = test != null
                    ? Strings.Text("updateBar.downloadingTestBuild", "Downloading {0}...", TestBuildName(test))
                    : Strings.Text("updateBar.downloadingRecast", "Downloading Recast {0}...", version);
                ShowProgress = true;
                DismissText = Strings.Get("updateBar.hide", "Hide");
                break;
            case UpdateState.Ready when leaving:
                Message = Strings.Text("updateBar.recastIsReadyToGoBack", "Recast {0}, the normal version, is ready to go back to.", version)
                          + (automatic ? Strings.Get("updateBar.itWillBeInstalledWhen", " It will be installed when you close Recast.") : string.Empty);
                ShowRestart = true;
                RestartText = Strings.Get("updateBar.restartToGoBack", "Restart to Go Back");
                DismissText = Strings.Get("updateBar.later", "Later");
                break;
            case UpdateState.Ready when test != null:
                Message = Strings.Text("updateBar.testBuildIsReady", "{0} is ready to try.", Capitalised(TestBuildName(test)))
                          + Changed(test)
                          + (automatic ? Strings.Get("updateBar.itWillBeInstalledWhen", " It will be installed when you close Recast.") : string.Empty);
                ShowRestart = ShowWhatsNew = true;
                DismissText = Strings.Get("updateBar.later", "Later");
                break;
            case UpdateState.Ready when _updates.Update?.GoesBack == true:
                // going back from a test version, after turning off Get test versions
                Message = Strings.Text("updateBar.recastTheLastFullRelease", "Recast {0}, the last full release, is ready to go back to.", version)
                          + (automatic ? Strings.Get("updateBar.itWillBeInstalledWhen", " It will be installed when you close Recast.") : string.Empty);
                ShowRestart = true;
                RestartText = Strings.Get("updateBar.restartToGoBack", "Restart to Go Back");
                DismissText = Strings.Get("updateBar.later", "Later");
                break;
            case UpdateState.Ready when automatic:
                Message = Strings.Text("updateBar.recastIsReadyItWill", "Recast {0} is ready. It will be installed when you close Recast.", version);
                ShowRestart = ShowWhatsNew = true;
                RestartText = Strings.Get("updateBar.restartNow", "Restart Now");
                break;
            case UpdateState.Ready:
                Message = Strings.Text("updateBar.recastIsReadyToInstall", "Recast {0} is ready to install.", version);
                ShowRestart = ShowWhatsNew = true;
                DismissText = Strings.Get("updateBar.later", "Later");
                break;
            case UpdateState.UpToDate:
                Message = string.IsNullOrEmpty(_updates.CurrentVersion)
                    ? Strings.Get("updateBar.youHaveTheNewestVersion", "You have the newest version of Recast.")
                    : Strings.Text("updateBar.youHaveTheNewestVersion2", "You have the newest version of Recast ({0}).", _updates.CurrentVersion);
                break;
            case UpdateState.NotInstalled:
                Message = Strings.Text("updateBar.thisCopyOfRecastWasnt", "This copy of Recast wasn't installed, so it can't update itself. To get updates, {0}.", UpdateDownload.HowToInstall());
                ShowReleases = true;
                break;
            case UpdateState.Failed:
                Message = _updates.Error ?? Strings.Get("updateBar.couldntCheckForUpdates", "Couldn't check for updates.");
                ShowTryAgain = true;
                break;
            case UpdateState.Updated:
                Message = Strings.Text("updateBar.recastHasBeenUpdatedTo", "Recast has been updated to {0}.", version);
                ShowWhatsNew = true;
                break;
            default:
                Message = string.Empty;
                break;
        }

        IsVisible = _updates.State != UpdateState.None && !_updates.Dismissed;
    }

    /// <summary>" What's changed: ..." from a test build's note, or nothing.</summary>
    private static string Changed(TestBuild build) =>
        string.IsNullOrWhiteSpace(build.Note) ? string.Empty : Strings.Text("updateBar.whatsChanged", " What's changed: {0}", build.Note);

    private static string Capitalised(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0], System.Globalization.CultureInfo.CurrentCulture) + text[1..];
}
