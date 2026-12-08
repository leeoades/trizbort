using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Trizbort.Avalonia.Localisation;

namespace Trizbort.Avalonia.Controls;

/// <summary>
///   A font's name, drawn in that font; click it for <see cref="FontList" /> (Lee, 8 Dec 2026). Moving through the list
///   changes the font as you go, like a drop-down; clicking one, Enter or Esc closes it.
/// </summary>
public partial class FontNameBox : UserControl
{
    public static readonly StyledProperty<string?> SelectedFamilyProperty =
        AvaloniaProperty.Register<FontNameBox, string?>(nameof(SelectedFamily),
            defaultBindingMode: global::Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<IReadOnlyList<string>?> FamiliesProperty =
        AvaloniaProperty.Register<FontNameBox, IReadOnlyList<string>?>(nameof(Families));

    public static readonly StyledProperty<IReadOnlyList<string>?> MapFamiliesProperty =
        AvaloniaProperty.Register<FontNameBox, IReadOnlyList<string>?>(nameof(MapFamilies));

    private bool _loading;

    public FontNameBox()
    {
        InitializeComponent();
        UpdateButton();
    }

    public string? SelectedFamily
    {
        get => GetValue(SelectedFamilyProperty);
        set => SetValue(SelectedFamilyProperty, value);
    }

    /// <summary>The families to offer; null means the installed fonts.</summary>
    public IReadOnlyList<string>? Families
    {
        get => GetValue(FamiliesProperty);
        set => SetValue(FamiliesProperty, value);
    }

    /// <summary>The fonts in the list's first group ("In this map"); null means the open map's.</summary>
    public IReadOnlyList<string>? MapFamilies
    {
        get => GetValue(MapFamiliesProperty);
        set => SetValue(MapFamiliesProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedFamilyProperty) UpdateButton();
    }

    private void UpdateButton()
    {
        var name = SelectedFamily ?? string.Empty;
        NameText.Text = name;
        NameText.FontFamily = name.Length == 0 ? FontFamily.Default : new FontFamily(name);
        AutomationProperties.SetName(PickerButton, Strings.Text("fontPicker.named", "Font: {0}", name));
    }

    private void OnFlyoutOpened(object? sender, EventArgs e)
    {
        _loading = true;
        try
        {
            Fonts.Families = Families;
            Fonts.MapFamilies = MapFamilies;
            Fonts.SelectedFamily = SelectedFamily;
            Fonts.Reload();
        }
        finally
        {
            _loading = false;
        }
        Fonts.FocusSearch();
    }

    private void OnFamilyPicked(object? sender, EventArgs e)
    {
        if (!_loading && !string.IsNullOrEmpty(Fonts.SelectedFamily)) SelectedFamily = Fonts.SelectedFamily;
    }

    private void OnConfirmed(object? sender, EventArgs e) => PickerButton.Flyout?.Hide();

    private void OnFlyoutKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        PickerButton.Flyout?.Hide();
        e.Handled = true;
    }
}
