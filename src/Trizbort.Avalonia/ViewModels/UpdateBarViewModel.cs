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

    /// <summary>The language Recast will be in after it restarts (as App Settings lists it), or null.</summary>
    private string? _restartForLanguage;

    private bool _languageRestartDismissed;

    /// <param name="updates">What's happening.</param>
    /// <param name="openLink">Opens a web page.</param>
    /// <param name="closeWindow">Closes Recast's window, asking about unsaved changes as usual.</param>
    public UpdateBarViewModel(UpdateCoordinator updates, Func<string, Task> openLink, Action closeWindow)
    {
        _updates = updates;
        _openLink = openLink;
        _closeWindow = closeWindow;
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
    private Task WhatsNew() =>
        _openLink(_updates.Update is { } update ? $"{ReleasesPage}/tag/recast-v{update.Version}" : ReleasesPage);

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
        else
        {
            _updates.Dismiss();
        }
    }

    private void Refresh()
    {
        var version = _updates.Update?.Version ?? string.Empty;
        var automatic = _updates.Mode == UpdateMode.Automatic;
        ShowDownload = ShowRestart = ShowWhatsNew = ShowReleases = ShowTryAgain = ShowProgress = false;
        DismissText = "OK";
        RestartText = Strings.Get("updateBar.restartToUpdate", "Restart to Update");
        RestartTip = Strings.Get("mainWindow.closeRecastInstallTheNew",
            "Close Recast, install the new version and open it again. You're asked about unsaved changes first.");
        Progress = _updates.Progress;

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

        switch (_updates.State)
        {
            case UpdateState.Checking:
                Message = Strings.Get("updateBar.lookingForANewVersion", "Looking for a new version of Recast...");
                break;
            case UpdateState.Available:
                Message = Strings.Text("updateBar.recastIsOut", "Recast {0} is out.", version);
                ShowDownload = ShowWhatsNew = true;
                DismissText = Strings.Get("updateBar.notNow", "Not Now");
                break;
            case UpdateState.Downloading:
                Message = Strings.Text("updateBar.downloadingRecast", "Downloading Recast {0}...", version);
                ShowProgress = true;
                DismissText = Strings.Get("updateBar.hide", "Hide");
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
}
