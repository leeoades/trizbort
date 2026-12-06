using System.Net.Http;
using System.Runtime.InteropServices;
using Trizbort.Updates;
using Velopack;
using Velopack.Sources;

namespace Trizbort.Avalonia.Services;

/// <summary>
///   Updates Recast from its GitHub releases with Velopack (Lee, 26 Nov 2026). Each release carries Velopack's
///   packages beside the zips (release.yml); an installed copy finds the newest for its own platform (its channel):
///   betas too, or full releases only, as Get test versions says; or, going back, the last full release.
/// </summary>
public sealed class VelopackUpdater : IAppUpdater
{
    public const string Repository = "https://github.com/leeoades/trizbort";

    /// <summary>For testing: a folder of vpk's output to update from instead of GitHub.</summary>
    public const string TestFolderVariable = "TRIZBORT_UPDATES_FROM";

    private readonly UpdateManager? _manager;

    // the manager that found the update last checked for: it downloads it too
    private UpdateManager? _checked;

    public VelopackUpdater()
    {
        try
        {
            _manager = new UpdateManager(Source(true));
        }
        catch (Exception)
        {
            // a build, or a copy run from a folder: it can't update itself
            _manager = null;
        }
    }

    public bool CanUpdate => _manager?.IsInstalled == true;

    public string? CurrentVersion => CanUpdate ? _manager!.CurrentVersion?.ToString() : null;

    public AppUpdate? Downloaded =>
        CanUpdate && _manager!.UpdatePendingRestart is { } asset ? new AppUpdate(asset.Version.ToString(), asset) : null;

    /// <summary>GitHub's releases (betas too, or not), or a folder of vpk's output when testing.</summary>
    private static IUpdateSource Source(bool betas)
    {
        var folder = Environment.GetEnvironmentVariable(TestFolderVariable);
        return string.IsNullOrWhiteSpace(folder)
            ? new GithubSource(Repository, null, betas, null)
            : new SimpleFileSource(new DirectoryInfo(folder));
    }

    /// <summary>
    ///   This computer, as the release channels name it. Only used for test builds: a normal copy keeps to the channel
    ///   it was installed from, as before.
    /// </summary>
    public string? Platform
    {
        get
        {
            var arch = RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.X64 => "x64",
                Architecture.Arm64 => "arm64",
                _ => null
            };
            if (arch == null) return null;
            if (OperatingSystem.IsWindows()) return "win-" + arch;
            if (OperatingSystem.IsMacOS()) return "osx-" + arch;
            return OperatingSystem.IsLinux() ? "linux-" + arch : null;
        }
    }

    // a test build's channel is its pull request's: its normal channel is named to go back to, or on to the release
    private string? NormalChannel => TestBuilds.PrOf(CurrentVersion) != null ? Platform : null;

    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public async Task<TestBuildIndex> TestBuildsAsync(CancellationToken cancel = default)
    {
        var json = await _http.GetStringAsync(TestBuilds.IndexUrl, cancel).ConfigureAwait(false);
        return TestBuilds.Parse(json);
    }

    public async Task<AppUpdate?> CheckTestBuildAsync(TestBuild build, CancellationToken cancel = default)
    {
        if (!CanUpdate || Platform is not { } platform || string.IsNullOrEmpty(build.Feed)) return null;
        var feed = build.Feed.EndsWith('/') ? build.Feed : build.Feed + "/";
        // its own channel, so only those who chose it get it; downgrade allowed, as choosing it is going to it
        var manager = new UpdateManager(new SimpleWebSource(feed),
            new UpdateOptions { ExplicitChannel = build.Channel(platform), AllowVersionDowngrade = true });
        var info = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
        cancel.ThrowIfCancellationRequested();
        if (info == null) return null;
        _checked = manager;
        return new AppUpdate(info.TargetFullRelease.Version.ToString(), info, info.IsDowngrade, build);
    }

    public async Task<AppUpdate?> CheckAsync(bool betas, bool goBack = false, CancellationToken cancel = default)
    {
        if (!CanUpdate) return null;
        var manager = new UpdateManager(Source(betas),
            new UpdateOptions { AllowVersionDowngrade = goBack, ExplicitChannel = NormalChannel });
        var info = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
        cancel.ThrowIfCancellationRequested();
        if (info == null) return null;
        _checked = manager;
        return new AppUpdate(info.TargetFullRelease.Version.ToString(), info, info.IsDowngrade);
    }

    public Task DownloadAsync(AppUpdate update, Action<int> progress, CancellationToken cancel = default)
    {
        if (!CanUpdate || update.Handle is not UpdateInfo info) return Task.CompletedTask;
        return (_checked ?? _manager!).DownloadUpdatesAsync(info, progress, cancel);
    }

    public void InstallWhenClosed(AppUpdate update, bool reopen)
    {
        if (!CanUpdate) return;
        var asset = update.Handle switch
        {
            UpdateInfo info => info.TargetFullRelease,
            VelopackAsset downloaded => downloaded,
            _ => null
        };
        // Velopack waits for Recast to close, installs it quietly, and opens it again after Restart to Update
        _manager!.WaitExitThenApplyUpdates(asset, true, reopen, Array.Empty<string>());
    }
}
