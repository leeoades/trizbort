using Trizbort.Avalonia.Localisation;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using Trizbort.Avalonia.Controls;
using Trizbort.Avalonia.Services;
using Trizbort.Avalonia.ViewModels;

namespace Trizbort.Avalonia.Views.Dialogs;

/// <summary>
///   Map Theme: the themes on the left; on the right the chosen one on a sample map. Click a part of the sample (a room
///   name, a join, a room...) and a small toolbar appears beside it, placed off the rooms, to change it. The object list
///   can be dragged round its room. Built-in themes are duplicated to be changed. Apply puts the look on the map (and
///   keeps changes to your themes); Cancel throws changes away. Lee, 29 Nov 2026.
/// </summary>
public partial class MapThemeDialog : Window
{
    private MapThemeViewModel? _vm;
    private ThemeDesignerViewModel? _designer;
    private Point? _dragStart;
    private bool _dragging;
    private Rect _dragFrom;

    public MapThemeDialog()
    {
        InitializeComponent();
        DialogFocus.Prepare(this);
        Sample.PointerPressed += OnSamplePressed;
        Sample.PointerMoved += OnSampleMoved;
        Sample.PointerReleased += (_, _) =>
        {
            _dragStart = null;
            _dragging = false;
            Sample.ShowsObjectSpots = false;
        };
        Sample.PointerCaptureLost += (_, _) => Sample.ShowsObjectSpots = false;
        Sample.Drawn += (_, _) => Dispatcher.UIThread.Post(PlaceToolbar, DispatcherPriority.Background);
        Toolbar.SizeChanged += (_, _) => PlaceToolbar();
        Overlay.SizeChanged += (_, _) => PlaceToolbar();
        // the Labels and Notes tabs: click a style for its toolbar, click away from them to put it away
        StyleToolbar.SizeChanged += (_, _) => PlaceStyleToolbar();
        StylesOverlay.SizeChanged += (_, _) => PlaceStyleToolbar();
        StyleList.AddHandler(PointerPressedEvent, OnStyleListPressed, RoutingStrategies.Tunnel);
        StyleList.AddHandler(ScrollViewer.ScrollChangedEvent, (_, _) => PlaceStyleToolbar());
        KeyDown += OnKeyDown;
        // the chosen theme in view when the dialog opens (Lee, 30 Nov 2026)
        Opened += (_, _) => Dispatcher.UIThread.Post(ShowChosenTheme, DispatcherPriority.Background);
        DataContextChanged += (_, _) =>
        {
            if (_vm != null) _vm.PropertyChanged -= OnViewModelChanged;
            _vm = DataContext as MapThemeViewModel;
            if (_vm == null) return;
            _vm.PropertyChanged += OnViewModelChanged;
            UseDesigner(_vm.Designer);
        };
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MapThemeViewModel.Designer) or nameof(MapThemeViewModel.SelectedEntry))
            UseDesigner(_vm?.Designer);
        if (e.PropertyName is nameof(MapThemeViewModel.SelectedEntry)) ShowChosenTheme();
    }

    /// <summary>Scrolls the theme list to the chosen theme.</summary>
    private void ShowChosenTheme()
    {
        if (_vm?.SelectedEntry is { } entry) ThemeList.ScrollIntoView(entry);
    }

    private void UseDesigner(ThemeDesignerViewModel? designer)
    {
        if (ReferenceEquals(designer, _designer)) return;
        if (_designer != null)
        {
            _designer.Changed -= OnDesignChanged;
            _designer.PropertyChanged -= OnDesignerPropertyChanged;
        }

        _designer = designer;
        if (_designer != null)
        {
            _designer.Changed += OnDesignChanged;
            _designer.PropertyChanged += OnDesignerPropertyChanged;
        }

        OnDesignChanged(null, EventArgs.Empty);
    }

    private void OnDesignerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ThemeDesignerViewModel.Selected)) OnDesignChanged(null, EventArgs.Empty);
        if (e.PropertyName is nameof(ThemeDesignerViewModel.SelectedStyleRow) or nameof(ThemeDesignerViewModel.HasSelectedStyle))
            Dispatcher.UIThread.Post(PlaceStyleToolbar, DispatcherPriority.Background);
    }

    /// <summary>A press on the list but not on a style: nothing chosen, so its toolbar goes.</summary>
    private void OnStyleListPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_designer == null || e.Source is not Visual source) return;
        for (var v = source; v != null && !ReferenceEquals(v, StyleList); v = v.GetVisualParent())
            if (v is ListBoxItem or ScrollBar) return;
        _designer.ClearStyleSelection();
    }

    /// <summary>
    ///   Puts the chosen style's toolbar beside it, as Map style's toolbar is put beside its part: under it if it fits,
    ///   else above it, else over the end of the list away from it.
    /// </summary>
    private void PlaceStyleToolbar()
    {
        if (_designer?.SelectedStyleRow is not { } row || StyleList.ContainerFromItem(row) is not Control item ||
            !item.IsEffectivelyVisible)
            return;

        var top = item.TranslatePoint(new Point(0, 0), StylesOverlay) ?? default;
        var bounds = new Rect(top, item.Bounds.Size);
        StyleToolbar.Measure(Size.Infinity);
        var size = StyleToolbar.DesiredSize;
        var area = new Rect(StylesOverlay.Bounds.Size).Deflate(4);
        const double gap = 6;
        // lined up with the sample, not the name
        var x = Math.Clamp(bounds.X + 140, area.X, Math.Max(area.X, area.Right - size.Width));
        double y;
        if (bounds.Bottom + gap + size.Height <= area.Bottom) y = bounds.Bottom + gap;
        else if (bounds.Y - gap - size.Height >= area.Y) y = bounds.Y - gap - size.Height;
        else
        {
            // no room above or below (a tall note in a short window): beside it at the right, over as little as can be
            x = Math.Max(area.X, area.Right - size.Width);
            y = Math.Clamp(bounds.Y, area.Y, Math.Max(area.Y, area.Bottom - size.Height));
        }

        var left = Canvas.GetLeft(StyleToolbar);
        var oldTop = Canvas.GetTop(StyleToolbar);
        if (double.IsNaN(left) || Math.Abs(left - x) > 0.5) Canvas.SetLeft(StyleToolbar, x);
        if (double.IsNaN(oldTop) || Math.Abs(oldTop - y) > 0.5) Canvas.SetTop(StyleToolbar, y);
    }

    private void OnDesignChanged(object? sender, EventArgs e)
    {
        Sample.Look = _designer?.Working;
        Sample.Selected = _designer?.Selected ?? ThemeSampleElement.None;
        Sample.InvalidateVisual();
        Dispatcher.UIThread.Post(PlaceToolbar, DispatcherPriority.Background);
    }

    /// <summary>
    ///   Puts the toolbar beside the chosen part, where it covers no sample room if it can: above, below, right or left
    ///   of it, else wherever covers least.
    /// </summary>
    private void PlaceToolbar()
    {
        if (_designer == null)
        {
            Toolbar.IsVisible = false;
            return;
        }

        Toolbar.IsVisible = _designer.Selected != ThemeSampleElement.None;
        var origin = Sample.TranslatePoint(new Point(0, 0), Overlay) ?? default;
        var part = Sample.BoundsOf(_designer.Selected);
        // the same part in the other room (the Cellar's name): kept clear too
        var others = Sample.PartsOf(_designer.Selected).Skip(1).Select(r => r.Translate(new Vector(origin.X, origin.Y)).Inflate(5)).ToList();
        if (_designer.Selected == ThemeSampleElement.Canvas || part == default) part = new Rect(Sample.Bounds.Width / 2, 0, 0, 0);
        part = part.Translate(new Vector(origin.X, origin.Y));
        var shift = new Vector(origin.X, origin.Y);
        var rooms = Sample.RoomBounds.Select(r => r.Translate(shift).Inflate(6)).ToList();
        var join = Sample.BoundsOf(ThemeSampleElement.Join).Translate(shift);
        // around the part, and around the room it's in, so text in a room puts the toolbar off the room
        var around = rooms.Where(r => r.Intersects(part)).Aggregate(part, (u, r) => u.Union(r));
        // its size now: when it has just appeared it hasn't been measured yet
        Toolbar.Measure(Size.Infinity);
        var size = Toolbar.DesiredSize;
        var area = new Rect(Overlay.Bounds.Size).Deflate(4);
        const double gap = 10;
        var spots = new List<Point>();
        foreach (var r in new[] { part, around })
        {
            spots.Add(new Point(r.Center.X - size.Width / 2, r.Y - size.Height - gap));
            spots.Add(new Point(r.Center.X - size.Width / 2, r.Bottom + gap));
            spots.Add(new Point(r.Right + gap, r.Center.Y - size.Height / 2));
            spots.Add(new Point(r.X - size.Width - gap, r.Center.Y - size.Height / 2));
            spots.Add(new Point(r.X, r.Y - size.Height - gap));
            spots.Add(new Point(r.X, r.Bottom + gap));
            spots.Add(new Point(r.Right - size.Width, r.Bottom + gap));
        }

        // and anywhere else in the sample (Lee, 29 Nov 2026: the objects' toolbar sat on the objects, as every spot
        // beside them was off the edge): a grid of spots, so one clear of the part is found if there is one
        const double step = 12;
        for (var y = area.Y; y <= area.Bottom - size.Height; y += step)
        for (var x = area.X; x <= area.Right - size.Width; x += step)
            spots.Add(new Point(x, y));

        var candidates = spots.Select(p => new Rect(
            Math.Clamp(p.X, area.X, Math.Max(area.X, area.Right - size.Width)),
            Math.Clamp(p.Y, area.Y, Math.Max(area.Y, area.Bottom - size.Height)), size.Width, size.Height)).ToList();
        static double Overlap(Rect a, Rect b) => a.Intersect(b) is var i && i.Width > 0 && i.Height > 0 ? i.Width * i.Height : 0;
        // never over the part being edited if it can be helped, then as little room and join as can be, then near it
        var keepClear = part.Inflate(gap / 2);
        double Covered(Rect r) => (Overlap(r, keepClear) + others.Sum(other => Overlap(r, other))) * 1000 +
                                  rooms.Sum(room => Overlap(r, room)) + Overlap(r, join) * 0.5;
        var best = candidates.OrderBy(Covered).ThenBy(r => Point.Distance(r.Center, part.Center)).First();

        // unset at first (NaN), so compare with care
        var left = Canvas.GetLeft(Toolbar);
        var top = Canvas.GetTop(Toolbar);
        if (double.IsNaN(left) || Math.Abs(left - best.X) > 0.5) Canvas.SetLeft(Toolbar, best.X);
        if (double.IsNaN(top) || Math.Abs(top - best.Y) > 0.5) Canvas.SetTop(Toolbar, best.Y);
    }

    private void OnSamplePressed(object? sender, PointerPressedEventArgs e)
    {
        if (_designer == null) return;
        var point = e.GetPosition(Sample);
        var hit = Sample.HitTest(point);
        _designer.Selected = hit;
        _dragStart = hit == ThemeSampleElement.Objects && _designer.IsEditable ? point : null;
        _dragging = false;
        // where the list was held, so it moves with the pointer
        _dragFrom = Sample.PartsOf(ThemeSampleElement.Objects).FirstOrDefault();
        Dispatcher.UIThread.Post(PlaceToolbar, DispatcherPriority.Background);
    }

    // drag the object list round its room: it goes to whichever spot beside the room, or inside it, is nearest where
    // it's held; the gap stays (the toolbar sets it)
    private void OnSampleMoved(object? sender, PointerEventArgs e)
    {
        if (_designer == null || _dragStart is not { } start) return;
        var point = e.GetPosition(Sample);
        if (!_dragging)
        {
            if (Math.Abs(point.X - start.X) + Math.Abs(point.Y - start.Y) < 4) return;
            _dragging = true;
            _designer.BeginDrag();
            // show every spot it can go while it's held
            Sample.ShowsObjectSpots = true;
        }

        var held = _dragFrom.Translate(point - start);
        var spot = Sample.ObjectSpotFor(held);
        _designer.PlaceObjects(spot.Side, spot.Inside, _designer.Working.ObjectListOffset);
    }

    private void OnStepClick(object? sender, RoutedEventArgs e)
    {
        var d = _designer;
        if (d == null || sender is not Control { Tag: string step }) return;
        switch (step)
        {
            case "smaller": d.Smaller(); break;
            case "larger": d.Larger(); break;
            case "objectsCloser": d.ObjectsCloser(); break;
            case "objectsFurther": d.ObjectsFurther(); break;
            case "labelCloser": d.LabelCloser(); break;
            case "labelFurther": d.LabelFurther(); break;
            case "cornerSmaller": d.DarkCornerSmaller(); break;
            case "cornerLarger": d.DarkCornerLarger(); break;
            case "marksFainter": d.MarksFainter(); break;
            case "marksBolder": d.MarksBolder(); break;
            case "thinner": d.Thinner(); break;
            case "thicker": d.Thicker(); break;
            case "smallerArrow": d.SmallerArrow(); break;
            case "biggerArrow": d.BiggerArrow(); break;
            case "shorterStalk": d.ShorterStalk(); break;
            case "longerStalk": d.LongerStalk(); break;
            case "styleSmaller": d.StyleSmaller(); break;
            case "styleLarger": d.StyleLarger(); break;
            case "headingSmaller": d.HeadingSmaller(); break;
            case "headingLarger": d.HeadingLarger(); break;
        }
    }

    // ---- the Notes and Labels tabs (Lee, 4 Dec 2026)

    private void OnNewStyleClick(object? sender, RoutedEventArgs e) => _designer?.NewStyle();

    private void OnDuplicateStyleClick(object? sender, RoutedEventArgs e) => _designer?.DuplicateStyle();

    /// <summary>The style's toolbar's OK: done with it, so the toolbar goes.</summary>
    private void OnStyleOkClick(object? sender, RoutedEventArgs e) => _designer?.ClearStyleSelection();

    private void OnSampleDoneClick(object? sender, RoutedEventArgs e)
    {
        if (_designer != null) _designer.SampleOpen = false;
    }

    /// <summary>
    ///   Deletes the chosen style; when the map has labels or notes in it, asks which style they move to (they move when
    ///   the theme is applied).
    /// </summary>
    private async void OnDeleteStyleClick(object? sender, RoutedEventArgs e)
    {
        if (_designer is not { CanDeleteStyle: true } designer) return;
        var uses = designer.SelectedStyleUses;
        if (uses == 0)
        {
            designer.DeleteStyle(null);
            return;
        }

        var others = designer.OtherStyles;
        var choice = new ComboBox
        {
            ItemsSource = others.Select(other => other.Name).ToList(),
            SelectedIndex = 0,
            MinWidth = 200
        };
        string? target = null;
        var ask = new Window
        {
            Title = Strings.Text("mapTheme.deleteStyleTitle", "Delete Style"),
            Width = 420,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };
        var move = new Button { Content = Strings.Text("mapTheme.moveAndDelete", "_Move and Delete"), IsDefault = true };
        var cancel = new Button { Content = Strings.Text("common.cancel", "Cancel"), IsCancel = true };
        var confirmed = false;
        move.Click += (_, _) =>
        {
            confirmed = true;
            target = choice.SelectedIndex >= 0 && choice.SelectedIndex < others.Count ? others[choice.SelectedIndex].Id : null;
            ask.Close();
        };
        cancel.Click += (_, _) => ask.Close();
        var question = designer.IsNotesTab
            ? uses == 1
                ? Strings.Text("mapTheme.oneNoteUsesThisStyle", "Delete \"{0}\"? 1 note uses this style. Move it to:", designer.StatusName)
                : Strings.Text("mapTheme.notesUseThisStyle", "Delete \"{0}\"? {1} notes use this style. Move them to:", designer.StatusName, uses)
            : uses == 1
                ? Strings.Text("mapTheme.oneLabelUsesThisStyle", "Delete \"{0}\"? 1 label uses this style. Move it to:", designer.StatusName)
                : Strings.Text("mapTheme.labelsUseThisStyle", "Delete \"{0}\"? {1} labels use this style. Move them to:", designer.StatusName, uses);
        ask.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap },
                choice,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { move, cancel }
                }
            }
        };
        await ask.ShowDialog(this);
        if (confirmed) designer.DeleteStyle(target);
    }

    /// <summary>Opens at the Notes or Labels tab with a style chosen (from a label's Style tab).</summary>
    public void ShowStyle(Trizbort.Domain.Enums.LabelKind kind, string? styleId)
    {
        if (_vm?.SelectedEntry?.EnsureDesigner() is { } designer) designer.ShowStyle(kind, styleId);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_designer == null || FocusManager?.GetFocusedElement() is TextBox) return;
        var primary = AvaloniaKeyMapper.IsMacOS ? KeyModifiers.Meta : KeyModifiers.Control;
        if (e.Key == Key.Z && e.KeyModifiers == primary)
        {
            _designer.Undo();
            e.Handled = true;
        }
        else if (e.Key == Key.Y && e.KeyModifiers == primary || e.Key == Key.Z && e.KeyModifiers == (primary | KeyModifiers.Shift))
        {
            _designer.Redo();
            e.Handled = true;
        }
    }

    private void OnUndoClick(object? sender, RoutedEventArgs e) => _designer?.Undo();
    private void OnRedoClick(object? sender, RoutedEventArgs e) => _designer?.Redo();


    private void OnDuplicateClick(object? sender, RoutedEventArgs e)
    {
        if (_vm?.SelectedEntry is not { } entry) return;
        try
        {
            _vm.Duplicate(entry);
            ThemeList.ScrollIntoView(_vm.SelectedEntry!);
            Dispatcher.UIThread.Post(() =>
            {
                NameBox.Focus();
                NameBox.SelectAll();
            }, DispatcherPriority.Background);
        }
        catch (Exception ex)
        {
            _ = ShowErrorAsync(Strings.Text("mapTheme.duplicateError", "Duplicate Theme Error"), Strings.Text("mapTheme.duplicateFailed", "Failed to copy the theme:\n{0}", ex.Message));
        }
    }

    private async void OnImportThemeClick(object? sender, RoutedEventArgs e)
    {
        if (_vm == null) return;
        var storageService = App.Services?.GetService<IStorageService>();
        if (storageService == null) return;

        var path = await storageService.OpenThemeFileAsync(this);
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            _vm.ImportTheme(path);
            ThemeList.ScrollIntoView(_vm.SelectedEntry!);
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(Strings.Text("mapTheme.importError", "Import Theme Error"), Strings.Text("mapTheme.importFailed", "Failed to import theme:\n{0}", ex.Message));
        }
    }

    private async void OnExportThemeClick(object? sender, RoutedEventArgs e)
    {
        if (_vm?.SelectedEntry is not { } entry) return;
        var storageService = App.Services?.GetService<IStorageService>();
        if (storageService == null) return;

        var path = await storageService.SaveThemeFileAsync(this, _vm.SuggestedExportName);
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            MapThemeViewModel.ExportTheme(entry, path);
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(Strings.Text("mapTheme.exportError", "Export Theme Error"), Strings.Text("mapTheme.exportFailed", "Failed to export theme:\n{0}", ex.Message));
        }
    }

    private async void OnDeleteThemeClick(object? sender, RoutedEventArgs e)
    {
        if (_vm?.SelectedEntry is not { IsMine: true } entry) return;
        var dialogService = App.Services?.GetService<IDialogService>();
        if (dialogService != null &&
            !await dialogService.ShowConfirmationAsync(this, Strings.Text("mapTheme.deleteTitle", "Delete Theme"),
                Strings.Text("mapTheme.deleteQuestion", "Delete the theme '{0}'? Maps that use its look keep it; it just leaves this list.", entry.Name)))
            return;
        try
        {
            _vm.DeleteTheme(entry);
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(Strings.Text("mapTheme.deleteError", "Delete Theme Error"), Strings.Text("mapTheme.deleteFailed", "Failed to delete theme:\n{0}", ex.Message));
        }
    }

    private async Task ShowErrorAsync(string title, string message)
    {
        var dialogService = App.Services?.GetService<IDialogService>();
        if (dialogService != null) await dialogService.ShowMessageAsync(this, title, message);
    }

    private async void OnApplyClick(object? sender, RoutedEventArgs e)
    {
        if (_vm is not { CanApply: true } vm) return;
        // a name being typed counts
        Focus();
        vm.ReplaceIndividualStyles = false;
        if (vm.HasIndividualStyles)
        {
            // only asked when some rooms or lines have styling a theme would otherwise leave alone
            var answer = await AskAsync(MapThemeViewModel.ReplaceQuestion, Strings.Text("mapTheme.changeThem", "_Change Them"), Strings.Text("mapTheme.keepThem", "_Keep Them"));
            if (answer == null) return;
            vm.ReplaceIndividualStyles = answer.Value;
        }

        Close(true);
    }

    private async void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        if (_vm?.HasChanges == true)
        {
            var answer = await AskAsync(Strings.Text("mapTheme.throwAwayQuestion", "Throw away the changes you've made to these themes?"), Strings.Text("mapTheme.throwAway", "_Throw Away"), Strings.Text("mapTheme.keepEditing", "_Keep Editing"));
            if (answer != true) return;
        }

        Close(false);
    }

    /// <summary>A question with two answers and Cancel: true, false, or null for Cancel.</summary>
    private async Task<bool?> AskAsync(string question, string yes, string no)
    {
        bool? answer = null;
        var ask = new Window
        {
            Title = Strings.Text("mapTheme.mapTheme", "Map Theme"),
            Width = 460,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };
        var first = new Button { Content = yes, IsDefault = true };
        var second = new Button { Content = no };
        var cancel = new Button { Content = Strings.Text("common.cancel", "Cancel"), IsCancel = true };
        first.Click += (_, _) => { answer = true; ask.Close(); };
        second.Click += (_, _) => { answer = false; ask.Close(); };
        cancel.Click += (_, _) => ask.Close();
        ask.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 16,
            Children =
            {
                new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { first, second, cancel }
                }
            }
        };
        await ask.ShowDialog(this);
        return answer;
    }
}
