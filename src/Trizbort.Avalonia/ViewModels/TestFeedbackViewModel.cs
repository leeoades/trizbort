using System.Runtime.InteropServices;
using Trizbort.Updates;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>
///   Send Feedback on a test version (Lee, 7 Dec 2026): shows the version, to copy into a comment, and opens the test
///   version's page on GitHub, where the tester writes how it went. Writing it in Recast first and pasting it into
///   GitHub was too much (the first version, 5 Dec 2026). Nothing is sent by Recast itself.
/// </summary>
public sealed class TestFeedbackViewModel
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

    /// <summary>What they're telling us about.</summary>
    public string Title => _build?.Title ?? _version;

    /// <summary>
    ///   Where to comment: the test version's own page (its pull request), else the bug's; null when neither is known.
    /// </summary>
    public string? Page => !string.IsNullOrEmpty(_build?.Page) ? _build!.Page : _build?.Issue;

    public bool CanOpenPage => !string.IsNullOrEmpty(Page);

    public bool CanEmail => !string.IsNullOrWhiteSpace(_email);

    /// <summary>
    ///   The version and the computer's system, to copy into the comment. In English whatever Recast's language, as
    ///   it's for the developer and goes on a public page alongside other comments.
    /// </summary>
    public string Details =>
        (_build != null ? $"Recast {_version} (test build {_build.Build} of #{_build.Pr})" : $"Recast {_version}")
        + Environment.NewLine
        + $"{RuntimeInformation.OSDescription.Trim()}, {RuntimeInformation.ProcessArchitecture}";

    /// <summary>The email: to the address the list gives, with the details filled in.</summary>
    public string? MailTo
    {
        get
        {
            if (!CanEmail) return null;
            var subject = _build != null ? $"Test version feedback: #{_build.Pr} build {_build.Build}" : "Test version feedback";
            var body = Environment.NewLine + Environment.NewLine + Details;
            return $"mailto:{_email!.Trim()}?subject={Uri.EscapeDataString(subject)}&body={Uri.EscapeDataString(body)}";
        }
    }
}
