using System.Drawing;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using Shouldly;
using Trizbort.Domain.Application;
using Trizbort.Domain.Controllers;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Setup;

namespace Trizbort.Core.Tests;

/// <summary>
///   Label and note styles (Lee, 24 Nov and 4 Dec 2026): kept in the map, each for labels or for notes, each with its
///   whole look (no "based on"), chosen on each label.
/// </summary>
[TestFixture]
[NonParallelizable]
public class LabelStyleTests : IsolatedProjectTests
{
  private static LabelStyleSet Styles => LabelStyles.Current;

  private static LabelStyle Title()
  {
    var title = Styles.Add(LabelKind.Label, "Title");
    title.FontSize = 24;
    title.Bold = true;
    title.TextColor = Color.Navy;
    return title;
  }

  [Test]
  public void NewMap_HasLabelAndNote_AndLabelsLookAsTheyAlwaysHave()
  {
    Settings.Reset();
    Settings.LabelStyles.Select(style => (style.Name, style.Kind)).ShouldBe(new[] {
      ("Label", LabelKind.Label), ("Note", LabelKind.Note)
    });

    var label = new MapLabel(Project.Current);
    label.Kind.ShouldBe(LabelKind.Label);
    label.Style.Id.ShouldBe(LabelStyle.DefaultId);
    label.Look.TextColor.ToArgb().ShouldBe(Color.Black.ToArgb());
    label.Look.BorderStyle.ShouldBe(BorderDashStyle.None);
    label.Look.HasBackground.ShouldBeFalse();
    label.Look.Shape.ShouldBe(RoomShape.SquareCorners);
    label.Look.FontName.ShouldBe(Settings.RoomFontMetadata.Name);
    label.Look.FontSize.ShouldBe(Settings.RoomFontMetadata.Size);
  }

  [Test]
  public void ALabel_TakesAStyleOfItsKind_AndANoteInALabelStyleTakesTheFirstNoteStyle()
  {
    Settings.Reset();
    var title = Title();
    var note = new MapLabel(Project.Current) { Markdown = true, StyleId = title.Id };
    note.Kind.ShouldBe(LabelKind.Note);
    note.Style.Id.ShouldBe(LabelStyle.NoteId);

    var label = new MapLabel(Project.Current) { StyleId = title.Id };
    label.Style.ShouldBeSameAs(title);
    label.Look.FontSize.ShouldBe(24);
  }

  [Test]
  public void ChangingAStyle_ChangesEveryLabelUsingIt()
  {
    Settings.Reset();
    var title = Title();
    var labels = Enumerable.Range(0, 3).Select(_ => new MapLabel(Project.Current) { StyleId = title.Id }).ToList();
    title.TextColor = Color.Green;
    labels.ShouldAllBe(label => label.Look.TextColor.ToArgb() == Color.Green.ToArgb());
  }

  [Test]
  public void Duplicate_CopiesTheLook_StraightAfterIt_WithANameNotYetUsed()
  {
    Settings.Reset();
    var title = Title();
    var copy = Styles.Duplicate(title, "Title");
    copy.Name.ShouldBe("Title 2");
    copy.Id.ShouldNotBe(title.Id);
    copy.Kind.ShouldBe(LabelKind.Label);
    Styles.Styles.IndexOf(copy).ShouldBe(Styles.Styles.IndexOf(title) + 1);
    Styles.Resolve(copy.Id).ShouldBe(Styles.Resolve(title.Id));

    // the copy is its own: changing one leaves the other
    copy.TextColor = Color.Red;
    Styles.Resolve(title.Id).TextColor.ToArgb().ShouldBe(Color.Navy.ToArgb());
  }

  [Test]
  public void TheLastStyleOfAKind_CantBeDeleted()
  {
    Settings.Reset();
    var title = Title();
    Styles.Delete(Styles.First(LabelKind.Note)).ShouldBeFalse();
    Styles.Delete(title).ShouldBeTrue();
    Styles.Delete(Styles.Default).ShouldBeFalse();
    Styles.OfKind(LabelKind.Label).Count().ShouldBe(1);
  }

  [Test]
  public void NamesAreUniqueWithinAKind_NotAcrossKinds()
  {
    Settings.Reset();
    Styles.Add(LabelKind.Label, "Title").Name.ShouldBe("Title");
    Styles.Add(LabelKind.Label, "Title").Name.ShouldBe("Title 2");
    Styles.Add(LabelKind.Note, "Title").Name.ShouldBe("Title");
  }

