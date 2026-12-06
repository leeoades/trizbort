using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Shouldly;
using Trizbort.Domain.AppSettings;
using Trizbort.Updates;

namespace Trizbort.Core.Tests;

/// <summary>
///   Recast updating itself (Lee, 26 Nov 2026): "Notify me and let me choose when to download", "Download but let me
///   control when to update", "Update for me". Nothing is installed without the user saying so or Recast closing.
/// </summary>
[TestFixture]
public class UpdateCoordinatorTests
{
  private sealed class FakeUpdater : IAppUpdater
  {
    public bool CanUpdate { get; set; } = true;
    public string CurrentVersion { get; set; } = "0.15.0-beta";
    public AppUpdate Downloaded { get; set; }
    public AppUpdate Online { get; set; }
    public Exception CheckFails { get; set; }
    public Exception DownloadFails { get; set; }
    public List<AppUpdate> DownloadedUpdates { get; } = new();
    public List<(AppUpdate Update, bool Reopen)> Installed { get; } = new();

    /// <summary>The last full release, offered when going back.</summary>
    public AppUpdate LastFullRelease { get; set; }
    public List<(bool Betas, bool GoBack)> Checks { get; } = new();

    /// <summary>Checks that answer only when the test says: each check takes the next one, while there are any.</summary>
    public Queue<TaskCompletionSource<AppUpdate>> Slow { get; } = new();

    public Task<AppUpdate> CheckAsync(bool betas, bool goBack = false, CancellationToken cancel = default)
    {
      Checks.Add((betas, goBack));
      if (Slow.Count > 0) return Slow.Dequeue().Task;
      if (CheckFails != null) return Task.FromException<AppUpdate>(CheckFails);
      return Task.FromResult(goBack ? LastFullRelease : Online);
    }

    public Task DownloadAsync(AppUpdate update, Action<int> progress, CancellationToken cancel = default)
    {
      if (DownloadFails != null) return Task.FromException(DownloadFails);
      progress(50);
      progress(100);
      DownloadedUpdates.Add(update);
      Downloaded = update;
      return Task.CompletedTask;
    }

    public void InstallWhenClosed(AppUpdate update, bool reopen) => Installed.Add((update, reopen));

    // test builds (Lee, 5 Dec 2026)
    public string Platform { get; set; } = "win-x64";
    public TestBuildIndex Index { get; set; } = new();

    /// <summary>The newest build of each pull request online, by its number.</summary>
    public Dictionary<int, AppUpdate> TestBuildsOnline { get; } = new();

    public Task<TestBuildIndex> TestBuildsAsync(CancellationToken cancel = default) => Task.FromResult(Index);

    public Task<AppUpdate> CheckTestBuildAsync(TestBuild build, CancellationToken cancel = default) =>
      Task.FromResult(TestBuildsOnline.TryGetValue(build.Pr, out var found) && found.Version != CurrentVersion ? found : null);
  }

  private FakeUpdater _updater;
  private UpdateMode _mode;
  private bool? _testVersions;
  private UpdateCoordinator _updates;

  [SetUp]
  public void SetUp()
  {
    UpdateCoordinator.JustUpdatedTo = null;
    _updater = new FakeUpdater { Online = new AppUpdate("0.16.0-beta") };
    _mode = UpdateMode.DownloadAndAsk;
    _testVersions = null;
    _updates = new UpdateCoordinator(_updater, () => _mode, () => _testVersions);
  }

  [TearDown]
  public void TearDown() => UpdateCoordinator.JustUpdatedTo = null;

  /// <summary>
  ///   The Mac test (28 Nov 2026): just after updating, Check for Updates said "You have the newest version" and the
  ///   bar went in under a second, as the start-up check, still looking, came back after it and cleared it.
  /// </summary>
  [Test]
  public async Task CheckForUpdates_WhileTheStartUpCheckIsLooking_KeepsSayingItsUpToDate()
  {
    _updater.Online = null;
    var startUp = new TaskCompletionSource<AppUpdate>();
    _updater.Slow.Enqueue(startUp);
    var starting = _updates.StartAsync();

    await _updates.CheckAsync(true);
    _updates.State.ShouldBe(UpdateState.UpToDate);

    startUp.SetResult(null);
    await starting;
    _updates.State.ShouldBe(UpdateState.UpToDate);
  }

