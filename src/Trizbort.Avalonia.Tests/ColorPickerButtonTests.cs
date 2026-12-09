using System.Drawing;
using Avalonia.Headless.NUnit;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.Controls;

namespace Trizbort.Avalonia.Tests;

[TestFixture]
public class ColorPickerButtonTests
{
    [AvaloniaTest]
    public void DefaultShowsNoColorText()
    {
        var picker = new ColorPickerButton();
        picker.DisplayText.ShouldBe("No Color Set");
    }

    [AvaloniaTest]
    public void ClearSetsTransparent()
    {
        var picker = new ColorPickerButton { SelectedColor = Color.Red };
        picker.DisplayText.ShouldNotBe("No Color Set");
        picker.ClearColor();
        picker.SelectedColor.ShouldBe(Color.Transparent);
        picker.DisplayText.ShouldBe("No Color Set");
    }

    [AvaloniaTest]
    public void HexInputSetsColor()
    {
        var picker = new ColorPickerButton();
        picker.TryApplyHex("336699").ShouldBeTrue();
        picker.SelectedColor.ToArgb().ShouldBe(Color.FromArgb(255, 0x33, 0x66, 0x99).ToArgb());
        picker.TryApplyHex("not a colour").ShouldBeFalse();
    }

    [AvaloniaTest]
    public void ColorViewChangeUpdatesSelectedColor()
    {
        var picker = new ColorPickerButton();
        picker.ApplyColorViewColor(global::Avalonia.Media.Color.FromRgb(10, 20, 30));
        picker.SelectedColor.ToArgb().ShouldBe(Color.FromArgb(255, 10, 20, 30).ToArgb());
    }

    /// <summary>Suggestions (Lee, 9 Dec 2026): a set of colours that go together, and pale versions for fills.</summary>
    [AvaloniaTest]
    public void TheFlyout_SuggestsASet_WithPaleVersions()
    {
        var picker = new ColorPickerButton();
        picker.ShowSwatches();

        picker.SuggestedColours.Count.ShouldBe(8);
        picker.PaleColours.Count.ShouldBe(8);
        picker.SuggestedColours.ShouldBe(Trizbort.Setup.ColourSuggestions.Set(picker.SuggestionSet));
        picker.PaleColours[0].GetBrightness().ShouldBeGreaterThanOrEqualTo(picker.SuggestedColours[0].GetBrightness());
    }

    [AvaloniaTest]
    public void AnotherSet_IsOfferedByEveryColourButton()
    {
        var first = new ColorPickerButton();
        first.ShowSwatches();
        var set = first.SuggestionSet;

        first.ShowAnotherSet(1);
        first.SuggestionSet.ShouldBe(Trizbort.Setup.ColourSuggestions.Wrap(set + 1));

        var second = new ColorPickerButton();
        second.ShowSwatches();
        second.SuggestionSet.ShouldBe(first.SuggestionSet);
        second.SuggestedColours.ShouldBe(first.SuggestedColours);

        first.ShowAnotherSet(-1);
        first.SuggestionSet.ShouldBe(set);
    }
}
