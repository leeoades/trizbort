using System.Collections.ObjectModel;
using System.IO;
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
        ThemeGroup.ThisMap => "Current",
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
}

public partial class MapThemeViewModel : ViewModelBase
{
    public ObservableCollection<ThemeEntry> Themes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedTheme), nameof(SelectedNote), nameof(CanApply))]
    private ThemeEntry? _selectedEntry;

    /// <summary>Whether applying also replaces colours and shapes set on single rooms and lines (asked on Apply).</summary>
    public bool ReplaceIndividualStyles { get; set; }

    /// <summary>Whether any room or line has its own colours or shapes that a theme could replace.</summary>
    public bool HasIndividualStyles { get; private set; }

    /// <summary>Name of the entry for the map's own look, listed only when no theme in the list matches it.</summary>
    public const string ThisMapName = "This map";

    /// <summary>Where the user's own themes are kept. Tests point it at a folder of their own.</summary>
    public ThemeLibrary Library { get; set; } = ThemeLibrary.Default;

    /// <summary>The theme the selected entry stands for.</summary>
    public MapTheme? SelectedTheme => SelectedEntry?.Theme;

    /// <summary>The map's current look.</summary>
    public MapTheme? CurrentTheme { get; private set; }

    /// <summary>Applying the map's own look would change nothing.</summary>
    public bool CanApply => SelectedEntry is { Group: not ThemeGroup.ThisMap };

    /// <summary>A line about the selected theme: what choosing it does.</summary>
    public string SelectedNote => SelectedEntry?.Group switch
    {
        ThemeGroup.ThisMap => "This map's look has been changed since its theme was applied. Export Theme saves it to a file and adds it to My themes.",
        ThemeGroup.BuiltIn => "Built-in themes come with Trizbort and can't be changed or deleted.",
        ThemeGroup.Mine => "Your theme. It stays in this list on every map until you delete it. Type to rename it.",
        _ => string.Empty
    };

    /// <summary>The question asked on Apply when rooms or lines have styling of their own.</summary>
    public const string ReplaceQuestion =
        "Some rooms and lines have their own colours or shapes. Change them to the theme's as well, or keep them as they are?";

    public void Initialize()
    {
        CurrentTheme = MapTheme.Capture(ThisMapName);
        Rebuild();
        SelectedEntry = MatchingEntry() ?? Themes[0];
        HasIndividualStyles = MapTheme.HasIndividualStyles(Project.Current);
        ReplaceIndividualStyles = false;
    }

    /// <summary>Adds a theme file to My themes for good (a copy, so the original can go) and selects it.</summary>
    public ThemeEntry ImportTheme(string path)
    {
        return AddToLibrary(MapTheme.Load(path));
    }

    /// <summary>
    ///   Saves the map's current look to a file to share, named after the file, and adds it to My themes, where it's
    ///   selected (and the map now matches it).
    /// </summary>
    public ThemeEntry ExportCurrentLook(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        var theme = MapTheme.Capture(string.IsNullOrWhiteSpace(name) ? "My theme" : name);
        theme.Save(path);
        return AddToLibrary(theme);
    }

    /// <summary>The name an exported theme's file starts with: the selected theme's, or "My theme" for the map's own.</summary>
    public string SuggestedExportName => SelectedEntry is { Group: not ThemeGroup.ThisMap } entry ? entry.Name : "My theme";

    /// <summary>Removes one of the user's themes from the list and deletes its file.</summary>
    public void DeleteTheme(ThemeEntry entry)
    {
        if (entry.Saved == null) return;
        ThemeLibrary.Delete(entry.Saved);
        var index = Themes.IndexOf(entry);
        Rebuild();
        SelectedEntry = Themes[Math.Clamp(index - 1, 0, Themes.Count - 1)];
    }

    public void ApplySelectedTheme()
    {
        if (CanApply) SelectedTheme?.Apply(ReplaceIndividualStyles);
    }

    private ThemeEntry AddToLibrary(MapTheme theme)
    {
        var saved = Library.Add(theme);
        Rebuild();
        var entry = Themes.First(e => e.Saved?.FilePath == saved.FilePath);
        SelectedEntry = entry;
        return entry;
    }

    /// <summary>The first listed theme that looks like the map, if any.</summary>
    private ThemeEntry? MatchingEntry()
    {
        return Themes.FirstOrDefault(entry => entry.Group != ThemeGroup.ThisMap && MapTheme.SameLook(entry.Theme, CurrentTheme!));
    }

    private void Rebuild()
    {
        Themes.Clear();
        foreach (var theme in MapTheme.BuiltInThemes()) Themes.Add(new ThemeEntry(theme, ThemeGroup.BuiltIn));
        foreach (var saved in Library.LoadAll()) Themes.Add(new ThemeEntry(saved.Theme, ThemeGroup.Mine, saved));
        // the map's own look is listed only when it has been changed from every theme
        if (MatchingEntry() == null) Themes.Insert(0, new ThemeEntry(CurrentTheme!, ThemeGroup.ThisMap));
        for (var i = 0; i < Themes.Count; i++) Themes[i].StartsGroup = i == 0 || Themes[i - 1].Group != Themes[i].Group;
    }
}