  [Test]
  public async Task Notify_SaysANewVersionIsOut_AndDownloadsOnlyWhenAsked()
  {
    _mode = UpdateMode.Notify;
    await _updates.StartAsync();

    _updates.State.ShouldBe(UpdateState.Available);
    _updates.Update!.Version.ShouldBe("0.16.0-beta");
    _updater.DownloadedUpdates.ShouldBeEmpty();

    await _updates.DownloadAsync();
    _updates.State.ShouldBe(UpdateState.Ready);
    _updater.DownloadedUpdates.ShouldHaveSingleItem();
    _updates.OnClosing().ShouldBeFalse(); // ready, but only installed when asked
  }

  [Test]
  public async Task DownloadAndAsk_Downloads_ThenWaitsToBeAsked_InstallingOnlyAfterRestartToUpdate()
  {
    var progress = new List<int>();
    _updates.Changed += (_, _) => { if (_updates.State == UpdateState.Downloading) progress.Add(_updates.Progress); };
    await _updates.StartAsync();

    progress.ShouldContain(50);
    _updates.State.ShouldBe(UpdateState.Ready);
    _updates.InstallsOnClose.ShouldBeFalse();
    _updates.OnClosing().ShouldBeFalse();
    _updater.Installed.ShouldBeEmpty();

    _updates.RestartToUpdate();
    _updates.OnClosing().ShouldBeTrue();
    _updater.Installed.ShouldBe(new[] { (_updates.Update!, true) });
  }

  [Test]
  public async Task UpdateForMe_Downloads_AndInstallsWhenRecastCloses_WithoutReopening()
  {
    _mode = UpdateMode.Automatic;
    await _updates.StartAsync();

    _updates.State.ShouldBe(UpdateState.Ready);
    _updates.InstallsOnClose.ShouldBeTrue();
    _updates.OnClosing().ShouldBeTrue();
    _updater.Installed.ShouldHaveSingleItem().Reopen.ShouldBeFalse();
  }

  [Test]
  public async Task UpdateForMe_RestartNow_Reopens()
  {
    _mode = UpdateMode.Automatic;
    await _updates.StartAsync();
    _updates.RestartToUpdate();
    _updates.OnClosing();
    _updater.Installed.ShouldHaveSingleItem().Reopen.ShouldBeTrue();
  }

  [Test]
  public async Task NothingNew_SaysNothing_UnlessAsked()
  {
    _updater.Online = null;
    await _updates.StartAsync();
    _updates.State.ShouldBe(UpdateState.None);

    await _updates.CheckAsync(true);
    _updates.State.ShouldBe(UpdateState.UpToDate);
  }

  [Test]
  public async Task NotInstalled_NeverChecks_AndSaysWhyWhenAsked()
  {
    _updater.CanUpdate = false;
    await _updates.StartAsync();
    _updates.State.ShouldBe(UpdateState.None);

    await _updates.CheckAsync(true);
    _updates.State.ShouldBe(UpdateState.NotInstalled);
  }

  [Test]
  public async Task AFailedCheck_IsQuietAtStartUp_ButSaidWhenAsked()
  {
    _updater.CheckFails = new InvalidOperationException("no internet");
    await _updates.StartAsync();
    _updates.State.ShouldBe(UpdateState.None);

    await _updates.CheckAsync(true);
    _updates.State.ShouldBe(UpdateState.Failed);
    _updates.Error.InWords().ShouldContain("no internet");
  }

  [Test]
  public async Task AFailedDownload_SaysSo_AndInstallsNothing()
  {
    _updater.DownloadFails = new InvalidOperationException("disk full");
    await _updates.StartAsync();
    _updates.State.ShouldBe(UpdateState.Failed);
    _updates.Error.InWords().ShouldContain("0.16.0-beta");
    _updates.OnClosing().ShouldBeFalse();
  }

