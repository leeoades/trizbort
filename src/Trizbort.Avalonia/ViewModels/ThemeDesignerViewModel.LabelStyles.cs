using System.Collections.ObjectModel;
using System.Drawing;
using Avalonia;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Avalonia.Drawing;
using Trizbort.Avalonia.Localisation;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Setup;
using CoreColor = System.Drawing.Color;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>
///   The designer's Notes and Labels tabs (Lee, 4 Dec 2026): the theme's note or label styles, each drawn with a sample
///   on the theme's canvas, in order (the first is what new notes or labels take). Click one to change it with the
///   toolbar beside it; rename it by typing over its name; duplicate it to make one like it; delete it (its labels go
///   to another style when the theme is applied). Every change is a step to undo, as on Map style.
/// </summary>
public partial class ThemeDesignerViewModel
{
    /// <summary>The tab shown: 0 Map style, 1 Labels, 2 Notes.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMapTab), nameof(IsStylesTab), nameof(IsNotesTab), nameof(IsLabelsTab), nameof(StyleKind))]
    private int _tab;

    public const int MapTab = 0;
    public const int LabelsTab = 1;
    public const int NotesTab = 2;

    public bool IsMapTab => Tab == MapTab;
    public bool IsStylesTab => Tab != MapTab;
    public bool IsNotesTab => Tab == NotesTab;
    public bool IsLabelsTab => Tab == LabelsTab;

    /// <summary>The kind of style the tab shows.</summary>
    public LabelKind StyleKind => Tab == LabelsTab ? LabelKind.Label : LabelKind.Note;

    /// <summary>The styles on the tab, each with its sample.</summary>
    public ObservableCollection<ThemeStyleRow> StyleRows { get; } = new();

    /// <summary>The style being changed, by id.</summary>
    private string? _selectedStyleId;

    private bool _showingRows;

    [ObservableProperty]
    private ThemeStyleRow? _selectedStyleRow;

    /// <summary>The text every label style shows.</summary>
    [ObservableProperty]
    private string _labelSample = Strings.Get("mapTheme.labelSample", "The Lighthouse Coast");

    /// <summary>The Markdown every note style shows.</summary>
    [ObservableProperty]
    private string _noteSample = Strings.Get("mapTheme.noteSample",
        "## Treasures\n- **Lamp**: in the [[Lighthouse]]\n- Brass key: [[Cellar]]\n\n| Item | Where |\n|---|---|\n| Pearl | not found |");

    /// <summary>The sample text box is open.</summary>
    [ObservableProperty]
    private bool _sampleOpen;

    partial void OnTabChanged(int value)
    {
        _selectedStyleId = null;
        SampleOpen = false;
        RefreshStyles();
    }

    partial void OnLabelSampleChanged(string value) => RefreshStyles();
    partial void OnNoteSampleChanged(string value) => RefreshStyles();

    partial void OnSelectedStyleRowChanged(ThemeStyleRow? value)
    {
        if (_showingRows || value == null) return;
        _selectedStyleId = value.Id;
        RefreshStyles();
    }

    /// <summary>The theme's styles: a theme from before label styles takes the map's, so they can be changed here.</summary>
    private List<ThemeLabelStyle> Styles(MapTheme theme) =>
        theme.LabelStyles ??= LabelStyles.Current.Styles.Select(ThemeLabelStyle.From).ToList();

    private ThemeLabelStyle? SelectedStyle =>
        Styles(Working).FirstOrDefault(style => style.Id == _selectedStyleId && style.LabelKind == StyleKind);

