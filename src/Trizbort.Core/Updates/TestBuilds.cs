using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace Trizbort.Updates;

/// <summary>
///   A test build of a fix waiting to be merged (Lee, 5 Dec 2026): someone reports a bug, Lee fixes it on a branch, and
///   they try the fix through Recast's own updates before it's merged. The test-build workflow builds each push to a
///   pull request labelled <c>test-build</c>, numbered 1, 2, 3, ..., and lists it in <see cref="TestBuilds.IndexUrl" />.
/// </summary>
public sealed class TestBuild
{
  /// <summary>The pull request it's built from.</summary>
  [JsonProperty("pr")]
  public int Pr { get; set; }

  /// <summary>What it fixes, for testers: the pull request's title, or the note Lee gave.</summary>
  [JsonProperty("title")]
  public string Title { get; set; }

  /// <summary>What changed in this build (its commit's first line).</summary>
  [JsonProperty("note")]
  public string Note { get; set; }

  /// <summary>The bug report it fixes (a web address), or null.</summary>
  [JsonProperty("issue")]
  public string Issue { get; set; }

  /// <summary>The pull request's page.</summary>
  [JsonProperty("page")]
  public string Page { get; set; }

  /// <summary>1 for the first build of the pull request, then 2, 3, ...</summary>
  [JsonProperty("build")]
  public int Build { get; set; }

  /// <summary>Its version, "0.18.0-beta.pr123.2".</summary>
  [JsonProperty("version")]
  public string Version { get; set; }

  /// <summary>The release it's built on, "0.18.0-beta".</summary>
  [JsonProperty("base")]
  public string Base { get; set; }

  /// <summary><see cref="TestBuilds.Testing" />, <see cref="TestBuilds.Merged" /> or <see cref="TestBuilds.Closed" />.</summary>
  [JsonProperty("state")]
  public string State { get; set; } = TestBuilds.Testing;

  /// <summary>Where its update packages are (Velopack's feed: releases.&lt;channel&gt;.json and the packages).</summary>
  [JsonProperty("feed")]
  public string Feed { get; set; }

  /// <summary>The computers it was built for: win-x64, linux-x64, osx-arm64, osx-x64.</summary>
  [JsonProperty("platforms")]
  public List<string> Platforms { get; set; } = new();

  /// <summary>When it was built.</summary>
  [JsonProperty("built")]
  public DateTime Built { get; set; }

  public bool IsTesting => string.Equals(State, TestBuilds.Testing, StringComparison.OrdinalIgnoreCase);
  public bool IsMerged => string.Equals(State, TestBuilds.Merged, StringComparison.OrdinalIgnoreCase);

  /// <summary>True when there's a package for this computer (<paramref name="platform" />, "win-x64").</summary>
  public bool RunsOn(string platform) => Platforms?.Contains(platform, StringComparer.OrdinalIgnoreCase) == true;

  /// <summary>Its Velopack channel on <paramref name="platform" />: each pull request has its own, so nobody else gets it.</summary>
  public string Channel(string platform) => TestBuilds.ChannelOf(Pr, platform);
}

/// <summary>The list of test builds, as the test-build workflow publishes it.</summary>
public sealed class TestBuildIndex
{
  /// <summary>Where testers can email feedback, or null for none (Lee chooses; nothing personal is built in).</summary>
  [JsonProperty("feedbackEmail")]
  public string FeedbackEmail { get; set; }

  [JsonProperty("builds")]
  public List<TestBuild> Builds { get; set; } = new();
}

/// <summary>Reading the test builds' list, and test builds' versions.</summary>
public static class TestBuilds
{
  /// <summary>
  ///   The list, kept by .github/workflows/test-build.yml as an asset of the "index" release of the test-builds
  ///   repository: a separate repository, as Velopack only reads a repository's ten newest releases, so test builds
  ///   among Recast's own would soon hide its real releases from everyone.
  /// </summary>
  public const string IndexUrl = "https://github.com/leeoades/Trizbort-Recast-test-builds/releases/download/index/test-builds.json";