  [Test]
  public async Task AnUpdateDownloadedLastTime_IsReadyStraightAway()
  {
    _updater.Downloaded = new AppUpdate("0.16.0-beta");
    _updater.Online = new AppUpdate("0.16.0-beta");
    await _updates.StartAsync();

    _updates.State.ShouldBe(UpdateState.Ready);
    _updater.DownloadedUpdates.ShouldBeEmpty(); // not downloaded again
  }

  [Test]
  public async Task ANewerOneThanTheOneDownloaded_IsDownloaded()
  {
    _updater.Downloaded = new AppUpdate("0.16.0-beta");
    _updater.Online = new AppUpdate("0.17.0-beta");
    await _updates.StartAsync();

    _updates.State.ShouldBe(UpdateState.Ready);
    _updates.Update!.Version.ShouldBe("0.17.0-beta");
  }

  [Test]
  public async Task JustUpdated_SaysSo()
  {
    UpdateCoordinator.JustUpdatedTo = "0.16.0-beta";
    _updater.Online = null;
    await _updates.StartAsync();

    _updates.State.ShouldBe(UpdateState.Updated);
    _updates.Update!.Version.ShouldBe("0.16.0-beta");
  }

  [Test]
  public async Task Later_PutsTheBarAway_TheUpdateStaysDownloaded()
  {
    await _updates.StartAsync();
    _updates.Dismiss();
    _updates.Dismissed.ShouldBeTrue();
    _updates.State.ShouldBe(UpdateState.Ready);
    _updater.Downloaded.ShouldNotBeNull();
  }

  [Test]
  public void TheDefault_IsDownloadButLetMeChoose()
  {
    new ApplicationSettings().Updates.ShouldBe(UpdateMode.DownloadAndAsk);
  }

  // Get test versions (Lee, 26 Nov 2026)

  [TestCase("0.16.0-beta.2", true)]
  [TestCase("1.0.0", false)]
  public async Task TestVersions_NotChosen_GoByTheVersionRunning(string running, bool betas)
  {
    // a tester on a beta gets the full release when it's out, and then only full releases
    _updater.CurrentVersion = running;
    await _updates.StartAsync();
    _updater.Checks.ShouldBe(new[] { (betas, false) });
  }

  [TestCase(true, "1.0.0", true)]
  [TestCase(false, "0.16.0-beta.2", false)]
  public async Task TestVersions_Chosen_AreWhatsAskedFor(bool chosen, string running, bool betas)
  {
    _testVersions = chosen;
    _updater.CurrentVersion = running;
    await _updates.StartAsync();
    _updater.Checks.ShouldBe(new[] { (betas, false) });
  }

  [Test]
  public void TestVersion_IsOneWithAPreReleasePart()
  {
    UpdateCoordinator.IsTestVersion("0.16.0-beta").ShouldBeTrue();
    UpdateCoordinator.IsTestVersion("1.0.0").ShouldBeFalse();
    UpdateCoordinator.IsTestVersion(null).ShouldBeFalse();
  }

  [Test]
  public async Task GoingBack_FromATestVersion_DownloadsTheLastFullRelease_ForRestart()
  {
    _testVersions = false;
    _updater.CurrentVersion = "1.1.0-beta.2";
    _updater.LastFullRelease = new AppUpdate("1.0.0", null, true);

    (await _updates.GoBackAsync()).ShouldBeTrue();
    _updater.Checks.ShouldBe(new[] { (false, true) });
    _updates.State.ShouldBe(UpdateState.Ready);
    _updates.Update!.GoesBack.ShouldBeTrue();

    _updates.RestartToUpdate();
    _updates.OnClosing().ShouldBeTrue();
    _updater.Installed.ShouldBe(new[] { (_updater.LastFullRelease, true) });
  }

  [Test]
  public async Task GoingBack_WithNoFullReleaseToGoBackTo_SaysSo()
  {
    _updater.CurrentVersion = "0.16.0-beta";
    _updater.LastFullRelease = null;
    (await _updates.GoBackAsync()).ShouldBeFalse();
    _updates.State.ShouldBe(UpdateState.None);
    _updater.DownloadedUpdates.ShouldBeEmpty();
  }

  // ---- test builds of fixes (Lee, 5 Dec 2026)

