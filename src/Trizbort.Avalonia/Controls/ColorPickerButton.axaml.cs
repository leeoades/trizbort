using Trizbort.Avalonia.Localisation;
using System;
using System.Drawing;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using System.Collections.Generic;
using System.Linq;
using Trizbort.Domain.AppSettings;
using Trizbort.Setup;
using Trizbort.Avalonia.Converters;
using AvaloniaColor = global::Avalonia.Media.Color;
using Color = System.Drawing.Color;
using Brushes = Avalonia.Media.Brushes;

namespace Trizbort.Avalonia.Controls;

public partial class ColorPickerButton : UserControl
{
    public static readonly StyledProperty<Color> SelectedColorProperty =
        AvaloniaProperty.Register<ColorPickerButton, Color>(
            nameof(SelectedColor),
            defaultValue: Color.Transparent,
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    /// <summary>Whether the × that sets no colour shows. Off where a colour is required (the theme designer).</summary>
    public static readonly StyledProperty<bool> AllowNoColorProperty =
        AvaloniaProperty.Register<ColorPickerButton, bool>(nameof(AllowNoColor), defaultValue: true);

    public bool AllowNoColor
    {
        get => GetValue(AllowNoColorProperty);
        set => SetValue(AllowNoColorProperty, value);
    }

    public static readonly StyledProperty<string> NoColorTextProperty =
        AvaloniaProperty.Register<ColorPickerButton, string>(nameof(NoColorText), defaultValue: "No Color Set");

    private Color _colorAtOpen = Color.Transparent;
    private bool _syncing;

    public string NoColorText
    {
        get => GetValue(NoColorTextProperty);
        set => SetValue(NoColorTextProperty, value);
    }

    /// <summary>The text currently shown beside the swatch.</summary>
    public string DisplayText => ColorLabel.Text ?? string.Empty;

    public Color SelectedColor
    {
        get => GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public ColorPickerButton()
    {
        InitializeComponent();
        if (PickerButton.Flyout != null)
        {
            PickerButton.Flyout.Opened += (_, _) =>
            {
                _colorAtOpen = SelectedColor;
                ShowSwatches();
                OkButton.Focus(); // keyboard focus inside the flyout so Enter = OK and Esc = Cancel stay in it
            };
            // the set of suggestions shown is kept for next time
            PickerButton.Flyout.Closed += (_, _) =>
            {
                try
                {
                    if (!_setChanged) return;
                    _setChanged = false;
                    ApplicationSettingsController.SaveSettings();
                }
                catch (Exception)
                {
                    // not saved: it's only which colours to suggest
                }
            };
        }
        UpdateVisuals();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedColorProperty || change.Property == NoColorTextProperty || change.Property == AllowNoColorProperty)
        {
            UpdateVisuals();
        }
    }

    private void UpdateVisuals()
    {
        if (ColorLabel == null || NoColorHatch == null || ClearButton == null || FullColorView == null) return;
        // several rooms that differ (Lee, 24 Nov 2026): "Mixed", and the × to set them all to no colour
        var mixed = SelectedColor.ToArgb() == Trizbort.Editor.RoomsEdit.MixedColor.ToArgb();
        var isSet = SelectedColor != Color.Transparent && !mixed;
        ColorLabel.Text = mixed ? Strings.Get("colourPicker.mixed", "Mixed")
            : isSet
            ? CoreColorToNameOrHexConverter.Instance.Convert(SelectedColor, typeof(string), null, System.Globalization.CultureInfo.CurrentCulture) as string
            : NoColorText;
        NoColorHatch.IsVisible = !isSet;
        ClearButton.IsVisible = AllowNoColor && (isSet || mixed);
        AutomationProperties.SetName(PickerButton, Strings.Text("colourPicker.named", "Colour: {0}", ColorLabel.Text));

        if (isSet)
        {
            _syncing = true;
            try
            {
                FullColorView.Color = AvaloniaColor.FromRgb(SelectedColor.R, SelectedColor.G, SelectedColor.B);
            }
            finally
            {
                _syncing = false;
            }
        }
    }

    /// <summary>Clears the colour (sets Transparent, meaning default/none).</summary>
    public void ClearColor() => SelectedColor = Color.Transparent;

    /// <summary>Applies a hex colour (with or without leading #). Returns false if invalid.</summary>
    internal bool TryApplyHex(string? text)
    {
        text = text?.Trim();
        if (string.IsNullOrEmpty(text)) return false;
        try
        {
            if (!text.StartsWith('#')) text = "#" + text;
            SelectedColor = ColorTranslator.FromHtml(text);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Applies a colour chosen in the full colour view.</summary>
    internal void ApplyColorViewColor(AvaloniaColor color)
    {
        if (_syncing) return;
        SelectedColor = Color.FromArgb(color.A, color.R, color.G, color.B);
    }

    private void OnColorViewChanged(object? sender, ColorChangedEventArgs e) => ApplyColorViewColor(e.NewColor);

    private void OnOkClick(object? sender, RoutedEventArgs e) => PickerButton.Flyout?.Hide();

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        SelectedColor = _colorAtOpen;
        PickerButton.Flyout?.Hide();
    }

    private void OnFlyoutKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            SelectedColor = _colorAtOpen;
            PickerButton.Flyout?.Hide();
            e.Handled = true;
        }
    }