  public const string Testing = "testing";
  public const string Merged = "merged";
  public const string Closed = "closed";

  // "0.18.0-beta.pr123.2", or on a full release "0.18.0-pr123.2"
  private static readonly Regex _testVersion = new(@"^(?<base>.+?)[.-]pr(?<pr>\d+)\.(?<build>\d+)$", RegexOptions.CultureInvariant);

  /// <summary>The list from its JSON; an empty one if it can't be read.</summary>
  public static TestBuildIndex Parse(string json)
  {
    if (string.IsNullOrWhiteSpace(json)) return new TestBuildIndex();
    try
    {
      var index = JsonConvert.DeserializeObject<TestBuildIndex>(json) ?? new TestBuildIndex();
      index.Builds = (index.Builds ?? new List<TestBuild>()).Where(build => build != null && build.Pr > 0).ToList();
      return index;
    }
    catch (JsonException)
    {
      return new TestBuildIndex();
    }
  }

  /// <summary>The test build's version for build <paramref name="build" /> of pull request <paramref name="pr" />, on <paramref name="baseVersion" />.</summary>
  public static string VersionOf(string baseVersion, int pr, int build)
  {
    var separator = baseVersion.Contains('-') ? '.' : '-';
    return baseVersion + separator + "pr" + pr + "." + build;
  }

  /// <summary>The pull request a test build's version is from, or null when it's not a test build's.</summary>
  public static int? PrOf(string version) =>
    version != null && _testVersion.Match(version) is { Success: true } match ? int.Parse(match.Groups["pr"].Value) : null;

  /// <summary>Which build of its pull request it is, or 0.</summary>
  public static int BuildOf(string version) =>
    version != null && _testVersion.Match(version) is { Success: true } match ? int.Parse(match.Groups["build"].Value) : 0;

  /// <summary>The release a test build's version is built on ("0.18.0-beta"), or the version itself.</summary>
  public static string BaseOf(string version) =>
    version != null && _testVersion.Match(version) is { Success: true } match ? match.Groups["base"].Value : version;

  /// <summary>A pull request's channel on a computer: "pr123-win-x64".</summary>
  public static string ChannelOf(int pr, string platform) => $"pr{pr}-{platform}";

  /// <summary>Semantic versions compared (SemVer 2: 0.18.0-beta &lt; 0.18.0-beta.pr1.1 &lt; 0.18.0 &lt; 0.18.1-beta).</summary>
  public static int Compare(string a, string b)
  {
    if (ReferenceEquals(a, b)) return 0;
    if (a == null) return -1;
    if (b == null) return 1;
    var (mainA, preA) = Split(a);
    var (mainB, preB) = Split(b);
    for (var i = 0; i < Math.Max(mainA.Length, mainB.Length); i++)
    {
      var x = i < mainA.Length ? mainA[i] : 0;
      var y = i < mainB.Length ? mainB[i] : 0;
      if (x != y) return x.CompareTo(y);
    }

    // a release is newer than its pre-releases
    if (preA.Length == 0 || preB.Length == 0) return Math.Sign(preB.Length.CompareTo(preA.Length));
    for (var i = 0; i < Math.Min(preA.Length, preB.Length); i++)
    {
      var numericA = long.TryParse(preA[i], out var na);
      var numericB = long.TryParse(preB[i], out var nb);
      var order = numericA && numericB ? na.CompareTo(nb)
        : numericA ? -1
        : numericB ? 1
        : string.CompareOrdinal(preA[i], preB[i]);
      if (order != 0) return Math.Sign(order);
    }

    return preA.Length.CompareTo(preB.Length);
  }

  private static (long[] Main, string[] Pre) Split(string version)
  {
    var plus = version.IndexOf('+');
    if (plus >= 0) version = version[..plus];
    var dash = version.IndexOf('-');
    var main = dash >= 0 ? version[..dash] : version;
    var pre = dash >= 0 ? version[(dash + 1)..].Split('.') : Array.Empty<string>();
    return (main.Split('.').Select(part => long.TryParse(part, out var n) ? n : 0).ToArray(), pre);
  }
}