  [Test]
  public void Alignment_IsUsualUntilSet_AndIsSavedAndLoaded()
  {
    // Lee, 25 Nov 2026: horizontal and vertical text alignment
    Settings.Reset();
    Styles.Resolve(LabelStyle.DefaultId).Align.ShouldBe(LabelAlign.Usual);
    Styles.Resolve(LabelStyle.DefaultId).VerticalAlign.ShouldBe(LabelVerticalAlign.Usual);

    var corner = Styles.Add(LabelKind.Label, "Corner");
    corner.Align = LabelAlign.Right;
    corner.VerticalAlign = LabelVerticalAlign.Bottom;
    Project.Current.Elements.Add(new MapLabel(Project.Current) { Text = "Here", StyleId = corner.Id });

    var path = Files.File("aligned.trizbort");
    new LegacyMapFileEngine(Project.Current).Save(path).ShouldBeTrue();
    Settings.Reset();
    var loaded = new Project();
    PersistenceRegressionTests.Load(loaded, path);
    var back = loaded.Elements.OfType<MapLabel>().Single();
    back.Look.Align.ShouldBe(LabelAlign.Right);
    back.Look.VerticalAlign.ShouldBe(LabelVerticalAlign.Bottom);
  }

  [Test]
  public void SaveAndLoad_KeepTheStylesAndTheirKinds_AndWriteTheLookForOlderVersions()
  {
    Settings.Reset();
    var title = Title();
    title.Shape = RoomShape.Ellipse;
    var puzzle = Styles.Add(LabelKind.Note, "Puzzle");
    puzzle.HeadingColor = Color.Firebrick;
    puzzle.HeadingSize = 15;
    puzzle.LinkColor = Color.Teal;
    puzzle.RuleColor = Color.Gray;
    Project.Current.Elements.Add(new MapLabel(Project.Current) { Text = "Hello", StyleId = title.Id });
    Project.Current.Elements.Add(new MapLabel(Project.Current) { Text = "# Troll", Markdown = true, StyleId = puzzle.Id });

    var path = Files.File("styles.trizbort");
    new LegacyMapFileEngine(Project.Current).Save(path).ShouldBeTrue();
    var text = File.ReadAllText(path);
    text.ShouldContain("<labelStyles>");
    text.ShouldContain("kind=\"Note\"");
    text.ShouldContain("shape=\"Ellipse\""); // the look as drawn, for older versions
    text.ShouldNotContain("basedOn");

    Settings.Reset();
    var loaded = new Project();
    PersistenceRegressionTests.Load(loaded, path);
    var labels = loaded.Elements.OfType<MapLabel>().OrderBy(label => label.Text).ToList();
    labels[0].Kind.ShouldBe(LabelKind.Note);
    labels[0].StyleId.ShouldBe(puzzle.Id);
    labels[0].Look.HeadingColor.ToArgb().ShouldBe(Color.Firebrick.ToArgb());
    labels[0].Look.HeadingSize.ShouldBe(15);
    labels[0].Look.LinkColor.ToArgb().ShouldBe(Color.Teal.ToArgb());
    labels[0].Look.RuleColor.ToArgb().ShouldBe(Color.Gray.ToArgb());
    labels[1].StyleId.ShouldBe(title.Id);
    labels[1].Look.FontSize.ShouldBe(24);
    labels[1].Look.Shape.ShouldBe(RoomShape.Ellipse);
  }

  [Test]
  public void MapFrom018_StylesAreFlattened_NotesGetNoteStyles_AndOwnLooksBecomeStyles()
  {
    // a map saved by Recast 0.18: styles based on one another, a Markdown label in a label style, and a label with a
    // look of its own
    File.WriteAllText(
      Files.File("0.18.trizbort"),
      "<trizbort version=\"1.0\"><map>" +
      "<label id=\"1\" x=\"0\" y=\"0\" w=\"100\" h=\"40\" text=\"Big\" style=\"sub\" />" +
      "<label id=\"2\" x=\"0\" y=\"60\" w=\"100\" h=\"40\" text=\"## Notes\" markdown=\"yes\" style=\"sticky\" />" +
      "<label id=\"3\" x=\"0\" y=\"120\" w=\"100\" h=\"40\" text=\"Odd\" style=\"title\" own-textColor=\"#FF0000\" />" +
      "<label id=\"4\" x=\"0\" y=\"180\" w=\"100\" h=\"40\" text=\"Odd too\" style=\"title\" own-textColor=\"#FF0000\" />" +
      "</map><settings><labelStyles>" +
      "<style id=\"default\" name=\"Default\" borderstyle=\"Dot\" />" +
      "<style id=\"title\" name=\"Title\" basedOn=\"default\" fontSize=\"24\" bold=\"yes\" />" +
      "<style id=\"sub\" name=\"Subtitle\" basedOn=\"title\" italic=\"yes\" />" +
      "<style id=\"sticky\" name=\"Sticky\" basedOn=\"default\" background=\"yes\" backgroundColor=\"#FFFF00\" />" +
      "</labelStyles></settings></trizbort>");
    PersistenceRegressionTests.Load(Project.Current, Files.File("0.18.trizbort"));
    var labels = Project.Current.Elements.OfType<MapLabel>().OrderBy(label => label.Id).ToList();

    // flattened: Subtitle has Title's size and boldness, and Default's dotted outline, as its own
    Styles.Styles.ShouldAllBe(style => style.BasedOn == null);
    var sub = Styles.Find("sub");
    sub.FontSize.ShouldBe(24);
    sub.Bold.ShouldBe(true);
    sub.Italic.ShouldBe(true);
    sub.BorderStyle.ShouldBe(BorderDashStyle.Dot);
    labels[0].Look.FontSize.ShouldBe(24);

    // Sticky was only used by a note: it's a note style now
    Styles.Find("sticky").Kind.ShouldBe(LabelKind.Note);
    labels[1].Style.Id.ShouldBe("sticky");
    labels[1].Look.HasBackground.ShouldBeTrue();

    // both red Titles share one new style, named after Title, straight after it
    labels[2].StyleId.ShouldBe(labels[3].StyleId);
    var red = Styles.Find(labels[2].StyleId);
    red.Name.ShouldBe("Title 2");
    red.TextColor!.Value.ToArgb().ShouldBe(Color.Red.ToArgb());
    red.FontSize.ShouldBe(24);
    Styles.Styles.IndexOf(red).ShouldBe(Styles.Styles.IndexOf(Styles.Find("title")) + 1);
    labels.ShouldAllBe(label => label.LegacyOwn == null);

    // a style of each kind for new ones
    Styles.OfKind(LabelKind.Label).ShouldNotBeEmpty();
    Styles.OfKind(LabelKind.Note).ShouldNotBeEmpty();
  }