  private static TestBuild Fix(int pr, int build, string state = TestBuilds.Testing, params string[] platforms) => new()
  {
    Pr = pr, Build = build, Title = "Lamp", Base = "0.18.0-beta", State = state,
    Version = TestBuilds.VersionOf("0.18.0-beta", pr, build),
    Platforms = platforms.Length > 0 ? platforms.ToList() : new List<string> { "win-x64", "linux-x64" }
  };

  [Test]
  public void TestBuildVersions_SayTheirPullRequestBuildAndRelease_AndSortAfterIt()
  {
    TestBuilds.VersionOf("0.18.0-beta", 123, 2).ShouldBe("0.18.0-beta.pr123.2");
    TestBuilds.VersionOf("1.0.0", 7, 1).ShouldBe("1.0.0-pr7.1");
    TestBuilds.PrOf("0.18.0-beta.pr123.2").ShouldBe(123);
    TestBuilds.BuildOf("0.18.0-beta.pr123.2").ShouldBe(2);
    TestBuilds.BaseOf("0.18.0-beta.pr123.2").ShouldBe("0.18.0-beta");
    TestBuilds.BaseOf("1.0.0-pr7.1").ShouldBe("1.0.0");
    TestBuilds.PrOf("0.18.0-beta").ShouldBeNull();
    TestBuilds.PrOf("0.18.0-beta.2").ShouldBeNull();

    TestBuilds.Compare("0.18.0-beta", "0.18.0-beta.pr123.1").ShouldBeLessThan(0);
    TestBuilds.Compare("0.18.0-beta.pr123.1", "0.18.0-beta.pr123.2").ShouldBeLessThan(0);
    TestBuilds.Compare("0.18.0-beta.pr123.9", "0.18.0-beta.pr123.10").ShouldBeLessThan(0);
    TestBuilds.Compare("0.18.0-beta.pr123.2", "0.18.1-beta").ShouldBeLessThan(0);
    TestBuilds.Compare("0.18.0-beta", "0.18.0").ShouldBeLessThan(0);
    TestBuilds.Compare("0.18.0", "0.18.0").ShouldBe(0);
    TestBuilds.Compare("0.19.0-beta", "0.18.0-beta.pr123.2").ShouldBeGreaterThan(0);
  }

  [Test]
  public void TheList_IsRead_AndABadOneIsEmpty()
  {
    var index = TestBuilds.Parse("""
      {"feedbackEmail": "lee@example.com", "builds": [
        {"pr": 123, "title": "Lamp", "build": 2, "version": "0.18.0-beta.pr123.2", "state": "testing",
         "feed": "https://example.com/pr-123/", "platforms": ["win-x64"], "built": "2026-12-05T10:00:00Z"}]}
      """);
    index.FeedbackEmail.ShouldBe("lee@example.com");
    var build = index.Builds.ShouldHaveSingleItem();
    build.IsTesting.ShouldBeTrue();
    build.RunsOn("win-x64").ShouldBeTrue();
    build.RunsOn("osx-arm64").ShouldBeFalse();
    build.Channel("win-x64").ShouldBe("pr123-win-x64");

    TestBuilds.Parse("not json").Builds.ShouldBeEmpty();
    TestBuilds.Parse(null).Builds.ShouldBeEmpty();
  }

  [Test]
  public async Task TheTestVersionsList_IsThoseBeingTestedOnThisComputer()
  {
    _updater.Index.Builds.Add(Fix(1, 1));
    _updater.Index.Builds.Add(Fix(2, 1, TestBuilds.Merged));
    _updater.Index.Builds.Add(Fix(3, 1, TestBuilds.Testing, "osx-arm64"));
    (await _updates.ListTestBuildsAsync()).Select(build => build.Pr).ShouldBe(new[] { 1 });
  }

