using Avalonia;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.Drawing;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;

namespace Trizbort.Avalonia.Tests;

/// <summary>Lee, 21 Nov 2026: formatted text on the map, with tables and room links you can click.</summary>
[TestFixture]
public class MarkdownLabelTests
{
    [AvaloniaTest]
    public void ATable_IsLaidOut_WithItsRoomLinksWhereTheyAreDrawn()
    {
        var bounds = new Rect(100, 100, 300, 200);
        var renderer = MarkdownLabelRenderer.Lay(
            "# Treasures\n| Treasure | Room |\n|---|---|\n| Golden eggs | [[Giant Room]] |",
            bounds, new Typeface(FontFamily.Default), 13, Brushes.Black, Brushes.Blue, new Pen(Brushes.Gray));

        renderer.Height.ShouldBeGreaterThan(0);
        renderer.Links.Count.ShouldBe(1);
        var (where, link) = renderer.Links[0];
        link.ShouldBe("room:Giant Room");
        // in the right-hand column, below the heading
        where.Left.ShouldBeGreaterThan(bounds.Left + 40);
        where.Top.ShouldBeGreaterThan(bounds.Top + 13);
        renderer.LinkAt(where.Center).ShouldBe("room:Giant Room");
        renderer.LinkAt(new Point(bounds.Left + 1, bounds.Top + 1)).ShouldBeNull();
    }

    /// <summary>Lee, 5 Dec 2026: aligning a note moved only its first line; lists and tables go across too.</summary>
    [AvaloniaTest]
    public void Aligning_MovesListsAndTables_AsWellAsParagraphs()
    {
        var bounds = new Rect(0, 0, 400, 300);
        const string text = "Clues\n- [[Cellar]]\n\n| Item | Room |\n|---|---|\n| Lamp | [[Attic]] |";
        Rect LinkTo(string room, TextAlignment align) => MarkdownLabelRenderer.Lay(text, bounds,
            new Typeface(FontFamily.Default), 13, Brushes.Black, Brushes.Blue, new Pen(Brushes.Gray), align)
            .Links.Single(link => link.Link == "room:" + room).Bounds;

        foreach (var room in new[] { "Cellar", "Attic" })
        {
            var left = LinkTo(room, TextAlignment.Left);
            var centre = LinkTo(room, TextAlignment.Center);
            var right = LinkTo(room, TextAlignment.Right);
            centre.Left.ShouldBeGreaterThan(left.Left + 50);
            right.Left.ShouldBeGreaterThan(centre.Left + 50);
            right.Right.ShouldBeLessThanOrEqualTo(bounds.Right + 1);
        }
    }

    /// <summary>Lee, 25 Nov 2026: a new style (a bigger font) doesn't widen a label to unwrap its sentence.</summary>
    [AvaloniaTest]
    public void ANewLook_KeepsTheLabelsWidth_AndItsLines_GrowingTallerIfNeedBe()
    {
        var size = new Trizbort.Domain.Misc.Vector(100, 40);
        var big = Trizbort.Setup.LabelStyles.Current.Add(Trizbort.Domain.Enums.LabelKind.Label, "Big");
        big.FontSize = 18;
        var label = new MapLabel(Project.Current) { Text = "This is a little sticky note", StyleId = big.Id };

        MapLabelDrawingAdapter.FitText(label, size).X.ShouldBeGreaterThan(size.X); // typed: widened to fit
        var kept = MapLabelDrawingAdapter.FitText(label, size, keepWidth: true);
        kept.X.ShouldBe(size.X);
        kept.Y.ShouldBeGreaterThan(size.Y);

        var roomy = new Trizbort.Domain.Misc.Vector(100, 400);
        MapLabelDrawingAdapter.FitText(label, roomy, keepWidth: true).ShouldBe(roomy);
        Trizbort.Setup.LabelStyles.Current.Styles.Remove(big);
    }

