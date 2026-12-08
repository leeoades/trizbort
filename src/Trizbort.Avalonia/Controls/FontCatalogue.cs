using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using Trizbort.Avalonia.Localisation;
using Trizbort.Setup;

namespace Trizbort.Avalonia.Controls;

/// <summary>
///   The installed fonts and what kind each is, for the font chooser's groups (Lee, 8 Dec 2026). A font's kind comes from
///   <see cref="FontKinds" />, given whether it's fixed width and its OS/2 table; each is worked out once.
/// </summary>
internal static class FontCatalogue
{
    // "OS/2"
    private const uint Os2Tag = ('O' << 24) | ('S' << 16) | ('/' << 8) | '2';

    private static readonly ConcurrentDictionary<string, FontKind> _kinds = new(StringComparer.OrdinalIgnoreCase);
    private static IReadOnlyList<string>? _installed;

    /// <summary>The installed font families, in order.</summary>
    public static IReadOnlyList<string> Installed()
    {
        if (_installed != null) return _installed;
        try
        {
            _installed = FontManager.Current.SystemFonts.Select(f => f.Name).Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        catch (Exception)
        {
            _installed = new[] { "Arial", "Courier New", "Times New Roman", "Verdana" };
        }
        return _installed;
    }

    /// <summary>What kind of font <paramref name="family" /> is.</summary>
    public static FontKind KindOf(string family) => _kinds.GetOrAdd(family, Classify);

    private static FontKind Classify(string family)
    {
        var known = FontKinds.Known(family) ?? FontKinds.ByName(family);
        if (known != null) return known.Value;
        try
        {
            if (FontManager.Current.TryGetGlyphTypeface(new Typeface(family), out var glyphs) &&
                string.Equals(glyphs.FamilyName, family, StringComparison.OrdinalIgnoreCase))
            {
                glyphs.TryGetTable(Os2Tag, out var os2);
                return FontKinds.Classify(family, glyphs.Metrics.IsFixedPitch, os2);
            }
        }
        catch (Exception)
        {
            // a font that won't load says nothing about itself
        }
        return FontKind.Other;
    }

    /// <summary>The fonts the open map uses: its room, object, subtitle and line fonts and its label styles'.</summary>
    public static IReadOnlyList<string> MapFamilies()
    {
        var names = new List<string>();
        try
        {
            foreach (var font in new[] {
                         Settings.RoomFontMetadata, Settings.ObjectFontMetadata, Settings.SubtitleFontMetadata,
                         Settings.LineFontMetadata
                     })
                if (font != null) names.Add(font.Name);
            if (Settings.LabelStyles != null) names.AddRange(Settings.LabelStyles.Select(style => style.FontName));
        }
        catch (Exception)
        {
            // no map yet
        }
        return Distinct(names);
    }

    /// <summary>The fonts a theme uses: its room, object, subtitle and line fonts and its label styles'.</summary>
    public static IReadOnlyList<string> ThemeFamilies(MapTheme? theme)
    {
        if (theme == null) return Array.Empty<string>();
        var names = new List<string>();
        foreach (var font in new[] { theme.RoomFont, theme.ObjectFont, theme.SubtitleFont, theme.LineFont })
            if (font != null) names.Add(font.Name);
        if (theme.LabelStyles != null) names.AddRange(theme.LabelStyles.Select(style => style.Font));
        return Distinct(names);
    }

    private static IReadOnlyList<string> Distinct(IEnumerable<string?> names) =>
        names.Where(name => !string.IsNullOrWhiteSpace(name)).Select(name => name!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>A kind's heading in the chooser.</summary>
    public static string Heading(FontKind kind) => kind switch
    {
        FontKind.SansSerif => Strings.Get("fonts.kind.sansSerif", "Sans serif"),
        FontKind.Serif => Strings.Get("fonts.kind.serif", "Serif"),
        FontKind.Script => Strings.Get("fonts.kind.script", "Script and handwriting"),
        FontKind.FixedWidth => Strings.Get("fonts.kind.fixedWidth", "Fixed width"),
        FontKind.Decorative => Strings.Get("fonts.kind.decorative", "Decorative"),
        FontKind.Symbol => Strings.Get("fonts.kind.symbol", "Symbols"),
        _ => Strings.Get("fonts.kind.other", "Other")
    };
}