    private void OnTransparentClick(object? sender, RoutedEventArgs e)
    {
        SelectedColor = Color.Transparent;
        PickerButton.Flyout?.Hide();
    }

    // the set of suggestions shown: the one last shown anywhere, so every colour button offers the same set
    private int _set = -1;
    private bool _setChanged;

    /// <summary>The colours the open map uses, as the flyout shows them (tests).</summary>
    internal IReadOnlyList<Color> InMapColours { get; private set; } = new List<Color>();

    /// <summary>The suggested set shown, and its pale versions (tests).</summary>
    internal IReadOnlyList<Color> SuggestedColours { get; private set; } = new List<Color>();

    internal IReadOnlyList<Color> PaleColours { get; private set; } = new List<Color>();

    internal int SuggestionSet => _set;

    /// <summary>Fills the flyout's swatches: the map's colours and the suggested set.</summary>
    internal void ShowSwatches()
    {
        _set = ColourSuggestions.Wrap(SavedSet());
        InMapColours = ColourSuggestions.UsedIn(Trizbort.Domain.Application.Project.Current);
        Fill(InMapSwatches, InMapColours);
        InMapPanel.IsVisible = InMapColours.Count > 0;
        ShowSet();
    }

    private void ShowSet()
    {
        SuggestedColours = ColourSuggestions.Set(_set);
        PaleColours = SuggestedColours.Select(c => ColourSuggestions.Pale(c)).ToList();
        Fill(SuggestedSwatches, SuggestedColours);
        Fill(PaleSwatches, PaleColours);
        SetDots.Children.Clear();
        for (var index = 0; index < ColourSuggestions.Sets.Count; index++)
            SetDots.Children.Add(new Border
            {
                Width = 6, Height = 6, CornerRadius = new CornerRadius(3), VerticalAlignment = VerticalAlignment.Center,
                Background = index != _set ? Brushes.LightGray
                    : this.TryFindResource("SystemControlHighlightAccentBrush", out var accent) && accent is IBrush brush
                        ? brush
                        : Brushes.SteelBlue
            });
    }

    /// <summary>The next set of suggestions (or the previous, with -1), remembered for every colour button.</summary>
    internal void ShowAnotherSet(int step)
    {
        if (_set < 0) _set = ColourSuggestions.Wrap(SavedSet());
        _set = ColourSuggestions.Wrap(_set + step);
        _setChanged = true;
        ShowSet();
        try
        {
            ApplicationSettingsController.AppSettings.ColourSuggestionSet = _set;
        }
        catch (Exception)
        {
            // no settings yet (tests): just this button remembers
        }
    }

    private static int SavedSet()
    {
        try
        {
            return ApplicationSettingsController.AppSettings?.ColourSuggestionSet ?? 0;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private void OnPreviousSetClick(object? sender, RoutedEventArgs e) => ShowAnotherSet(-1);

    private void OnNextSetClick(object? sender, RoutedEventArgs e) => ShowAnotherSet(1);

    private void Fill(WrapPanel panel, IEnumerable<Color> colours)
    {
        panel.Children.Clear();
        foreach (var colour in colours) panel.Children.Add(Swatch(colour));
    }

    private Button Swatch(Color colour)
    {
        var name = CoreColorToNameOrHexConverter.Instance.Convert(colour, typeof(string), null,
            System.Globalization.CultureInfo.CurrentCulture) as string ?? string.Empty;
        var swatch = new Button
        {
            Width = 24, Height = 24, Margin = new Thickness(2), Padding = new Thickness(0),
            Background = new SolidColorBrush(AvaloniaColor.FromRgb(colour.R, colour.G, colour.B)), Tag = colour
        };
        ToolTip.SetTip(swatch, name);
        AutomationProperties.SetName(swatch, Strings.Text("colourPicker.named", "Colour: {0}", name));
        swatch.Click += (_, _) =>
        {
            SelectedColor = colour;
            PickerButton.Flyout?.Hide();
        };
        return swatch;
    }

    private void OnHexSetClick(object? sender, RoutedEventArgs e)
    {
        TryApplyHex(HexInput.Text);
        PickerButton.Flyout?.Hide();
    }
}
