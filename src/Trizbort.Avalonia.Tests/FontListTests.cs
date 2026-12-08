using System.Linq;
using Avalonia.Headless.NUnit;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.Controls;

namespace Trizbort.Avalonia.Tests;

/// <summary>The font chooser's list: fonts in groups that fold, the map's first (Lee, 8 Dec 2026).</summary>
[TestFixture]
[NonParallelizable]
public class FontListTests
{
    private static FontList Create(string? chosen, params string[] map)
    {
        var list = new FontList
        {
            Families = new[] { "Arial", "Consolas", "Georgia", "Segoe Print", "Times New Roman", "Verdana", "Wingdings" },
            MapFamilies = map,
            SelectedFamily = chosen
        };
        list.Reload();
        return list;
    }

    private static string[] Headings(FontList list) =>
        list.Rows.OfType<FontList.GroupRow>().Select(group => group.Key).ToArray();

    private static string[] Fonts(FontList list) =>
        list.Rows.OfType<FontList.FontRow>().Select(font => font.Name).ToArray();

    [AvaloniaTest]
    public void TheFonts_AreInGroups_TheMapsFirst()
    {
        var list = Create("Georgia", "Verdana");

        Headings(list).ShouldBe(new[] { "map", "SansSerif", "Serif", "Script", "FixedWidth", "Symbol" });
        var groups = list.Rows.OfType<FontList.GroupRow>().ToDictionary(group => group.Key);
        groups["SansSerif"].Count.ShouldBe(2);
        groups["Serif"].Count.ShouldBe(2);
    }

    [AvaloniaTest]
    public void TheMapsGroup_AndTheChosenFontsGroup_AreOpen()
    {
        var list = Create("Georgia", "Verdana");

        Fonts(list).ShouldContain("Verdana");
        Fonts(list).ShouldContain("Georgia");
        Fonts(list).ShouldContain("Times New Roman");
        list.SelectedFamily.ShouldBe("Georgia");
    }

    [AvaloniaTest]
    public void AHeading_OpensAndFoldsItsGroup()
    {
        var list = Create("Georgia");
        var open = list.Rows.OfType<FontList.GroupRow>().Single(group => group.Key == "FixedWidth").IsOpen;

        list.ToggleGroup("FixedWidth");

        list.Rows.OfType<FontList.GroupRow>().Single(group => group.Key == "FixedWidth").IsOpen.ShouldBe(!open);
        Fonts(list).Contains("Consolas").ShouldBe(!open);
        list.ToggleGroup("FixedWidth");
        Fonts(list).Contains("Consolas").ShouldBe(open);
    }

    [AvaloniaTest]
    public void Searching_ShowsEveryGroupsMatches()
    {
        var list = Create("Georgia");

        list.Filter = "in";

        Fonts(list).ShouldBe(new[] { "Segoe Print", "Wingdings" });
        Headings(list).ShouldBe(new[] { "Script", "Symbol" });
    }

    [AvaloniaTest]
    public void AFontThatIsntInstalled_IsOffered_AndSaysSo()
    {
        var list = Create("Missing Font");

        var missing = list.Rows.OfType<FontList.FontRow>().First();
        missing.Name.ShouldBe("Missing Font");
        missing.Text.ShouldContain("Missing Font");
        missing.Text.ShouldNotBe("Missing Font");
        list.SelectedFamily.ShouldBe("Missing Font");
    }

    [AvaloniaTest]
    public void SymbolFonts_AreMarked()
    {
        var list = Create("Wingdings");

        list.Rows.OfType<FontList.FontRow>().Single(font => font.Name == "Wingdings").IsSymbol.ShouldBeTrue();
        list.Rows.OfType<FontList.FontRow>().Where(font => font.Name != "Wingdings").ShouldAllBe(font => !font.IsSymbol);
    }

    [AvaloniaTest]
    public void TheDefaultEntry_ComesFirst()
    {
        var list = new FontList { Families = new[] { "Arial" }, MapFamilies = new string[0], IncludeDefaultEntry = true, SelectedFamily = "" };
        list.Reload();

        list.Rows[0].ShouldBeOfType<FontList.FontRow>().Name.ShouldBe(string.Empty);
        list.SelectedFamily.ShouldBe(string.Empty);
    }
}
