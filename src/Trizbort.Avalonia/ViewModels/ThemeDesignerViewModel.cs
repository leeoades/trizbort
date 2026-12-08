using Avalonia.Media;
using Trizbort.Avalonia.Localisation;
using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Avalonia.Controls;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Setup;
using CoreColor = System.Drawing.Color;
using CoreFontStyle = System.Drawing.FontStyle;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>
///   The theme designer: a working copy of the map's look, changed by clicking parts of a sample map. Every change can
///   be undone and redone here; Save hands back the new look to apply to the map, Cancel throws it away. Lee, 29 Nov 2026.
/// </summary>
public partial class ThemeDesignerViewModel : ViewModelBase
{
    private readonly Stack<string> _undo = new();
    private readonly Stack<string> _redo = new();
    private string _original = string.Empty;

    public ThemeDesignerViewModel()
    {
        Working = MapTheme.Capture("This map");
    }

    /// <summary>The look being designed. Replaced (not changed in place) on undo and redo.</summary>
    public MapTheme Working { get; private set; }

    /// <summary>Raised after any change, so the sample can be redrawn.</summary>
    public event EventHandler? Changed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsText), nameof(IsRoom), nameof(IsJoin), nameof(IsObjects),
        nameof(IsCanvas), nameof(IsJoinLabel), nameof(IsEndRoom), nameof(IsSelectedRoom), nameof(IsHoverRoom),
        nameof(IsSign), nameof(SignSymbol), nameof(SignColor),
        nameof(ShowToolbar), nameof(SelectedTitle), nameof(FontName), nameof(FontSize), nameof(IsBold), nameof(IsItalic),
        nameof(TextColor))]
    private ThemeSampleElement _selected = ThemeSampleElement.RoomName;

    public bool IsText => Selected is ThemeSampleElement.RoomName or ThemeSampleElement.Subtitle or ThemeSampleElement.Objects
        or ThemeSampleElement.JoinLabel;

    public bool IsRoom => Selected == ThemeSampleElement.Room;
    public bool IsJoin => Selected == ThemeSampleElement.Join;
    public bool IsObjects => Selected == ThemeSampleElement.Objects;
    public bool IsCanvas => Selected == ThemeSampleElement.Canvas;
    public bool IsJoinLabel => Selected == ThemeSampleElement.JoinLabel;
    public bool IsEndRoom => Selected == ThemeSampleElement.EndRoom;
    public bool IsStartRoom => Selected == ThemeSampleElement.StartRoom;

    /// <summary>The start or end room's sign is chosen: its symbol, colour and size (Lee, 8 Dec 2026).</summary>
    public bool IsSign => IsStartRoom || IsEndRoom;
    public bool IsSelectedRoom => Selected == ThemeSampleElement.SelectedRoom;
    public bool IsHoverRoom => Selected == ThemeSampleElement.HoverRoom;

    /// <summary>Whether this look can be changed: your themes and the map's own (Custom); built-in ones can't.</summary>
    public bool IsEditable { get; set; } = true;

    public bool IsReadOnly => !IsEditable;

    /// <summary>The toolbar shows for an editable look, or to say a built-in one needs copying first.</summary>
    public bool ShowToolbar => Selected != ThemeSampleElement.None;

    public string SelectedTitle => Selected switch
    {
        ThemeSampleElement.RoomName => "Room name",
        ThemeSampleElement.Subtitle => "Subtitle",
        ThemeSampleElement.Objects => "Objects",
        ThemeSampleElement.JoinLabel => "Join label",
        ThemeSampleElement.Room => "Room",
        ThemeSampleElement.Join => "Join",
        ThemeSampleElement.Canvas => "Map",
        ThemeSampleElement.StartRoom => "Start room",
        ThemeSampleElement.EndRoom => "End room",
        ThemeSampleElement.SelectedRoom => "Selected",
        ThemeSampleElement.HoverRoom => "Under the mouse",
        _ => string.Empty
    };

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Whether the look differs from the map's when the designer opened.</summary>
    public bool HasChanges => Working.ToJson() != _original;

    /// <summary>Fonts to choose from: the ones installed, plus any the theme names that aren't.</summary>
    public IReadOnlyList<string> FontNames { get; private set; } = Array.Empty<string>();

    /// <summary>The fonts the theme uses: the font chooser's first group (Lee, 8 Dec 2026).</summary>
    public IReadOnlyList<string> ThemeFontNames => FontCatalogue.ThemeFamilies(Working);

    public void Initialize(MapTheme? start = null)
    {
        Working = (start ?? MapTheme.Capture("This map")).Clone();
        // a theme from before label styles shows (and keeps) the map's
        Styles(Working);
        _original = Working.ToJson();
        _undo.Clear();
        _redo.Clear();
        var names = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
        try
        {
            foreach (var family in FontManager.Current.SystemFonts) names.Add(family.Name);
        }
        catch (Exception)
        {
            // no font manager (tests): the theme's own fonts are enough
        }

        foreach (var font in new[] { Working.RoomFont, Working.SubtitleFont, Working.ObjectFont, Working.LineFont })
            names.Add(font.Name);
        FontNames = names.ToList();
        Refresh();
    }

    public void Undo()
    {
        if (_undo.Count == 0) return;
        _redo.Push(Working.ToJson());
        Working = MapTheme.FromJson(_undo.Pop());
        Refresh();
    }

    public void Redo()
    {
        if (_redo.Count == 0) return;
        _undo.Push(Working.ToJson());
        Working = MapTheme.FromJson(_redo.Pop());
        Refresh();
    }

    /// <summary>Marks the start of a drag: the whole drag is one undo step.</summary>
    public void BeginDrag()
    {
        if (!IsEditable) return;
        _undo.Push(Working.ToJson());
        _redo.Clear();
        Refresh();
    }

    /// <summary>Changes the look as one undo step; a change that alters nothing isn't recorded.</summary>
    public void Change(Action<MapTheme> change)
    {
        if (!IsEditable) return;
        var before = Working.ToJson();
        change(Working);
        if (Working.ToJson() == before) return;
        _undo.Push(before);
        _redo.Clear();
        Refresh();
    }

    /// <summary>Changes the look during a drag, already recorded by <see cref="BeginDrag" />.</summary>
    public void ChangeWhileDragging(Action<MapTheme> change)
    {
        if (!IsEditable) return;
        change(Working);
        Refresh();
    }

    private void Refresh()
    {
        RefreshStyles();
        OnPropertyChanged(string.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // ---- text: room name, subtitle, objects, join labels

    private ThemeFont? SelectedFont => Selected switch
    {
        ThemeSampleElement.RoomName => Working.RoomFont,
        ThemeSampleElement.Subtitle => Working.SubtitleFont,
        ThemeSampleElement.Objects => Working.ObjectFont,
        ThemeSampleElement.JoinLabel => Working.LineFont,
        _ => null
    };

    private void ChangeFont(Action<ThemeFont> change)
    {
        var element = Selected;
        Change(theme =>
        {
            var font = element switch
            {
                ThemeSampleElement.RoomName => theme.RoomFont,
                ThemeSampleElement.Subtitle => theme.SubtitleFont,
                ThemeSampleElement.Objects => theme.ObjectFont,
                ThemeSampleElement.JoinLabel => theme.LineFont,
                _ => null
            };
            if (font != null) change(font);
        });
    }

    public string? FontName
    {
        get => SelectedFont?.Name;
        set
        {
            if (!string.IsNullOrWhiteSpace(value)) ChangeFont(font => font.Name = value);
        }
    }

    public string FontSize => SelectedFont is { } font ? font.Size.ToString("0.#") : string.Empty;

    public void Larger() => ChangeFont(font => font.Size = Math.Min(64, font.Size + 1));
    public void Smaller() => ChangeFont(font => font.Size = Math.Max(4, font.Size - 1));

    public bool IsBold
    {
        get => SelectedFont is { } font && font.Style.HasFlag(CoreFontStyle.Bold);
        set => ChangeFont(font => font.Style = value ? font.Style | CoreFontStyle.Bold : font.Style & ~CoreFontStyle.Bold);
    }

    public bool IsItalic
    {
        get => SelectedFont is { } font && font.Style.HasFlag(CoreFontStyle.Italic);
        set => ChangeFont(font => font.Style = value ? font.Style | CoreFontStyle.Italic : font.Style & ~CoreFontStyle.Italic);
    }

    /// <summary>The selected text's colour: room names take the default region's text colour.</summary>
    public CoreColor TextColor
    {
        get => Selected switch
        {
            ThemeSampleElement.RoomName => Working.RegionColors(Region.DefaultRegion).Text,
            ThemeSampleElement.Subtitle => Named("subTitle"),
            ThemeSampleElement.Objects => Named("smallText"),
            ThemeSampleElement.JoinLabel => Named("lineText"),
            _ => CoreColor.Black
        };
        set
        {
            var color = value;
            switch (Selected)
            {
                case ThemeSampleElement.RoomName: Change(t => t.SetDefaultRegionColors(null, color)); break;
                case ThemeSampleElement.Subtitle: Change(t => t.SetColor("subTitle", color)); break;
                case ThemeSampleElement.Objects: Change(t => t.SetColor("smallText", color)); break;
                case ThemeSampleElement.JoinLabel: Change(t => t.SetColor("lineText", color)); break;
            }
        }
    }

    // ---- objects

    /// <summary>Puts the object list beside the room at a spot (or inside it), with its gap: while dragging it.</summary>
    public void PlaceObjects(Trizbort.Domain.Misc.CompassPoint side, bool inside, float gap)
    {
        ChangeWhileDragging(t =>
        {
            // inside, the side says which of the three along the bottom
            t.ObjectsInside = inside;
            t.ObjectsPosition = side.ToString();
            if (!inside) t.ObjectListOffset = gap;
        });
    }

    public string ObjectOffset => $"{Working.ObjectListOffset:0}";
    public void ObjectsFurther() => Change(t => t.ObjectListOffset = Math.Min(60, t.ObjectListOffset + 2));
    public void ObjectsCloser() => Change(t => t.ObjectListOffset = Math.Max(0, t.ObjectListOffset - 2));

    // ---- rooms

    public RoomShape RoomShape
    {
        get => Working.DefaultRoomShape;
        set => Change(t => t.DefaultRoomShape = value);
    }

    public bool IsSquare { get => RoomShape == RoomShape.SquareCorners; set { if (value) RoomShape = RoomShape.SquareCorners; } }
    public bool IsRounded { get => RoomShape == RoomShape.RoundedCorners; set { if (value) RoomShape = RoomShape.RoundedCorners; } }
    public bool IsEllipse { get => RoomShape == RoomShape.Ellipse; set { if (value) RoomShape = RoomShape.Ellipse; } }
    public bool IsOctagonal { get => RoomShape == RoomShape.Octagonal; set { if (value) RoomShape = RoomShape.Octagonal; } }

    public CoreColor RoomFill
    {
        get => Working.RegionColors(Region.DefaultRegion).Fill;
        set => Change(t => t.SetDefaultRegionColors(value, null));
    }

    public CoreColor BorderColor
    {
        get => Named("border");
        set => Change(t => t.SetColor("border", value));
    }

    // ---- joins

    public string LineWidth => $"{Working.LineWidth:0.#}";
    public void Thicker() => Change(t => t.LineWidth = Math.Min(8, t.LineWidth + 0.5f));
    public void Thinner() => Change(t => t.LineWidth = Math.Max(0.5f, t.LineWidth - 0.5f));

    public string ArrowSize => $"{Working.ArrowSize:0.#}";
    public void BiggerArrow() => Change(t => t.ArrowSize = Math.Min(30, t.ArrowSize + 1));
    public void SmallerArrow() => Change(t => t.ArrowSize = Math.Max(2, t.ArrowSize - 1));

    public string StalkLength => $"{Working.ConnectionStalkLength:0}";
    public void LongerStalk() => Change(t => t.ConnectionStalkLength = Math.Min(64, t.ConnectionStalkLength + 2));
    public void ShorterStalk() => Change(t => t.ConnectionStalkLength = Math.Max(0, t.ConnectionStalkLength - 2));

    public string LabelGap => $"{Working.TextOffset:0}";
    public void LabelFurther() => Change(t => t.TextOffset = Math.Min(40, t.TextOffset + 1));
    public void LabelCloser() => Change(t => t.TextOffset = Math.Max(0, t.TextOffset - 1));

    public CoreColor LineColor
    {
        get => Named("line");
        set => Change(t => t.SetColor("line", value));
    }

    // ---- the map: canvas, grid and highlight colours, hand-drawn

    public CoreColor CanvasColor { get => Named("canvas"); set => Change(t => t.SetColor("canvas", value)); }
    public CoreColor GridColor { get => Named("grid"); set => Change(t => t.SetColor("grid", value)); }
    public CoreColor SelectedLineColor { get => Named("selectedLine"); set => Change(t => t.SetColor("selectedLine", value)); }
    public CoreColor HoverLineColor { get => Named("hoverLine"); set => Change(t => t.SetColor("hoverLine", value)); }
    // ---- the start and end rooms' signs

    /// <summary>The signs to choose from, in <see cref="BadgeSymbol" /> order.</summary>
    public IReadOnlyList<string> SignSymbols { get; } =
    [
        Strings.Text("mapTheme.sign.pin", "Pin"), Strings.Text("mapTheme.sign.play", "Play"),
        Strings.Text("mapTheme.sign.flag", "Chequered flag"),
        Strings.Text("mapTheme.sign.star", "Star"), Strings.Text("mapTheme.sign.dot", "Dot"),
        Strings.Text("mapTheme.sign.square", "Square"), Strings.Text("mapTheme.sign.tick", "Tick")
    ];

    /// <summary>The chosen room's sign, as an index into <see cref="SignSymbols" />.</summary>
    public int SignSymbol
    {
        get => (int)(IsStartRoom
            ? Settings.ReadBadge(Working.StartBadge, BadgeSymbol.Pin)
            : Settings.ReadBadge(Working.EndBadge, BadgeSymbol.Flag));
        set
        {
            if (value < 0 || value >= SignSymbols.Count || value == SignSymbol) return;
            var symbol = ((BadgeSymbol)value).ToString();
            if (IsStartRoom) Change(t => t.StartBadge = symbol);
            else Change(t => t.EndBadge = symbol);
        }
    }

    /// <summary>The chosen room's sign's colour: the theme's start or end room colour.</summary>
    public CoreColor SignColor
    {
        get => Named(IsStartRoom ? "startRoom" : "endRoom");
        set
        {
            var name = IsStartRoom ? "startRoom" : "endRoom";
            Change(t => t.SetColor(name, value));
        }
    }

    /// <summary>The size of rooms' signs, all of them, so they stay in line.</summary>
    public string SignSize => $"{Working.BadgeSize:0}";

    public void SignLarger() => Change(t => t.BadgeSize = Math.Min(Settings.MaxBadgeSize, t.BadgeSize + 1));
    public void SignSmaller() => Change(t => t.BadgeSize = Math.Max(Settings.MinBadgeSize, t.BadgeSize - 1));

    public bool HandDrawn
    {
        get => Working.HandDrawn;
        set => Change(t => t.HandDrawn = value);
    }

    private CoreColor Named(string name) => Working.ColorOf(name, CoreColor.Black);

}
