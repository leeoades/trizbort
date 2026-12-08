using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Trizbort.Setup;

/// <summary>What kind of font a family is, for the font chooser's groups (Lee, 8 Dec 2026).</summary>
public enum FontKind
{
  SansSerif,
  Serif,
  Script,
  FixedWidth,
  Decorative,
  Symbol,
  Other
}

/// <summary>
///   Sorts fonts into kinds (Lee, 8 Dec 2026). The well-known ones are listed in FontKinds.txt; then the name (".. Mono",
///   ".. Script", "Noto Serif"); then whether every letter is the same width; then what the font says of itself in its
///   OS/2 table (its PANOSE and its family class). What none of those place is <see cref="FontKind.Other" />.
/// </summary>
public static class FontKinds
{
  /// <summary>The order the chooser shows the kinds in.</summary>
  public static IReadOnlyList<FontKind> Order { get; } = new[] {
    FontKind.SansSerif, FontKind.Serif, FontKind.Script, FontKind.FixedWidth, FontKind.Decorative, FontKind.Symbol,
    FontKind.Other
  };

  private static readonly Lazy<(Dictionary<string, FontKind> Exact, List<(string Start, FontKind Kind)> Starts)> _known =
    new(() => ParseKnown(ReadEmbedded()));

  /// <summary>The kind of <paramref name="family" />: <paramref name="os2" /> is its OS/2 table (empty if unknown).</summary>
  public static FontKind Classify(string family, bool fixedPitch, ReadOnlySpan<byte> os2)
  {
    if (string.IsNullOrWhiteSpace(family)) return FontKind.Other;
    return Known(family) ?? ByName(family) ?? (fixedPitch ? FontKind.FixedWidth : (FontKind?)null) ?? FromOs2(os2) ?? FontKind.Other;
  }

  /// <summary>The kind FontKinds.txt gives the family, if it lists it.</summary>
  public static FontKind? Known(string family)
  {
    var known = _known.Value;
    var name = family.Trim();
    if (known.Exact.TryGetValue(name, out var kind)) return kind;
    foreach (var (start, startKind) in known.Starts)
      if (name.StartsWith(start, StringComparison.OrdinalIgnoreCase))
        return startKind;
    return null;
  }

  /// <summary>The kind the family's name says ("Noto Sans Mono", "Edwardian Script ITC"), if it says one.</summary>
  public static FontKind? ByName(string family)
  {
    var words = family.Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries);
    bool Has(params string[] wanted) => words.Any(word => wanted.Any(w => string.Equals(word, w, StringComparison.OrdinalIgnoreCase)));

    if (Has("Mono", "Monospace", "Monospaced", "Code", "Typewriter", "Console") ||
        family.EndsWith("Mono", StringComparison.OrdinalIgnoreCase))
      return FontKind.FixedWidth;
    if (Has("Symbol", "Symbols", "Icons", "Icon", "Emoji", "Dingbats", "MDL2") ||
        family.EndsWith("dings", StringComparison.OrdinalIgnoreCase))
      return FontKind.Symbol;
    if (Has("Script", "Handwriting", "Hand", "Handwritten", "Brush", "Calligraphy", "Calligraphic"))
      return FontKind.Script;
    if (Has("Sans")) return FontKind.SansSerif;
    if (Has("Serif", "Slab")) return FontKind.Serif;
    return null;
  }

  /// <summary>
  ///   The kind a font's OS/2 table says: its PANOSE family (hand-written, decorative, symbol; a text font's serif
  ///   style), or its family class. Null if it says nothing useful.
  /// </summary>
  public static FontKind? FromOs2(ReadOnlySpan<byte> os2)
  {
    // sFamilyClass is at 30 (class, subclass), PANOSE at 32 (10 bytes): in every version of the table
    if (os2.Length < 42) return null;
    var panose = os2.Slice(32, 10);
    switch (panose[0])
    {
      case 3: return FontKind.Script;
      case 4: return FontKind.Decorative;
      case 5: return FontKind.Symbol;
      case 2 when panose[3] == 9: return FontKind.FixedWidth;
    }

    switch (os2[30])
    {
      case 1 or 2 or 3 or 4 or 5 or 7: return FontKind.Serif;
      case 8: return FontKind.SansSerif;
      case 9: return FontKind.Decorative;
      case 10: return FontKind.Script;
      case 12: return FontKind.Symbol;
    }

    if (panose[0] == 2)
    {
      var serifStyle = panose[1];
      if (serifStyle is >= 11 and <= 15) return FontKind.SansSerif;
      if (serifStyle is >= 2 and <= 10) return FontKind.Serif;
    }
    return null;
  }

  private static string ReadEmbedded()
  {
    using var stream = typeof(FontKinds).Assembly.GetManifestResourceStream("Trizbort.Setup.FontKinds.txt");
    if (stream == null) return string.Empty;
    using var reader = new StreamReader(stream);
    return reader.ReadToEnd();
  }

  private static (Dictionary<string, FontKind>, List<(string, FontKind)>) ParseKnown(string text)
  {
    var exact = new Dictionary<string, FontKind>(StringComparer.OrdinalIgnoreCase);
    var starts = new List<(string, FontKind)>();
    foreach (var raw in text.Split('\n'))
    {
      var line = raw.Trim();
      if (line.Length == 0 || line.StartsWith('#')) continue;
      var colon = line.IndexOf(':');
      if (colon <= 0 || !Enum.TryParse<FontKind>(line[..colon].Trim(), out var kind)) continue;
      var family = line[(colon + 1)..].Trim();
      if (family.EndsWith('*')) starts.Add((family.TrimEnd('*').TrimEnd(), kind));
      else if (family.Length > 0) exact[family] = kind;
    }
    // the longest start wins: "Gill Sans Ultra Bold*" before "Gill Sans*"
    starts.Sort((a, b) => b.Item1.Length.CompareTo(a.Item1.Length));
    return (exact, starts);
  }
}
