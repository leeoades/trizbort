using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Avalonia.Localisation;
using Trizbort.Avalonia.Services;
using Trizbort.Updates;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>
///   Help > Test Versions (Lee, 5 Dec 2026): the fixes waiting to be merged that can be tried on this computer, picked
///   from a list (no codes or branch names to type), and, on one, how to say how it went or go back.
/// </summary>
public sealed partial class TestVersionsViewModel : ObservableObject
{
    private readonly UpdateCoordinator _updates;

    public TestVersionsViewModel(UpdateCoordinator updates)
    {
        _updates = updates;
    }

    public ObservableCollection<TestBuildRow> Builds { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTry))]
    private TestBuildRow? _selected;

    /// <summary>Looking, nothing to try, or why the list couldn't be read; empty when the list shows.</summary>
    [ObservableProperty] private string _status = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTry))]
    private bool _loading;

    public bool HasStatus => !string.IsNullOrEmpty(Status);

    partial void OnStatusChanged(string value) => OnPropertyChanged(nameof(HasStatus));

    /// <summary>A test version is running.</summary>
    public bool OnTestBuild => _updates.OnTestBuild;

    /// <summary>Which test version is running.</summary>
    public string Running => _updates.TestBuild is { } build
        ? Strings.Text("testVersions.youreTrying", "You're trying build {0} of “{1}”.", build.Build, build.Title ?? $"#{build.Pr}")
        : Strings.Text("testVersions.youreTryingVersion", "You're trying a test version ({0}).", _updates.CurrentVersion ?? string.Empty);

    /// <summary>This copy can change version (it was installed).</summary>
    public bool CanUpdate => _updates.CanUpdate;

    public bool CannotUpdate => !CanUpdate;

    /// <summary>How to get a copy that can: it has to be installed.</summary>
    public string NotInstalled => Strings.Text("testVersions.thisCopyWasntInstalled",
        "This copy of Recast wasn't installed, so it can't change to a test version. To try them, {0}.", UpdateDownload.HowToInstall());

    public bool CanTry => Selected != null && !Selected.IsRunning && CanUpdate && !Loading;

    /// <summary>Reads the list (each time the window opens, so it's never stale).</summary>
    public async Task LoadAsync()
    {
        var chosen = Selected?.Build.Pr;
        Loading = true;
        Status = Strings.Get("testVersions.looking", "Looking for test versions...");
        Builds.Clear();
        try
        {
            var builds = await _updates.ListTestBuildsAsync();
            foreach (var build in builds) Builds.Add(new TestBuildRow(build, build.Pr == _updates.TestBuildPr &&
                                                                          build.Build == TestBuilds.BuildOf(_updates.CurrentVersion)));
            Selected = Builds.FirstOrDefault(row => row.Build.Pr == chosen);
            Status = Builds.Count == 0
                ? Strings.Get("testVersions.noneJustNow", "There are no test versions for this computer just now.")
                : string.Empty;
        }
        catch (Exception ex)
        {
            Status = Strings.Text("testVersions.couldntRead", "Couldn't read the list of test versions: {0}", ex.Message);
        }
        finally
        {
            Loading = false;
            OnPropertyChanged(nameof(Running));
        }
    }

    /// <summary>
    ///   Try It: downloads the chosen test version; the bar under the toolbar shows it coming, then offers Restart to
    ///   Update.
    /// </summary>
    public Task TryAsync() => Selected is { } row && CanTry ? _updates.TryTestBuildAsync(row.Build) : Task.CompletedTask;

    /// <summary>Back to the Normal Version: the newest release, downloaded; then Restart to Go Back.</summary>
    public Task LeaveAsync() => _updates.LeaveTestBuildAsync();
}

/// <summary>A test version in the list.</summary>
public sealed class TestBuildRow
{
    public TestBuildRow(TestBuild build, bool isRunning)
    {
        Build = build;
        IsRunning = isRunning;
    }

    public TestBuild Build { get; }

    /// <summary>It's the one running.</summary>
    public bool IsRunning { get; }

    public string Title => string.IsNullOrWhiteSpace(Build.Title) ? $"#{Build.Pr}" : Build.Title;

    /// <summary>"Build 3, 5 Dec 2026", and "(running)" for the one running.</summary>
    public string Details =>
        Strings.Text("testVersions.buildOn", "Build {0}, {1}", Build.Build,
            Build.Built == default ? string.Empty : Build.Built.ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture))
        + (IsRunning ? Strings.Get("testVersions.running", " (the one you have)") : string.Empty);

    /// <summary>What changed in this build.</summary>
    public string Note => Build.Note ?? string.Empty;

    public bool HasNote => !string.IsNullOrWhiteSpace(Build.Note);

    /// <summary>The bug it fixes, or the pull request, to read more.</summary>
    public Uri? Link => Uri.TryCreate(!string.IsNullOrEmpty(Build.Issue) ? Build.Issue : Build.Page, UriKind.Absolute, out var link)
        ? link
        : null;

    public bool HasLink => Link != null;
}