  [Test]
  public void OldMap_PlainLabelsStayLabels_SeveralLinesBecomeANote_AndALookOfItsOwnAStyle()
  {
    File.WriteAllText(
      Files.File("old.trizbort"),
      "<trizbort version=\"1.0\"><map>" +
      "<label id=\"1\" x=\"0\" y=\"0\" w=\"100\" h=\"40\" shape=\"SquareCorners\" borderstyle=\"None\" background=\"no\" textColor=\"#000000\" borderColor=\"#000000\" backgroundColor=\"#FFFFFF\">Plain</label>" +
      "<label id=\"2\" x=\"0\" y=\"60\" w=\"100\" h=\"40\" shape=\"Ellipse\" borderstyle=\"Dash\" background=\"yes\" textColor=\"#FF0000\" borderColor=\"#000000\" backgroundColor=\"#FFFF00\">Fancy</label>" +
      "<label id=\"3\" x=\"0\" y=\"120\" w=\"100\" h=\"40\" text=\"- lamp *lit*&#10;# 2 keys\" shape=\"SquareCorners\" borderstyle=\"None\" background=\"no\" textColor=\"#000000\" borderColor=\"#000000\" backgroundColor=\"#FFFFFF\" />" +
      "</map></trizbort>");
    PersistenceRegressionTests.Load(Project.Current, Files.File("old.trizbort"));

    var labels = Project.Current.Elements.OfType<MapLabel>().OrderBy(label => label.Id).ToList();
    labels[0].Kind.ShouldBe(LabelKind.Label);
    labels[0].StyleId.ShouldBe(LabelStyle.DefaultId);

    labels[1].Kind.ShouldBe(LabelKind.Label);
    labels[1].StyleId.ShouldNotBe(LabelStyle.DefaultId);
    labels[1].Look.Shape.ShouldBe(RoomShape.Ellipse);
    labels[1].Look.TextColor.ToArgb().ShouldBe(Color.Red.ToArgb());

    // several lines: a note, its marks escaped so it reads as it did
    labels[2].Kind.ShouldBe(LabelKind.Note);
    labels[2].Style.Kind.ShouldBe(LabelKind.Note);
    LabelMarkdown.PlainText(labels[2].Text).ShouldBe("- lamp *lit*\n# 2 keys");
  }

  [Test]
  public void Escape_KeepsPlainText_AsItWas()
  {
    foreach (var plain in new[] { "# not a heading", "- not a list", "1. not numbered", "| not | a table |", "---",
               "a *star* and _under_ and [[not a link]] and `tick`", "back\\slash" })
      LabelMarkdown.PlainText(LabelMarkdown.Escape(plain)).ShouldBe(plain);
  }

  [Test]
  public void CopyAndPaste_KeepTheStyle_OrBringItToAMapWithoutIt()
  {
    Settings.Reset();
    var title = Title();
    var label = new MapLabel(Project.Current) { Text = "Hi", StyleId = title.Id };
    Project.Current.Elements.Add(label);

    var controller = new CopyController();
    var copy = JsonConvert.DeserializeObject<CopyController.CopyObject>(
      JsonConvert.SerializeObject(controller.CreateCopyObject(new Element[] { label })));
    var pasted = new MapLabel(Project.Current);
    controller.SetLabel(pasted, copy.Labels.Single());
    pasted.StyleId.ShouldBe(title.Id);

    // another map: the style comes too
    Settings.Reset();
    var elsewhere = new MapLabel(Project.Current);
    controller.SetLabel(elsewhere, copy.Labels.Single());
    elsewhere.Style.Name.ShouldBe("Title");
    elsewhere.Look.FontSize.ShouldBe(24);
    elsewhere.Look.TextColor.ToArgb().ShouldBe(Color.Navy.ToArgb());
  }
}