    /// <summary>The styles' rows again, and the toolbar's values, after any change.</summary>
    private void RefreshStyles()
    {
        if (!IsStylesTab)
        {
            if (StyleRows.Count > 0) StyleRows.Clear();
            return;
        }

        var styles = Styles(Working).Where(style => style.LabelKind == StyleKind).ToList();
        // nothing chosen (no toolbar) until a style is clicked, as on Map style
        if (styles.All(style => style.Id != _selectedStyleId)) _selectedStyleId = null;
        var canvas = Working.ColorOf("canvas", CoreColor.White);
        var grid = Working.ColorOf("grid", CoreColor.LightGray);
        var border = Working.ColorOf("border", CoreColor.Black);
        var uses = Uses();
        _showingRows = true;
        try
        {
            StyleRows.Clear();
            foreach (var style in styles)
            {
                StyleRows.Add(new ThemeStyleRow(style.Id, style.Name, LabelStyleSet.Resolve(style.ToStyle()),
                    StyleKind == LabelKind.Note ? NoteSample : LabelSample, StyleKind == LabelKind.Note, canvas, grid, border,
                    style.Id == _selectedStyleId, uses.TryGetValue(style.Id ?? string.Empty, out var count) ? count : 0,
                    Rename));
            }

            SelectedStyleRow = StyleRows.FirstOrDefault(row => row.IsSelected);
        }
        finally
        {
            _showingRows = false;
        }

        foreach (var name in new[] {
                   nameof(HasSelectedStyle), nameof(StyleFontName), nameof(StyleFontSize), nameof(StyleBold), nameof(StyleItalic),
                   nameof(StyleTextColor), nameof(StyleOutline), nameof(StyleOutlineColor), nameof(StyleHasFill),
                   nameof(StyleFillColor), nameof(StyleIsSquare), nameof(StyleIsRounded), nameof(StyleIsEllipse),
                   nameof(StyleIsOctagonal), nameof(StyleAlign), nameof(StyleVerticalAlign), nameof(HeadingSize), nameof(HeadingColor),
                   nameof(LinkColor), nameof(RuleColor), nameof(CanDuplicateStyle), nameof(CanDeleteStyle), nameof(StatusName), nameof(StatusUse),
                   nameof(StatusNew), nameof(StylesTitle), nameof(StylesHint), nameof(CanvasBrush)
                 })
            OnPropertyChanged(name);
    }

    /// <summary>How many of the map's labels or notes each of the theme's styles has, counting those moved to it.</summary>
    private Dictionary<string, int> Uses()
    {
        var counts = new Dictionary<string, int>();
        var project = Project.Current;
        if (project == null) return counts;
        var mapStyles = LabelStyles.Current;
        var labels = project.Elements.OfType<MapLabel>().ToList();

        int CountFor(string? id, string? name, LabelKind kind)
        {
            var style = mapStyles.Styles.FirstOrDefault(s => s.Id == id && s.Kind == kind) ??
                        mapStyles.Styles.FirstOrDefault(s => s.Kind == kind &&
                                                             string.Equals(s.Name, name, StringComparison.CurrentCultureIgnoreCase));
            return style == null ? 0 : labels.Count(label => label.Kind == kind && label.Style.Id == style.Id);
        }

        foreach (var style in Styles(Working))
            if (style.Id != null) counts[style.Id] = CountFor(style.Id, style.Name, style.LabelKind);
        foreach (var move in Working.LabelStyleMoves ?? new List<LabelStyleMove>())
            if (move.ToId != null && counts.ContainsKey(move.ToId))
                counts[move.ToId] += CountFor(move.FromId, move.FromName, move.LabelKind);
        return counts;
    }

    /// <summary>Changes the selected style, as one step to undo.</summary>
    private void ChangeStyle(Action<ThemeLabelStyle> change)
    {
        var id = _selectedStyleId;
        var kind = StyleKind;
        Change(theme =>
        {
            var style = Styles(theme).FirstOrDefault(s => s.Id == id && s.LabelKind == kind);
            if (style != null) change(style);
        });
    }

    public bool HasSelectedStyle => SelectedStyle != null;

    public string StylesTitle => IsNotesTab
        ? Strings.Get("mapTheme.noteStyles", "Note styles")
        : Strings.Get("mapTheme.labelStyles", "Label styles");

    public string StylesHint => IsNotesTab
        ? Strings.Get("mapTheme.notesAreMarkdown", "Notes are Markdown: headings, lists, tables and room links.")
        : Strings.Get("mapTheme.labelsAreOneLine", "Labels are one line of plain text: titles, names, short marks on the map.");

    /// <summary>The map's canvas colour, behind the styles.</summary>
    public IBrush CanvasBrush => Working.ColorOf("canvas", CoreColor.White).ToBrush();

    /// <summary>No style chosen: its toolbar goes (a click away from the styles, as on Map style).</summary>
    public void ClearStyleSelection()
    {
        if (_selectedStyleId == null) return;
        _selectedStyleId = null;
        RefreshStyles();
    }

    /// <summary>Chooses a style (by id), as clicking it does.</summary>
    public void SelectStyle(string? id)
    {
        _selectedStyleId = id;
        RefreshStyles();
    }

    // ---- the selected style's look

    public string? StyleFontName
    {
        get => SelectedStyle?.ToStyle() is { } style ? LabelStyleSet.Resolve(style).FontName : null;
        set
        {
            if (!string.IsNullOrWhiteSpace(value)) ChangeStyle(style => style.Font = value);
        }
    }

    public string StyleFontSize => SelectedStyle?.ToStyle() is { } style ? LabelStyleSet.Resolve(style).FontSize.ToString("0.#") : string.Empty;

