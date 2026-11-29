using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Trizbort.Avalonia.Controls;
using Trizbort.Avalonia.Services;
using Trizbort.Avalonia.ViewModels;

namespace Trizbort.Avalonia.Views.Dialogs;

/// <summary>
///   The theme designer: a sample map you click to change. A small toolbar appears beside the part you chose (room
///   name, room, join, objects...). The object list can be dragged away from its room. Undo and Redo work on the
///   changes made here; Save returns true, Cancel false. Lee, 29 Nov 2026.
/// </summary>
public partial class ThemeDesignerDialog : Window
{
    private ThemeDesignerViewModel? _vm;
    private Point? _dragStart;
    private float _dragStartOffset;
    private bool _dragging;

    public ThemeDesignerDialog()
    {
        InitializeComponent();
        DialogFocus.Prepare(this);
        Sample.PointerPressed += OnSamplePressed;
        Sample.PointerMoved += OnSampleMoved;
        Sample.PointerReleased += (_, _) =>
        {
            _dragStart = null;
            _dragging = false;
        };
        Sample.LayoutUpdated += (_, _) => PlaceToolbar();
        Sample.Drawn += (_, _) => Dispatcher.UIThread.Post(PlaceToolbar, DispatcherPriority.Background);
        Toolbar.SizeChanged += (_, _) => PlaceToolbar();
        KeyDown += OnKeyDown;
        DataContextChanged += (_, _) =>
        {
            if (_vm != null) _vm.Changed -= OnChanged;
            _vm = DataContext as ThemeDesignerViewModel;
            if (_vm == null) return;
            _vm.Changed += OnChanged;
            OnChanged(null, EventArgs.Empty);
        };
    }

    private void OnChanged(object? sender, EventArgs e)
    {
        if (_vm == null) return;
        Sample.Look = _vm.Working;
        Sample.InvalidateVisual();
        Dispatcher.UIThread.Post(PlaceToolbar, DispatcherPriority.Background);
    }

    /// <summary>Puts the toolbar just above the chosen part, or below it when there's no room above.</summary>
    private void PlaceToolbar()
    {
        if (_vm == null) return;
        Toolbar.IsVisible = _vm.Selected != ThemeSampleElement.None;
        var bounds = Sample.BoundsOf(_vm.Selected);
        if (_vm.Selected == ThemeSampleElement.Canvas || bounds == default) bounds = new Rect(Sample.Bounds.Width / 2, 12, 0, 0);
        var origin = Sample.TranslatePoint(new Point(0, 0), Overlay) ?? default;
        var size = Toolbar.DesiredSize;
        var x = origin.X + bounds.X + bounds.Width / 2 - size.Width / 2;
        var y = origin.Y + bounds.Y - size.Height - 12;
        if (y < 4) y = origin.Y + bounds.Bottom + 12;
        x = Math.Clamp(x, 4, Math.Max(4, Overlay.Bounds.Width - size.Width - 4));
        y = Math.Clamp(y, 4, Math.Max(4, Overlay.Bounds.Height - size.Height - 4));
        // unset at first (NaN), so compare with care
        var left = Canvas.GetLeft(Toolbar);
        var top = Canvas.GetTop(Toolbar);
        if (double.IsNaN(left) || Math.Abs(left - x) > 0.5) Canvas.SetLeft(Toolbar, x);
        if (double.IsNaN(top) || Math.Abs(top - y) > 0.5) Canvas.SetTop(Toolbar, y);
    }

    private void OnSamplePressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm == null) return;
        var point = e.GetPosition(Sample);
        var hit = Sample.HitTest(point);
        _vm.Selected = hit;
        if (hit == ThemeSampleElement.Objects)
        {
            _dragStart = point;
            _dragStartOffset = _vm.Working.ObjectListOffset;
            _dragging = false;
        }

        Dispatcher.UIThread.Post(PlaceToolbar, DispatcherPriority.Background);
    }

    // drag the object list up or down: the gap below the room, in map units
    private void OnSampleMoved(object? sender, PointerEventArgs e)
    {
        if (_vm == null || _dragStart is not { } start) return;
        var dy = e.GetPosition(Sample).Y - start.Y;
        if (!_dragging)
        {
            if (Math.Abs(dy) < 3) return;
            _dragging = true;
            _vm.BeginDrag();
        }

        var offset = (float)Math.Clamp(Math.Round(_dragStartOffset + dy / Math.Max(0.1, Sample.Scale)), 0, 60);
        _vm.ChangeWhileDragging(theme => theme.ObjectListOffset = offset);
    }

    private void OnStepClick(object? sender, RoutedEventArgs e)
    {
        if (_vm == null || sender is not Control { Tag: string step }) return;
        switch (step)
        {
            case "smaller": _vm.Smaller(); break;
            case "larger": _vm.Larger(); break;
            case "objectsCloser": _vm.ObjectsCloser(); break;
            case "objectsFurther": _vm.ObjectsFurther(); break;
            case "labelCloser": _vm.LabelCloser(); break;
            case "labelFurther": _vm.LabelFurther(); break;
            case "cornerSmaller": _vm.DarkCornerSmaller(); break;
            case "cornerLarger": _vm.DarkCornerLarger(); break;
            case "thinner": _vm.Thinner(); break;
            case "thicker": _vm.Thicker(); break;
            case "smallerArrow": _vm.SmallerArrow(); break;
            case "biggerArrow": _vm.BiggerArrow(); break;
            case "shorterStalk": _vm.ShorterStalk(); break;
            case "longerStalk": _vm.LongerStalk(); break;
            case "markSmaller": _vm.MarkSmaller(); break;
            case "markLarger": _vm.MarkLarger(); break;
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_vm == null || FocusManager?.GetFocusedElement() is TextBox) return;
        var primary = AvaloniaKeyMapper.IsMacOS ? KeyModifiers.Meta : KeyModifiers.Control;
        if (e.KeyModifiers == primary && e.Key == Key.Z || e.KeyModifiers == (primary | KeyModifiers.Shift) && e.Key == Key.Z)
        {
            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) _vm.Redo();
            else _vm.Undo();
            e.Handled = true;
        }
        else if (e.KeyModifiers == primary && e.Key == Key.Y)
        {
            _vm.Redo();
            e.Handled = true;
        }
    }

    private void OnPropertyTileClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && sender is Control { Tag: int index }) _vm.SelectedPropertyIndex = index;
    }

    private void OnAddPropertyClick(object? sender, RoutedEventArgs e)
    {
        if (_vm == null) return;
        _vm.AddProperty();
        Dispatcher.UIThread.Post(() =>
        {
            PropertyNameBox.Focus();
            PropertyNameBox.SelectAll();
        }, DispatcherPriority.Background);
    }

    private void OnDeletePropertyClick(object? sender, RoutedEventArgs e) => _vm?.DeleteProperty();

    private void OnUndoClick(object? sender, RoutedEventArgs e) => _vm?.Undo();
    private void OnRedoClick(object? sender, RoutedEventArgs e) => _vm?.Redo();
    private void OnSaveClick(object? sender, RoutedEventArgs e) => Close(true);
    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}
