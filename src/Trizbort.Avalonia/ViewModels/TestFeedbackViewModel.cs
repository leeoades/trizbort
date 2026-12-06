using System.Runtime.InteropServices;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Updates;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>
///   How's this test version? (Lee, 5 Dec 2026): fixed, still a problem or something else, in the tester's own words,
///   with the details a developer would otherwise ask for, posted on the bug's page on GitHub or emailed. Nothing is
///   sent by Recast itself: the tester's browser or email program sends it, so there's no server to run.
/// </summary>
public sealed partial class TestFeedbackViewModel : ObservableObject
{
    private readonly TestBuild? _build;
    private readonly string _version;
    private readonly string? _email;

    /// <param name="build">The test build running, as the list has it (null when it's not on the list).</param>
    /// <param name="version">The version running.</param>
    /// <param name="email">Where to email it, from the list; null for no email.</param>
    public TestFeedbackViewModel(TestBuild? build, string version, string? email)
    {
        _build = build;
        _version = version;
        _email = email;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Report))]
    private bool _fixed = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Report))]
    private bool _stillAProblem;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Report))]
    private bool _somethingElse;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Report))]
    private string _words = string.Empty;

    // one of the three, as the radio buttons are
    partial void OnFixedChanged(bool value)
    {
        if (!value) return;
        StillAProblem = false;
        SomethingElse = false;
    }

    partial void OnStillAProblemChanged(bool value)
    {
        if (!value) return;
        Fixed = false;
        SomethingElse = false;
    }

    partial void OnSomethingElseChanged(bool value)
    {
        if (!value) return;
        Fixed = false;
        StillAProblem = false;
    }

    /// <summary>What they're telling us about.</summary>
    public string Title => _build?.Title ?? _version;

    /// <summary>Where to post it: the bug report, else the pull request; null when neither is known.</summary>
    public string? Page => !string.IsNullOrEmpty(_build?.Issue) ? _build!.Issue : _build?.Page;

    public bool CanPost => !string.IsNullOrEmpty(Page);

    public bool CanEmail => !string.IsNullOrWhiteSpace(_email);

    /// <summary>
    ///   What's sent. In English whatever Recast's language, as it's for the developer (who reads English) and goes on
    ///   a public page alongside other comments.
    /// </summary>
    public string Report
    {
        get
        {
            var text = new StringBuilder();
            text.AppendLine("**Test version feedback:** " + (Fixed ? "fixed" : StillAProblem ? "still a problem" : "something else"));
            text.AppendLine();
            if (!string.IsNullOrWhiteSpace(Words))
            {
                text.AppendLine(Words.Trim());
                text.AppendLine();
            }

            text.AppendLine(_build != null
                ? $"Build {_build.Build} of #{_build.Pr} ({_version})"
                : $"Recast {_version}");
            text.Append($"{RuntimeInformation.OSDescription.Trim()}, {RuntimeInformation.ProcessArchitecture}");
            return text.ToString();
        }
    }

    /// <summary>The email: to the address the list gives, with the report.</summary>
    public string? MailTo
    {
        get
        {
            if (!CanEmail) return null;
            var subject = _build != null ? $"Test version feedback: #{_build.Pr} build {_build.Build}" : "Test version feedback";
            return $"mailto:{_email!.Trim()}?subject={Uri.EscapeDataString(subject)}&body={Uri.EscapeDataString(Report)}";
        }
    }
}