  [Test]
  public async Task TryingATestBuild_DownloadsIt_ForRestartToUpdate()
  {
    var fix = Fix(123, 2);
    _updater.TestBuildsOnline[123] = new AppUpdate(fix.Version);

    (await _updates.TryTestBuildAsync(fix)).ShouldBeTrue();
    _updates.State.ShouldBe(UpdateState.Ready);
    _updates.Update!.Build.ShouldBe(fix);
    _updates.Update.GoesBack.ShouldBeFalse();

    _updates.RestartToUpdate();
    _updates.OnClosing().ShouldBeTrue();
    _updater.Installed.ShouldHaveSingleItem().Update.Version.ShouldBe("0.18.0-beta.pr123.2");
  }

  [Test]
  public async Task OnATestBuild_ANewerBuildOfIt_IsOffered_AsAnyUpdateIs()
  {
    _updater.CurrentVersion = "0.18.0-beta.pr123.1";
    _updater.Index.Builds.Add(Fix(123, 2));
    _updater.TestBuildsOnline[123] = new AppUpdate("0.18.0-beta.pr123.2");
    _updater.Online = new AppUpdate("0.19.0-beta"); // the normal version isn't looked at

    await _updates.StartAsync();
    _updates.OnTestBuild.ShouldBeTrue();
    _updates.TestBuild!.Pr.ShouldBe(123);
    _updates.State.ShouldBe(UpdateState.Ready);
    _updates.Update!.Version.ShouldBe("0.18.0-beta.pr123.2");
    _updates.Update.Build!.Build.ShouldBe(2);
    _updater.Checks.ShouldBeEmpty();
  }

  [Test]
  public async Task OnATestBuild_ThatsTheNewest_NothingIsOffered()
  {
    _updater.CurrentVersion = "0.18.0-beta.pr123.2";
    _updater.Index.Builds.Add(Fix(123, 2));
    _updater.TestBuildsOnline[123] = new AppUpdate("0.18.0-beta.pr123.2");
    await _updates.CheckAsync(true);
    _updates.State.ShouldBe(UpdateState.UpToDate);
  }

  [Test]
  public async Task OnceItsMerged_TheReleaseWithTheFix_IsOffered_NotTheOneItWasBuiltOn()
  {
    _updater.CurrentVersion = "0.18.0-beta.pr123.2";
    _updater.Index.Builds.Add(Fix(123, 2, TestBuilds.Merged));

    // the release it was built on (older): not offered, it hasn't the fix
    _updater.LastFullRelease = new AppUpdate("0.18.0-beta", null, true);
    await _updates.CheckAsync(true);
    _updates.State.ShouldBe(UpdateState.UpToDate);
    _updater.Checks.ShouldBe(new[] { (true, true) });

    // the next release: offered as any update
    _updater.LastFullRelease = new AppUpdate("0.19.0-beta");
    await _updates.CheckAsync(false);
    _updates.State.ShouldBe(UpdateState.Ready);
    _updates.Update!.Version.ShouldBe("0.19.0-beta");
    _updates.Update.GoesBack.ShouldBeFalse();
  }

  [Test]
  public async Task OnceItsClosed_GoingBackToTheNormalVersion_IsAskedFirst()
  {
    _mode = UpdateMode.Automatic;
    _updater.CurrentVersion = "0.18.0-beta.pr123.2";
    _updater.Index.Builds.Add(Fix(123, 2, TestBuilds.Closed));
    _updater.LastFullRelease = new AppUpdate("0.18.0-beta", null, true);

    await _updates.CheckAsync(false);
    _updates.State.ShouldBe(UpdateState.Available);
    _updates.Update!.GoesBack.ShouldBeTrue();
    _updater.DownloadedUpdates.ShouldBeEmpty();
  }

  [Test]
  public async Task BackToTheNormalVersion_DownloadsTheNewestRelease_ForRestartToGoBack()
  {
    _updater.CurrentVersion = "0.18.0-beta.pr123.2";
    _updater.LastFullRelease = new AppUpdate("0.18.0-beta", null, true);
    (await _updates.LeaveTestBuildAsync()).ShouldBeTrue();
    _updates.State.ShouldBe(UpdateState.Ready);
    _updates.Update!.GoesBack.ShouldBeTrue();
    _updater.Checks.ShouldBe(new[] { (true, true) });

    _updater.CurrentVersion = "0.18.0-beta";
    (await _updates.LeaveTestBuildAsync()).ShouldBeFalse(); // not on one
  }
}
