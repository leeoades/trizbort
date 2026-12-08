using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Avalonia.Views.Dialogs;
using Trizbort.Domain.AppSettings;
using Trizbort.Updates;

namespace Trizbort.Avalonia.Tests;

/// <summary>
///   Test versions of fixes (Lee, 5 Dec 2026): picked from Help > Test Versions, followed to their newer builds, with
///   a note in the update bar while one's running, and feedback posted on GitHub or emailed.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TestVersionsTests
{
    private sealed class FakeUpdater : IAppUpdater
    {
        public bool CanUpdate { get; set; } = true;
        public string? CurrentVersion { get; set; } = "0.18.0-beta";
        public AppUpdate? Downloaded { get; set; }
        public AppUpdate? Release { get; set; }
        public TestBuildIndex Index { get; } = new();
        public Dictionary<int, AppUpdate> Online { get; } = new();
        public Exception? ListFails { get; set; }
        public string? Platform => "win-x64";

        public Task<AppUpdate?> CheckAsync(bool betas, bool goBack = false, CancellationToken cancel = default) =>
            Task.FromResult(Release);

        public Task DownloadAsync(AppUpdate update, Action<int> progress, CancellationToken cancel = default)
        {
            Downloaded = update;
            return Task.CompletedTask;
        }

        public void InstallWhenClosed(AppUpdate update, bool reopen)
        {
        }

        public Task<TestBuildIndex> TestBuildsAsync(CancellationToken cancel = default) =>
            ListFails != null ? Task.FromException<TestBuildIndex>(ListFails) : Task.FromResult(Index);

        public Task<AppUpdate?> CheckTestBuildAsync(TestBuild build, CancellationToken cancel = default) =>
            Task.FromResult(Online.TryGetValue(build.Pr, out var found) && found.Version != CurrentVersion ? found : null);
    }

    private FakeUpdater _updater = null!;
    private UpdateCoordinator _updates = null!;
    private int _feedback;

    private static TestBuild Fix(int pr, int build, string title = "Notes: align lists too") => new()
    {
        Pr = pr, Build = build, Title = title, Note = "Tables move too", Base = "0.18.0-beta",
        Version = TestBuilds.VersionOf("0.18.0-beta", pr, build), Platforms = new List<string> { "win-x64" },
        Issue = "https://github.com/leeoades/trizbort/issues/77", Page = $"https://github.com/leeoades/trizbort/pull/{pr}",
        Built = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc)
    };

    private UpdateBarViewModel Bar() =>
        new(_updates, _ => Task.CompletedTask, () => { }, () =>
        {
            _feedback++;
            return Task.CompletedTask;
        });

    [SetUp]
    public void SetUp()
    {
        UpdateCoordinator.JustUpdatedTo = null;
        _updater = new FakeUpdater();
        _updates = new UpdateCoordinator(_updater, () => UpdateMode.DownloadAndAsk);
        _feedback = 0;
    }

    [AvaloniaTest]
    public async Task TheList_ShowsTheFixesToTry_AndTryItDownloadsOne()
    {
        _updater.Index.Builds.Add(Fix(123, 2));
        _updater.Online[123] = new AppUpdate("0.18.0-beta.pr123.2");
        var vm = new TestVersionsViewModel(_updates);
        await vm.LoadAsync();

        vm.HasStatus.ShouldBeFalse();
        var row = vm.Builds.ShouldHaveSingleItem();
        row.Title.ShouldBe("Notes: align lists too");
        row.Details.ShouldStartWith("Build 2, ");
        row.Link!.ToString().ShouldBe("https://github.com/leeoades/trizbort/issues/77");
        vm.CanTry.ShouldBeFalse();
        vm.Selected = row;
        vm.CanTry.ShouldBeTrue();

        await vm.TryAsync();
        _updates.State.ShouldBe(UpdateState.Ready);
        var bar = Bar();
        bar.Message.ShouldBe("Test build 2 of “Notes: align lists too” is ready to try. What's changed: Tables move too");
        bar.ShowRestart.ShouldBeTrue();
    }

    [AvaloniaTest]
    public async Task TheList_SaysWhenThereAreNone_OrItCantBeRead()
    {
        var vm = new TestVersionsViewModel(_updates);
        await vm.LoadAsync();
        vm.Status.ShouldBe("There are no test versions for this computer just now.");

        _updater.ListFails = new HttpRequestException("offline");
        await vm.LoadAsync();
        vm.Status.ShouldBe("Couldn't read the list of test versions: offline");
    }

    [AvaloniaTest]
    public async Task OnATestVersion_TheBarSaysWhich_WithFeedbackAndGoingBack()
    {
        _updater.CurrentVersion = "0.18.0-beta.pr123.2";
        _updater.Index.Builds.Add(Fix(123, 2));
        var bar = Bar();
        await _updates.StartAsync();

        bar.IsVisible.ShouldBeTrue();
        bar.Message.ShouldBe("You're trying a test version: test build 2 of “Notes: align lists too”.");
        bar.ShowFeedback.ShouldBeTrue();
        bar.ShowLeaveTest.ShouldBeTrue();
        await bar.FeedbackCommand.ExecuteAsync(null);
        _feedback.ShouldBe(1);

        bar.DismissCommand.Execute(null);
        bar.IsVisible.ShouldBeFalse();

        // Back to the Normal Version
        _updater.Release = new AppUpdate("0.18.0-beta");
        await bar.LeaveTestCommand.ExecuteAsync(null);
        bar.IsVisible.ShouldBeTrue();
        bar.Message.ShouldBe("Recast 0.18.0-beta, the normal version, is ready to go back to.");
        bar.RestartText.ShouldBe("Restart to Go Back");
    }

    /// <summary>
    ///   Just updated to a test version: one message saying so, not "Recast is now ..." and then "You're trying ..."
    ///   coming back under it when that's hidden (Lee, 7 Dec 2026).
    /// </summary>
    [AvaloniaTest]
    public async Task JustUpdatedToATestVersion_TheBarSaysSoOnce()
    {
        _updater.CurrentVersion = "0.18.0-beta.pr123.2";
        _updater.Index.Builds.Add(Fix(123, 2));
        UpdateCoordinator.JustUpdatedTo = "0.18.0-beta.pr123.2";
        try
        {
            var bar = Bar();
            await _updates.StartAsync();

            bar.IsVisible.ShouldBeTrue();
            bar.Message.ShouldBe("Recast is now test build 2 of “Notes: align lists too”. Try it, then say how it went.");
            bar.ShowWhatsNew.ShouldBeTrue();
            bar.ShowFeedback.ShouldBeTrue();
            bar.ShowLeaveTest.ShouldBeTrue();

            bar.ShowTestLabel.ShouldBeFalse("the bar says it");
            bar.DismissCommand.Execute(null);
            bar.IsVisible.ShouldBeFalse("nothing is left underneath");
            // Lee, 8 Dec 2026: hidden, the status bar still says so, and opens Help > Test Versions
            bar.ShowTestLabel.ShouldBeTrue();
            bar.TestLabel.ShouldBe("Test build 2");
        }
        finally
        {
            UpdateCoordinator.JustUpdatedTo = null;
        }
    }

    [AvaloniaTest]
    public async Task OnATestVersion_ItsNextBuild_IsOffered()
    {
        _updater.CurrentVersion = "0.18.0-beta.pr123.1";
        _updater.Index.Builds.Add(Fix(123, 2));
        _updater.Online[123] = new AppUpdate("0.18.0-beta.pr123.2");
        var bar = Bar();
        await _updates.StartAsync();
        bar.Message.ShouldBe("Test build 2 of “Notes: align lists too” is ready to try. What's changed: Tables move too");
    }

    [AvaloniaTest]
    public void Feedback_SaysHowItWent_WithTheDetails_ForGitHubOrEmail()
    {
        var vm = new TestFeedbackViewModel(Fix(123, 2), "0.18.0-beta.pr123.2", "lee@example.com");
        vm.StillAProblem = true;
        vm.Words = "Tables still sit on the left.";

        vm.Report.ShouldStartWith("**Test version feedback:** still a problem");
        vm.Report.ShouldContain("Tables still sit on the left.");
        vm.Report.ShouldContain("Build 2 of #123 (0.18.0-beta.pr123.2)");
        vm.Page.ShouldBe("https://github.com/leeoades/trizbort/issues/77");
        vm.CanPost.ShouldBeTrue();
        vm.MailTo.ShouldStartWith("mailto:lee@example.com?subject=Test%20version%20feedback%3A%20%23123%20build%202&body=");

        var noEmail = new TestFeedbackViewModel(null, "0.18.0-beta.pr9.1", null);
        noEmail.CanEmail.ShouldBeFalse();
        noEmail.CanPost.ShouldBeFalse();
        noEmail.Report.ShouldContain("Recast 0.18.0-beta.pr9.1");
    }

    [AvaloniaTest]
    public async Task TheDialogs_Open()
    {
        _updater.Index.Builds.Add(Fix(123, 2));
        var vm = new TestVersionsViewModel(_updates);
        await vm.LoadAsync();
        var dialog = new TestVersionsDialog { DataContext = vm };
        dialog.Show();
        dialog.FindControl<ListBox>("BuildList")!.ItemCount.ShouldBe(1);
        dialog.FindControl<Border>("NotInstalledBanner")!.IsVisible.ShouldBeFalse();
        dialog.Close();

        // a copy that wasn't installed: says so across the top (Lee, 6 Dec 2026)
        _updater.CanUpdate = false;
        var notInstalled = new TestVersionsDialog { DataContext = new TestVersionsViewModel(_updates) };
        notInstalled.Show();
        notInstalled.FindControl<Border>("NotInstalledBanner")!.IsVisible.ShouldBeTrue();
        notInstalled.FindControl<Button>("TryButton")!.IsEnabled.ShouldBeFalse();
        notInstalled.Close();

        var feedback = new TestFeedbackDialog { DataContext = new TestFeedbackViewModel(Fix(123, 2), "0.18.0-beta.pr123.2", null) };
        feedback.Show();
        feedback.FindControl<Button>("EmailButton")!.IsVisible.ShouldBeFalse();
        feedback.Close();
    }
}
