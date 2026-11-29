using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Trizbort.Localisation;

/// <summary>
///   The app's text in the chosen language (language packs, Lee 29 Nov 2026). Every piece of text has a key
///   ("command.file.save", "appSettings.general"); its English (UK) text is built in (lang/en-GB.json, embedded), and a
///   downloaded language pack (lang/&lt;code&gt;.json) replaces what it translates. Text a pack leaves out stays in
///   English. The language is chosen in App Settings and used from the next start.
/// </summary>
public static class Strings
{
  /// <summary>The language the app is written in, built in: every other language is a download.</summary>
  public const string SourceLanguage = "en-GB";

  private static readonly Lazy<LanguagePack> _builtIn = new(() => LoadEmbedded("Trizbort.lang.en-GB.json"));
  private static readonly Lazy<IReadOnlyList<LanguageInfo>> _available = new(LoadAvailable);
  private static readonly ConcurrentDictionary<string, string> _asked = new(StringComparer.Ordinal);
  private static LanguagePack _pack;

  /// <summary>The built-in English (UK) text.</summary>
  public static LanguagePack BuiltIn => _builtIn.Value;

  /// <summary>The language in use: <see cref="SourceLanguage" /> unless a pack is.</summary>
  public static string Language => _pack?.Language ?? SourceLanguage;

  /// <summary>The languages there are packs for (lang/languages.json, embedded), English (UK) first.</summary>
  public static IReadOnlyList<LanguageInfo> Available => _available.Value;

  /// <summary>Every key asked for so far, with the text the code gave for it (for the tests that check the packs).</summary>
  public static IReadOnlyDictionary<string, string> Asked => _asked;

  /// <summary>Uses <paramref name="pack" /> from now on (null for English (UK)). Text already shown doesn't change.</summary>
  public static void Use(LanguagePack pack)
  {
    _pack = pack == null || pack.Language == SourceLanguage ? null : pack;
  }

  /// <summary>
  ///   The text for <paramref name="key" />: the chosen pack's, else the built-in English, else
  ///   <paramref name="fallback" /> (the code's own English, which the tests keep the same as the built-in), else the key.
  /// </summary>
  public static string Get(string key, string fallback = null)
  {
    if (key == null) return fallback;
    _asked.TryAdd(key, fallback);
    if (_pack != null && _pack.Strings.TryGetValue(key, out var text) && !string.IsNullOrEmpty(text)) return text;
    if (BuiltIn.Strings.TryGetValue(key, out text)) return text;
    return fallback ?? key;
  }

  /// <summary>A menu's key from its path in the command catalogue: "File/Export" is "menu.file.export".</summary>
  public static string MenuKey(string path)
  {
    return "menu." + string.Join(".", path.Split('/').Select(Slug));
  }

  /// <summary>
  ///   A short key word from English text: "Show _Full Path…" is "showFullPath". Letters and digits only, in camel
  ///   case, at most five words.
  /// </summary>
  public static string Slug(string text)
  {
    if (string.IsNullOrEmpty(text)) return string.Empty;
    var words = new List<string>();
    var word = new StringBuilder();
    foreach (var c in text.Replace("_", string.Empty))
    {
      if (char.IsLetterOrDigit(c) && c < 128)
      {
        word.Append(c);
      }
      else if (c == '\'')
      {
        // "Don't" is one word
      }
      else if (word.Length > 0)
      {
        words.Add(word.ToString());
        word.Clear();
      }
    }
    if (word.Length > 0) words.Add(word.ToString());

    var slug = new StringBuilder();
    foreach (var w in words.Take(5))
    {
      slug.Append(slug.Length == 0
        ? w.ToLowerInvariant()
        : char.ToUpperInvariant(w[0]) + w.Substring(1).ToLowerInvariant());
    }
    return slug.ToString();
  }

  private static LanguagePack LoadEmbedded(string name)
  {
    using var stream = typeof(Strings).Assembly.GetManifestResourceStream(name);
    if (stream == null) return new LanguagePack { Language = SourceLanguage, Name = "English (UK)", EnglishName = "English (UK)" };
    using var reader = new StreamReader(stream, Encoding.UTF8);
    return LanguagePack.Parse(reader.ReadToEnd());
  }

  private static IReadOnlyList<LanguageInfo> LoadAvailable()
  {
    using var stream = typeof(Strings).Assembly.GetManifestResourceStream("Trizbort.lang.languages.json");
    if (stream == null) return new[] { new LanguageInfo(SourceLanguage, "English (UK)", "English (UK)") };
    using var reader = new StreamReader(stream, Encoding.UTF8);
    return LanguageInfo.ParseList(reader.ReadToEnd());
  }
}