    private float SelectedSize => SelectedStyle?.ToStyle() is { } style ? LabelStyleSet.Resolve(style).FontSize : 10;

    public void StyleLarger()
    {
        var size = SelectedSize;
        ChangeStyle(style => style.Size = Math.Min(64, size + 1));
    }

    public void StyleSmaller()
    {
        var size = SelectedSize;
        ChangeStyle(style => style.Size = Math.Max(4, size - 1));
    }

    public bool StyleBold
    {
        get => SelectedStyle?.Bold == true;
        set => ChangeStyle(style => style.Bold = value);
    }

    public bool StyleItalic
    {
        get => SelectedStyle?.Italic == true;
        set => ChangeStyle(style => style.Italic = value);
    }

    private static CoreColor ColorOr(string? html, CoreColor fallback)
    {
        if (string.IsNullOrWhiteSpace(html)) return fallback;
        try
        {
            return ColorTranslator.FromHtml(html);
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    private static string Html(CoreColor color) => ColorTranslator.ToHtml(color);

    public CoreColor StyleTextColor
    {
        get => ColorOr(SelectedStyle?.Text, CoreColor.Black);
        set => ChangeStyle(style => style.Text = Html(value));
    }

    /// <summary>The outline's line: None for no outline.</summary>
    public BorderDashStyle StyleOutline
    {
        get => Enum.TryParse<BorderDashStyle>(SelectedStyle?.Outline, true, out var outline) ? outline : BorderDashStyle.None;
        set => ChangeStyle(style => style.Outline = value.ToString());
    }

    public IReadOnlyList<BorderDashStyle> OutlineStyles { get; } =
        [BorderDashStyle.None, BorderDashStyle.Solid, BorderDashStyle.Dash, BorderDashStyle.Dot, BorderDashStyle.DashDot];

    public CoreColor StyleOutlineColor
    {
        get => ColorOr(SelectedStyle?.OutlineColor, CoreColor.Black);
        set => ChangeStyle(style => style.OutlineColor = Html(value));
    }

    public bool StyleHasFill
    {
        get => SelectedStyle?.Background == true;
        set => ChangeStyle(style => style.Background = value);
    }

    public CoreColor StyleFillColor
    {
        get => ColorOr(SelectedStyle?.BackgroundColor, CoreColor.White);
        set => ChangeStyle(style =>
        {
            style.BackgroundColor = Html(value);
            style.Background = true;
        });
    }

    private RoomShape StyleShape
    {
        get => Enum.TryParse<RoomShape>(SelectedStyle?.Shape, true, out var shape) ? shape : RoomShape.SquareCorners;
        set => ChangeStyle(style => style.Shape = value.ToString());
    }

    public bool StyleIsSquare { get => StyleShape == RoomShape.SquareCorners; set { if (value) StyleShape = RoomShape.SquareCorners; } }
    public bool StyleIsRounded { get => StyleShape == RoomShape.RoundedCorners; set { if (value) StyleShape = RoomShape.RoundedCorners; } }
    public bool StyleIsEllipse { get => StyleShape == RoomShape.Ellipse; set { if (value) StyleShape = RoomShape.Ellipse; } }
    public bool StyleIsOctagonal { get => StyleShape == RoomShape.Octagonal; set { if (value) StyleShape = RoomShape.Octagonal; } }

    /// <summary>Where the text sits across: Usual is centred for labels, on the left for notes.</summary>
    public LabelAlign StyleAlign
    {
        get => Enum.TryParse<LabelAlign>(SelectedStyle?.Align, true, out var align) ? align : LabelAlign.Usual;
        set => ChangeStyle(style => style.Align = value.ToString());
    }

    /// <summary>Where the text sits up and down.</summary>
    public LabelVerticalAlign StyleVerticalAlign
    {
        get => Enum.TryParse<LabelVerticalAlign>(SelectedStyle?.VerticalAlign, true, out var align) ? align : LabelVerticalAlign.Usual;
        set => ChangeStyle(style => style.VerticalAlign = value.ToString());
    }

    // ---- notes: headings, links and lines

    /// <summary>A top heading's size; "auto" when it's in proportion to the text.</summary>
    public string HeadingSize => SelectedStyle is { HeadingSize: > 0 } style
        ? style.HeadingSize.ToString("0.#")
        : Strings.Get("mapTheme.auto", "auto");

    private float CurrentHeadingSize => SelectedStyle is { HeadingSize: > 0 } style ? style.HeadingSize : (float)Math.Round(SelectedSize * 1.6);

    public void HeadingLarger()
    {
        var size = CurrentHeadingSize;
        ChangeStyle(style => style.HeadingSize = Math.Min(64, size + 1));
    }

    public void HeadingSmaller()
    {
        var size = CurrentHeadingSize;
        ChangeStyle(style => style.HeadingSize = Math.Max(4, size - 1));
    }

    public CoreColor HeadingColor
    {
        get => ColorOr(SelectedStyle?.HeadingColor, StyleTextColor);
        set => ChangeStyle(style => style.HeadingColor = Html(value));
    }

    public CoreColor LinkColor
    {
        get => ColorOr(SelectedStyle?.LinkColor, ResolvedLabelStyle.UsualLinkColor);
        set => ChangeStyle(style => style.LinkColor = Html(value));
    }

    /// <summary>Table lines and lines across.</summary>
    public CoreColor RuleColor
    {
        get => ColorOr(SelectedStyle?.RuleColor, Working.ColorOf("border", CoreColor.Black));
        set => ChangeStyle(style => style.RuleColor = Html(value));
    }

    // ---- adding, duplicating, renaming and deleting styles

    /// <summary>A new style, with the first style's look, at the end; selected.</summary>
    public void NewStyle()
    {
        if (!IsEditable || !IsStylesTab) return;
        var kind = StyleKind;
        var id = LabelStyleSet.NewId();
        Change(theme =>
        {
            var styles = Styles(theme);
            var first = styles.FirstOrDefault(s => s.LabelKind == kind);
            var style = first?.Clone() ?? new ThemeLabelStyle { Kind = kind.ToString() };
            style.Id = id;
            style.Name = UniqueName(styles, kind, kind == LabelKind.Note
                ? Strings.Get("mapTheme.newNoteStyle", "New note style")
                : Strings.Get("mapTheme.newLabelStyle", "New label style"));
            var last = styles.FindLastIndex(s => s.LabelKind == kind);
            styles.Insert(last + 1, style);
        });
        _selectedStyleId = id;
        RefreshStyles();
    }

    /// <summary>A copy of the selected style ("Title copy"), straight after it; selected.</summary>
    public void DuplicateStyle()
    {
        if (!IsEditable || SelectedStyle is not { } selected) return;
        var kind = StyleKind;
        var id = LabelStyleSet.NewId();
        var fromId = selected.Id;
        Change(theme =>
        {
            var styles = Styles(theme);
            var from = styles.FirstOrDefault(s => s.Id == fromId && s.LabelKind == kind);
            if (from == null) return;
            var copy = from.Clone();
            copy.Id = id;
            copy.Name = UniqueName(styles, kind, Strings.Text("mapTheme.styleCopy", "{0} copy", from.Name));
            styles.Insert(styles.IndexOf(from) + 1, copy);
        });
        _selectedStyleId = id;
        RefreshStyles();
    }

    private static string UniqueName(List<ThemeLabelStyle> styles, LabelKind kind, string name)
    {
        var taken = styles.Where(s => s.LabelKind == kind).Select(s => s.Name).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        var unique = name;
        for (var n = 2; taken.Contains(unique); n++) unique = $"{name} {n}";
        return unique;
    }

    /// <summary>Renames a style (typed over its name in the list): made unique among its kind.</summary>
    private void Rename(string? id, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var kind = StyleKind;
        Change(theme =>
        {
            var styles = Styles(theme);
            var style = styles.FirstOrDefault(s => s.Id == id && s.LabelKind == kind);
            if (style == null || style.Name == name.Trim()) return;
            style.Name = UniqueName(styles.Where(s => s != style).ToList(), kind, name.Trim());
        });
    }

    /// <summary>A style is chosen, in a theme that can be changed.</summary>
    public bool CanDuplicateStyle => IsEditable && SelectedStyle != null;

    /// <summary>Not the last of its kind: there must be one for new labels and notes.</summary>
    public bool CanDeleteStyle => IsEditable && SelectedStyle != null &&
                                  Styles(Working).Count(style => style.LabelKind == StyleKind) > 1;

    /// <summary>How many of the map's labels or notes the selected style has.</summary>
    public int SelectedStyleUses => SelectedStyle?.Id is { } id && Uses().TryGetValue(id, out var count) ? count : 0;

    /// <summary>The other styles of its kind, that its labels could go to.</summary>
    public IReadOnlyList<(string Id, string Name)> OtherStyles =>
        Styles(Working).Where(style => style.LabelKind == StyleKind && style.Id != _selectedStyleId)
            .Select(style => (style.Id ?? string.Empty, style.Name ?? string.Empty)).ToList();

    /// <summary>
    ///   Deletes the selected style; when the theme is applied its labels go to <paramref name="moveToId" /> (or the
    ///   first style of its kind).
    /// </summary>
    public void DeleteStyle(string? moveToId)
    {
        if (!CanDeleteStyle || SelectedStyle is not { } selected) return;
        var kind = StyleKind;
        var (id, name) = (selected.Id, selected.Name);
        Change(theme =>
        {
            var styles = Styles(theme);
            var style = styles.FirstOrDefault(s => s.Id == id && s.LabelKind == kind);
            if (style == null) return;
            styles.Remove(style);
            var to = moveToId ?? styles.FirstOrDefault(s => s.LabelKind == kind)?.Id;
            theme.LabelStyleMoves ??= new List<LabelStyleMove>();
            // labels already on their way to this style go on to the new one
            foreach (var earlier in theme.LabelStyleMoves.Where(move => move.ToId == id)) earlier.ToId = to;
            theme.LabelStyleMoves.Add(new LabelStyleMove { FromId = id, FromName = name, Kind = kind.ToString(), ToId = to });
        });
        _selectedStyleId = moveToId;
        RefreshStyles();
    }

    // ---- the status bar

    public string StatusName => SelectedStyle?.Name ?? string.Empty;

    public string StatusUse
    {
        get
        {
            if (SelectedStyle == null) return string.Empty;
            var count = SelectedStyleUses;
            if (count == 0) return Strings.Get("mapTheme.notUsedYet", "Not used yet");
            return IsNotesTab
                ? count == 1 ? Strings.Get("mapTheme.usedByOneNote", "Used by 1 note") : Strings.Text("mapTheme.usedByNotes", "Used by {0} notes", count)
                : count == 1 ? Strings.Get("mapTheme.usedByOneLabel", "Used by 1 label") : Strings.Text("mapTheme.usedByLabels", "Used by {0} labels", count);
        }
    }

    public string StatusNew
    {
        get
        {
            var first = Styles(Working).FirstOrDefault(style => style.LabelKind == StyleKind);
            if (first == null) return string.Empty;
            return IsNotesTab
                ? Strings.Text("mapTheme.newNotesUse", "New notes use \"{0}\"", first.Name)
                : Strings.Text("mapTheme.newLabelsUse", "New labels use \"{0}\"", first.Name);
        }
    }

    /// <summary>Opens the designer at a tab, with a style selected (from a label's Style tab).</summary>
    public void ShowStyle(LabelKind kind, string? styleId)
    {
        Tab = kind == LabelKind.Note ? NotesTab : LabelsTab;
        var theme = Styles(Working);
        var mapStyle = LabelStyles.Current.Styles.FirstOrDefault(style => style.Id == styleId);
        _selectedStyleId = theme.FirstOrDefault(style => style.Id == styleId && style.LabelKind == kind)?.Id ??
                           theme.FirstOrDefault(style => style.LabelKind == kind &&
                                                         string.Equals(style.Name, mapStyle?.Name, StringComparison.CurrentCultureIgnoreCase))?.Id;
        RefreshStyles();
    }
}

/// <summary>A style on the Notes or Labels tab: its name and a sample in its look.</summary>
public sealed partial class ThemeStyleRow : ObservableObject
{
    /// <summary>The least a label's row is: a large font makes it taller (LabelStylePreview measures it).</summary>
    public const double LabelHeight = 56;
    public const double NoteHeight = 150;

    private readonly Action<string?, string> _rename;

    public ThemeStyleRow(string? id, string? name, ResolvedLabelStyle look, string sample, bool markdown, CoreColor canvas,
        CoreColor grid, CoreColor rule, bool isSelected, int uses, Action<string?, string> rename)
    {
        Id = id;
        _name = name ?? string.Empty;
        Look = look;
        Sample = sample;
        Markdown = markdown;
        CanvasColor = canvas;
        GridColor = grid;
        RuleColor = rule;
        IsSelected = isSelected;
        Uses = uses;
        _rename = rename;
    }

    public string? Id { get; }
    public ResolvedLabelStyle Look { get; }
    public string Sample { get; }
    public bool Markdown { get; }
    public CoreColor CanvasColor { get; }
    public CoreColor GridColor { get; }
    public CoreColor RuleColor { get; }
    public bool IsSelected { get; }
    public bool IsNotSelected => !IsSelected;
    public int Uses { get; }
    public double Height => Markdown ? NoteHeight : LabelHeight;

    /// <summary>Its name: typed over (when it's the one selected) to rename it.</summary>
    [ObservableProperty]
    private string _name;

    partial void OnNameChanged(string value) => _rename(Id, value);
}
