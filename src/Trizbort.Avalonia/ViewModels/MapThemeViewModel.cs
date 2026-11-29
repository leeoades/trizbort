using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Domain.Application;
using Trizbort.Setup;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>Which part of the theme list an entry belongs to.</summary>
public enum ThemeGroup
{
    ThisMap,
    BuiltIn,
    Mine
}

/// <summary>One row of the theme list: the map's own look, a built-in theme, or one of the user's themes.</summary>
public sealed partial class ThemeEntry : ObservableObject
{
    public ThemeEntry(MapTheme theme, ThemeGroup group, SavedTheme? saved = null)
    {
        Theme = theme;
        Group = group;
        Saved = saved;
        _name = theme.Name;
    }

    public MapTheme Theme { get; }
    public ThemeGroup Group { get; }

    /// <summary>The file a user theme lives in; null for built-in themes and the map's own look.</summary>
    public SavedTheme? Saved { get; }

    public bool IsMine => Group == ThemeGroup.Mine;
    public bool IsNotMine => !IsMine;

    /// <summary>The first entry of its group shows the group's heading above it.</summary>
    [ObservableProperty]
    private bool _startsGroup;

    public string GroupTitle => Group switch
    {
        ThemeGroup.ThisMap => "This map",
        ThemeGroup.BuiltIn => "Built-in",
        _ => "My themes"
    };

    [ObservableProperty]
    private string _name;

    /// <summary>A user theme's new name is saved to its file straight away; an empty name isn't.</summary>
    partial void OnNameChanged(string value)
    {
        if (Saved == null || string.IsNullOrWhiteSpace(value) || value == Theme.Name) return;
        Theme.Name = value.Trim();
        try
        {
            ThemeLibrary.Update(Saved);
        }
        catch (Exception)
        {
            // a read-only folder: the name still shows for this session
        }
    }

    public string Facts =>
        $"{EnumDisplay.For(Theme.DefaultRoomShape)} · {Theme.RoomFont.Name} {Theme.RoomFont.Size:0.#} pt · " +
        $"{Theme.LineWidth:0.#} px lines" + (Theme.HandDrawn ? " · hand-drawn" : string.Empty);
}

public partial class MapThemeViewModel : ViewModelBase
{
    public ObservableCollection<ThemeEntry> Themes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedTheme), nameof(SelectedNote))]
    private ThemeEntry? _selectedEntry;

    [ObservableProperty]
    private bool _replaceIndividualStyles;

    [ObservableProperty]
    private bool _hasIndividualStyles;

    /// <summary>Name of the entry that stands for the map's current settings.</summary>
    public const string CurrentThemeName = "Current map settings";

    /// <summary>The name a theme saved from the map starts with, until it's renamed.</summary>
    public const string NewThemeName = "My theme";

    /// <summary>Where the user's own themes are kept. Tests point it at a folder of their own.</summary>
    public ThemeLibrary Library { get; set; } = ThemeLibrary.Default;

    /// <summary>The theme the selected entry stands for.</summary>
    public MapTheme? SelectedTheme => SelectedEntry?.Theme;

    /// <summary>The map's current look, listed first so it can be selected without changing anything.</summary>
    public MapTheme? CurrentTheme { get; private set; }

    /// <summary>The built-in theme that matches the current map settings, if any.</summary>
    public MapTheme? MatchingBuiltInTheme { get; private set; }

    [ObservableProperty]
    private string _currentMatchText = string.Empty;

    /// <summary>A line about the selected theme: what choosing it does.</summary>
    public string SelectedNote => SelectedEntry?.Group switch
    {
        ThemeGroup.ThisMap => CurrentMatchText + " Choosing this changes nothing. Save Map's Look adds it to My themes for your other maps.",
        ThemeGroup.BuiltIn => "Built-in themes come with Trizbort and can't be changed or deleted.",
        ThemeGroup.Mine => "Your theme. It stays in this list on every map until you delete it. Type to rename it.",
        _ => string.Empty
    };

    public static string ApplyWarning(bool hasIndividualStyles)
    {
        var text = "Applying a theme replaces map-wide colours, fonts, line and grid settings and the default room shape. " +
                   "Map text, room sizes and positions, region membership and game properties are preserved. " +
                   "You can undo this with Edit > Undo.";
        return hasIndividualStyles
            ? "Some rooms or connections have custom styling. Checking \"Also reset rooms and lines with their own styling\" replaces individual room styles and room, connection and label colours; unchecked keeps them. " + text
            : text;
    }

    public void Initialize()
    {
        CurrentTheme = MapTheme.Capture(CurrentThemeName);
        MatchingBuiltInTheme = MapTheme.BuiltInThemes().FirstOrDefault(theme => MapTheme.SameLook(theme, CurrentTheme));
        CurrentMatchText = MatchingBuiltInTheme != null
            ? $"The map matches the '{MatchingBuiltInTheme.Name}' theme."
            : "The map doesn't match a built-in theme.";
        Rebuild(null);
        SelectedEntry = Themes[0];
        HasIndividualStyles = MapTheme.HasIndividualStyles(Project.Current);
        ReplaceIndividualStyles = false;
    }

    /// <summary>Adds a theme file to My themes for good (a copy, so the original can go) and selects it.</summary>
    public ThemeEntry ImportTheme(string path)
    {
        return AddToLibrary(MapTheme.Load(path));
    }

    /// <summary>Saves the map's current look as a new theme in My themes and selects it, ready to be named.</summary>
    public ThemeEntry SaveCurrentLook()
    {
        var names = Themes.Where(entry => entry.IsMine).Select(entry => entry.Name).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        var name = NewThemeName;
        for (var n = 2; names.Contains(name); n++) name = $"{NewThemeName} {n}";
        return AddToLibrary(MapTheme.Capture(name));
    }

    /// <summary>Removes one of the user's themes from the list and deletes its file.</summary>
    public void DeleteTheme(ThemeEntry entry)
    {
        if (entry.Saved == null) return;
        ThemeLibrary.Delete(entry.Saved);
        var index = Themes.IndexOf(entry);
        Rebuild(null);
        SelectedEntry = Themes[Math.Clamp(index - 1, 0, Themes.Count - 1)];
    }

    /// <summary>Writes a user theme to a file to share.</summary>
    public static void ExportTheme(ThemeEntry entry, string path)
    {
        entry.Theme.Save(path);
    }

    public void ApplySelectedTheme()
    {
        SelectedTheme?.Apply(ReplaceIndividualStyles);
    }

    private ThemeEntry AddToLibrary(MapTheme theme)
    {
        var saved = Library.Add(theme);
        Rebuild(saved.FilePath);
        var entry = Themes.First(e => e.Saved?.FilePath == saved.FilePath);
        SelectedEntry = entry;
        return entry;
    }

    private void Rebuild(string? keepPath)
    {
        Themes.Clear();
        Themes.Add(new ThemeEntry(CurrentTheme!, ThemeGroup.ThisMap));
        foreach (var theme in MapTheme.BuiltInThemes()) Themes.Add(new ThemeEntry(theme, ThemeGroup.BuiltIn));
        foreach (var saved in Library.LoadAll()) Themes.Add(new ThemeEntry(saved.Theme, ThemeGroup.Mine, saved));
        for (var i = 0; i < Themes.Count; i++) Themes[i].StartsGroup = i == 0 || Themes[i - 1].Group != Themes[i].Group;
    }
}