    /// <summary>Lee, 22 Nov 2026: the label grows as its text does.</summary>
    [AvaloniaTest]
    public void ALabel_GrowsToFitItsText_AndItsTables_ButNoSmallerThanItWas()
    {
        // tall enough for a heading inside a note's wider margin
        var small = new Trizbort.Domain.Misc.Vector(120, 50);
        var label = new MapLabel(Project.Current) { Markdown = true, Text = "## Treasures" };
        // fits already: as it was
        MapLabelDrawingAdapter.FitText(label, small).ShouldBe(small);

        label.Text = "## Treasures\n" + Trizbort.Domain.Misc.MarkdownEditing.SampleTable;
        var fitted = MapLabelDrawingAdapter.FitText(label, small);
        // wider for the table, so its cells don't wrap, and taller for its rows
        fitted.X.ShouldBeGreaterThan(small.X);
        fitted.X.ShouldBeLessThanOrEqualTo(MapLabelDrawingAdapter.WidestFitted);
        fitted.Y.ShouldBeGreaterThan(small.Y + 60);

        // a long paragraph wraps at the label's width, which stays
        label.Text = string.Join(" ", Enumerable.Repeat("The lamp is getting dim.", 12));
        var wrapped = MapLabelDrawingAdapter.FitText(label, small);
        wrapped.X.ShouldBe(small.X);
        wrapped.Y.ShouldBeGreaterThan(small.Y);

        // plain text, centred: short, as it was; a long line, wider; more lines, taller
        label.Markdown = false;
        label.Text = "Lamp";
        MapLabelDrawingAdapter.FitText(label, small).ShouldBe(small);
        label.Text = "Where the brass lantern was found";
        var line = MapLabelDrawingAdapter.FitText(label, small);
        line.X.ShouldBeGreaterThan(small.X);
        line.Y.ShouldBe(small.Y);
        label.Text = "Lamp\nRod\nBird\nCage";
        MapLabelDrawingAdapter.FitText(label, small).Y.ShouldBeGreaterThan(small.Y);
    }

    [AvaloniaTest]
    public void TheLabelDialog_TurnsMarkdownOnAndOff()
    {
        var label = new MapLabel(Project.Current) { Text = "Plain" };
        var vm = new MapLabelPropertiesViewModel();
        vm.Initialize(label);
        vm.Markdown.ShouldBeFalse();

        vm.Markdown = true;
        vm.ApplyTo(label);

        label.Markdown.ShouldBeTrue();
    }

    /// <summary>
    ///   Lee, 26 Nov 2026: select some words, Add Link..., choose a room or an object, and those words become the link.
    ///   The selection used to be lost when the link panel took the focus.
    /// </summary>
    [AvaloniaTest]
    public void AddLink_LinksTheSelectedWords_ToARoomOrAnObject()
    {
        var project = new Project();
        Project.Current = project;
        var giant = new Room(project) { Name = "Giant Room", Objects = "golden eggs" };
        project.Elements.Add(giant);
        project.Elements.Add(new Room(project) { Name = "Hall" });

        var label = new MapLabel(project) { Text = "Find the eggs, then the way out.", Markdown = true };
        var vm = new MapLabelPropertiesViewModel();
        vm.Initialize(label);
        var dialog = new Trizbort.Avalonia.Views.Dialogs.MapLabelPropertiesDialog { DataContext = vm };
        dialog.Show();
        var text = global::Avalonia.Controls.ControlExtensions.FindControl<global::Avalonia.Controls.TextBox>(dialog, "LabelText")!;
        void Click(string name) => global::Avalonia.Controls.ControlExtensions.FindControl<global::Avalonia.Controls.Button>(dialog, name)!
            .RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));

        // "the eggs": an object
        var at = label.Text.IndexOf("the eggs", StringComparison.Ordinal);
        text.SelectionStart = at;
        text.SelectionEnd = at + "the eggs".Length;
        Click("LinkButton");
        vm.LinkPanelOpen.ShouldBeTrue();
        vm.LinkSearch.ShouldBeEmpty(); // "the eggs" names nothing, so everything is listed
        vm.LinkToObjects = true;
        vm.SelectedLinkChoice = vm.LinkChoices.Single(choice => choice.Name == "golden eggs");
        Click("InsertLinkButton");
        text.Text.ShouldBe("Find [[Giant Room|the eggs]], then the way out.");

        // "the way out": a room
        at = text.Text!.IndexOf("the way out", StringComparison.Ordinal);
        text.SelectionStart = at;
        text.SelectionEnd = at + "the way out".Length;
        Click("LinkButton");
        vm.LinkToRooms = true;
        vm.SelectedLinkChoice = vm.LinkChoices.Single(choice => choice.Name == "Hall");
        Click("InsertLinkButton");
        text.Text.ShouldBe("Find [[Giant Room|the eggs]], then [[Hall|the way out]].");
        dialog.Close();
    }
}
