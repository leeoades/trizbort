using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Trizbort.Avalonia.Localisation;
using Trizbort.Setup;

namespace Trizbort.Avalonia.Controls;

/// <summary>
///   The fonts to choose from, in groups that fold: the ones the map uses, then sans serif, serif, script and
///   handwriting, fixed width, decorative, symbols and the rest (Lee, 8 Dec 2026). Each name is drawn in its own font;
///   a symbol font's name is drawn in the usual font, with a sample beside it. Typing in the search box shows every
///   group's matches. The groups that are open stay open while Recast runs, and the chosen font's group opens.
/// </summary>
public partial class FontList : UserControl
{
    public static readonly StyledProperty<string?> SelectedFamilyProperty =
        AvaloniaProperty.Register<FontList, string?>(nameof(SelectedFamily),
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<IReadOnlyList<string>?> FamiliesProperty =
        AvaloniaProperty.Register<FontList, IReadOnlyList<string>?>(nameof(Families));

    public static readonly StyledProperty<IReadOnlyList<string>?> MapFamiliesProperty =
        AvaloniaProperty.Register<FontList, IReadOnlyList<string>?>(nameof(MapFamilies));

    public static readonly StyledProperty<bool> IncludeDefaultEntryProperty =
        AvaloniaProperty.Register<FontList, bool>(nameof(IncludeDefaultEntry));

    /// <summary>A heading: a group of fonts, open or folded.</summary>
    internal sealed record GroupRow(string Key, string Title, int Count, bool IsOpen);

    /// <summary>A font: <see cref="Name" /> is its family ("" for the default), <see cref="Text" /> what the list says.</summary>
    internal sealed record FontRow(string Name, string Text, bool IsSymbol);

    private const string MapGroup = "map";

    // the groups open while Recast runs: the map's fonts to start with
    private static readonly HashSet<string> _open = new(StringComparer.Ordinal) { MapGroup };

    private bool _loading;
    private int _lastIndex = -1;

    public FontList()
    {
        InitializeComponent();
        FamilyList.ItemTemplate = new FuncDataTemplate<object>((row, _) => Draw(row));
        FamilyList.AddHandler(PointerPressedEvent, OnListPointerPressed, RoutingStrategies.Tunnel);
        FamilyList.AddHandler(PointerReleasedEvent, OnListPointerReleased, RoutingStrategies.Bubble, true);
    }

    /// <summary>The chosen family; "" is the default font (with <see cref="IncludeDefaultEntry" />).</summary>
    public string? SelectedFamily
    {
        get => GetValue(SelectedFamilyProperty);
        set => SetValue(SelectedFamilyProperty, value);
    }

    /// <summary>The families to offer; null (the usual) means the installed fonts.</summary>
    public IReadOnlyList<string>? Families
    {
        get => GetValue(FamiliesProperty);
        set => SetValue(FamiliesProperty, value);
    }

    /// <summary>The fonts in "In this map"; null (the usual) means the open map's.</summary>
    public IReadOnlyList<string>? MapFamilies
    {
        get => GetValue(MapFamiliesProperty);
        set => SetValue(MapFamiliesProperty, value);
    }

    /// <summary>Whether to offer "(Default)": the app's own font.</summary>
    public bool IncludeDefaultEntry
    {
        get => GetValue(IncludeDefaultEntryProperty);
        set => SetValue(IncludeDefaultEntryProperty, value);
    }

    /// <summary>The user picked a font in the list (clicking it or moving to it).</summary>
    public event EventHandler? FamilyPicked;

    /// <summary>The user clicked a font or pressed Enter: they're done.</summary>
    public event EventHandler? Confirmed;

    /// <summary>What the list shows now (tests).</summary>
    internal IReadOnlyList<object> Rows => FamilyList.ItemsSource as IReadOnlyList<object> ?? Array.Empty<object>();

    internal string Filter
    {
        get => FilterBox.Text ?? string.Empty;
        set
        {
            FilterBox.Text = value;
            Rebuild();
        }
    }

    private static string DefaultText => Strings.Get("fontPicker.default", "(Default)");
    private static string NotInstalledSuffix => Strings.Get("fontPicker.notInstalled", " (not installed)");
    private static string MapHeading => Strings.Get("fonts.inThisMap", "In this map");

    /// <summary>Starts again: no search, the chosen font's group open and the list at it.</summary>
    public void Reload()
    {
        var chosen = SelectedFamily;
        if (!string.IsNullOrEmpty(chosen)) _open.Add(FontCatalogue.KindOf(chosen).ToString());
        _loading = true;
        try
        {
            FilterBox.Text = string.Empty;
        }
        finally
        {
            _loading = false;
        }
        Rebuild();
        if (FamilyList.SelectedItem != null) FamilyList.ScrollIntoView(FamilyList.SelectedItem);
    }

    public void FocusSearch() => FilterBox.Focus();

    /// <summary>Opens or folds a group.</summary>
    internal void ToggleGroup(string key)
    {
        if (!_open.Remove(key)) _open.Add(key);
        Rebuild();
    }

    private void Rebuild()
    {
        var families = (Families ?? FontCatalogue.Installed()).Where(name => !string.IsNullOrWhiteSpace(name)).ToList();
        var installed = new HashSet<string>(families, StringComparer.OrdinalIgnoreCase);
        var filter = FilterBox.Text?.Trim() ?? string.Empty;
        bool Matches(string text) => filter.Length == 0 || text.Contains(filter, StringComparison.CurrentCultureIgnoreCase);
        FontRow Row(string name) => new(name, installed.Contains(name) ? name : name + NotInstalledSuffix,
            FontCatalogue.KindOf(name) == FontKind.Symbol);

        var rows = new List<object>();
        if (IncludeDefaultEntry && Matches(DefaultText)) rows.Add(new FontRow(string.Empty, DefaultText, false));

        var chosen = SelectedFamily ?? string.Empty;
        var map = (MapFamilies ?? FontCatalogue.MapFamilies()).ToList();
        if (chosen.Length > 0 && !installed.Contains(chosen) &&
            !map.Contains(chosen, StringComparer.OrdinalIgnoreCase) && Matches(chosen))
            rows.Add(Row(chosen));

        void Group(string key, string title, IReadOnlyList<string> names)
        {
            var found = names.Where(Matches).ToList();
            if (found.Count == 0) return;
            var open = filter.Length > 0 || _open.Contains(key);
            rows.Add(new GroupRow(key, title, found.Count, open));
            if (open) rows.AddRange(found.Select(Row));
        }

        Group(MapGroup, MapHeading, map);
        var byKind = families.GroupBy(FontCatalogue.KindOf).ToDictionary(group => group.Key, group => group.ToList());
        foreach (var kind in FontKinds.Order)
            if (byKind.TryGetValue(kind, out var names))
                Group(kind.ToString(), FontCatalogue.Heading(kind), names);

        var wasLoading = _loading;
        _loading = true;
        try
        {
            FamilyList.ItemsSource = rows;
            FamilyList.SelectedItem = rows.OfType<FontRow>()
                .FirstOrDefault(row => string.Equals(row.Name, chosen, StringComparison.OrdinalIgnoreCase));
            _lastIndex = FamilyList.SelectedIndex;
        }
        finally
        {
            _loading = wasLoading;
        }
    }

    private static Control Draw(object? row)
    {
        switch (row)
        {
            case GroupRow group:
                var heading = new TextBlock
                {
                    Text = (group.IsOpen ? "▾  " : "▸  ") + group.Title,
                    FontWeight = FontWeight.SemiBold, FontSize = 12, VerticalAlignment = VerticalAlignment.Center
                };
                var count = new TextBlock
                {
                    Text = group.Count.ToString(), FontSize = 11, Opacity = 0.6, Margin = new Thickness(8, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                return new StackPanel
                {
                    Orientation = Orientation.Horizontal, Margin = new Thickness(-4, 4, 0, 0), Children = { heading, count }
                };
            case FontRow font when font.IsSymbol:
                return new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(12, 0, 0, 0),
                    Children = {
                        new TextBlock { Text = font.Text, FontSize = 13, VerticalAlignment = VerticalAlignment.Center },
                        new TextBlock
                        {
                            Text = Strings.Get("fontPicker.symbolSample", "AaBb123"), FontFamily = new FontFamily(font.Name), FontSize = 14, Opacity = 0.7,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    }
                };
            case FontRow font:
                return new TextBlock
                {
                    Text = font.Text, FontSize = 14, Margin = new Thickness(12, 0, 0, 0),
                    FontFamily = font.Name.Length == 0 ? FontFamily.Default : new FontFamily(font.Name)
                };
            default:
                return new TextBlock();
        }
    }

    private void OnFilterChanged(object? sender, TextChangedEventArgs e)
    {
        if (!_loading) Rebuild();
    }

    private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var index = FamilyList.SelectedIndex;
        if (FamilyList.SelectedItem is GroupRow)
        {
            // the keys landed on a heading: go on to the next font that way
            var down = index >= _lastIndex;
            var rows = Rows;
            var next = -1;
            for (var i = index; i >= 0 && i < rows.Count; i += down ? 1 : -1)
                if (rows[i] is FontRow) { next = i; break; }
            if (next < 0)
                for (var i = index; i >= 0 && i < rows.Count; i += down ? -1 : 1)
                    if (rows[i] is FontRow) { next = i; break; }
            _loading = true;
            try
            {
                FamilyList.SelectedIndex = next >= 0 ? next : _lastIndex;
            }
            finally
            {
                _loading = false;
            }
            index = FamilyList.SelectedIndex;
            if (FamilyList.SelectedItem is not FontRow) return;
        }

        _lastIndex = index;
        if (FamilyList.SelectedItem is FontRow font)
        {
            SelectedFamily = font.Name;
            FamilyPicked?.Invoke(this, EventArgs.Empty);
        }
    }

    private static object? RowAt(RoutedEventArgs e) => (e.Source as StyledElement)?.DataContext;

    private void OnListPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (RowAt(e) is not GroupRow group) return;
        // a heading opens or folds its group; it isn't chosen
        e.Handled = true;
        ToggleGroup(group.Key);
    }

    private void OnListPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (RowAt(e) is FontRow && e.InitialPressMouseButton == MouseButton.Left) Confirmed?.Invoke(this, EventArgs.Empty);
    }

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && FamilyList.SelectedItem is FontRow)
        {
            Confirmed?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }

    private void OnFilterKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down:
                var first = Rows.OfType<FontRow>().FirstOrDefault();
                if (first != null)
                {
                    FamilyList.SelectedItem = first;
                    (FamilyList.ContainerFromItem(first) as Control)?.Focus();
                }
                e.Handled = true;
                break;
            case Key.Enter:
                if (FamilyList.SelectedItem is FontRow) Confirmed?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;
        }
    }
}
