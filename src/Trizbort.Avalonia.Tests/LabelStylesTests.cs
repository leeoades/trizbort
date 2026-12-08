using Avalonia.Headless.NUnit;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Setup;

namespace Trizbort.Avalonia.Tests;

/// <summary>
///   Labels and notes in the app (Lee, 4 Dec 2026): the label's Style tab lists the styles of its kind, and the styles
///   are changed in Map Theme, on the Notes and Labels tabs.
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Unit")]
public class LabelStylesTests
{
    private Project? _previousProject;

    [SetUp]
    public void SetUp()
    {
        _previousProject = Project.Current;
        Project.Current = new Project();
        Settings.LabelStyles = LabelStyles.Initial();
    }

    [TearDown]
    public void TearDown()
    {
        var created = Project.Current;
        Project.Current = _previousProject!;
        created.Dispose();
        Settings.LabelStyles = LabelStyles.Initial();
    }

    private static ThemeDesignerViewModel Designer(int tab, bool builtIn = false)
    {
        var designer = new ThemeDesignerViewModel { IsEditable = !builtIn };
        designer.Initialize(builtIn ? MapTheme.BuiltInThemes()[0] : MapTheme.Capture("Mine"));
        designer.Tab = tab;
        // as clicking the first style does
        if (designer.StyleRows.Count > 0) designer.SelectStyle(designer.StyleRows[0].Id);
        return designer;
    }

    // ---- the label's Style tab

    [AvaloniaTest]
    public void LabelDialog_ListsTheStylesOfItsKind_EachShowingItsText()
    {
        var title = LabelStyles.Current.Add(LabelKind.Label, "Title");
        title.FontSize = 24;
        LabelStyles.Current.Add(LabelKind.Note, "Puzzle");
        var label = new MapLabel(Project.Current) { Text = "West of House", StyleId = title.Id };
        Project.Current.Elements.Add(label);

        var vm = new MapLabelPropertiesViewModel();
        vm.Initialize(label);
        vm.IsLabel.ShouldBeTrue();
        vm.StyleOptions.Select(option => option.Name).ShouldBe(new[] { "Label", "Title" });
        vm.SelectedStyle!.Id.ShouldBe(title.Id);
        vm.StyleOptions.ShouldAllBe(option => option.Sample == "West of House" && option.Look != null && !option.Markdown);
        vm.StyleOptions.Single(option => option.Name == "Title").Look!.FontSize.ShouldBe(24);

        vm.Text = "Behind House";
        vm.StyleOptions.ShouldAllBe(option => option.Sample == "Behind House");
    }

    [AvaloniaTest]
    public void NoteDialog_ListsNoteStyles_WithItsMarkdown()
    {
        LabelStyles.Current.Add(LabelKind.Note, "Puzzle");
        var note = new MapLabel(Project.Current) { Markdown = true, Text = "## Troll\n- wants paying", StyleId = LabelStyle.NoteId };
        Project.Current.Elements.Add(note);

        var vm = new MapLabelPropertiesViewModel();
        vm.Initialize(note);
        vm.IsLabel.ShouldBeFalse();
        vm.StyleOptions.Select(option => option.Name).ShouldBe(new[] { "Note", "Puzzle" });
        vm.StyleOptions.ShouldAllBe(option => option.Markdown && option.Sample.StartsWith("## Troll"));
    }

    [AvaloniaTest]
    public void ALabel_IsOneLine_AndKeepsItsKind()
    {
        var label = new MapLabel(Project.Current) { Text = "Old" };
        Project.Current.Elements.Add(label);
        var vm = new MapLabelPropertiesViewModel();
        vm.Initialize(label);
        vm.Text = "Two\nlines";
        vm.ApplyTo(label);
        label.Text.ShouldBe("Two lines");
        label.Markdown.ShouldBeFalse();
        label.StyleId.ShouldBe(LabelStyle.DefaultId);
    }

    [AvaloniaTest]
    public async Task LabelDialog_EditStyles_OpensMapThemeAtItsKind_AndListsTheStylesAgain()
    {
        var note = new MapLabel(Project.Current) { Markdown = true, StyleId = LabelStyle.NoteId };
        Project.Current.Elements.Add(note);
        var vm = new MapLabelPropertiesViewModel();
        vm.Initialize(note);
        (string Id, LabelKind Kind)? asked = null;
        vm.EditStyles = (id, kind) =>
        {
            asked = (id, kind);
            LabelStyles.Current.Add(LabelKind.Note, "Clue");
            return Task.FromResult(true);
        };

        await vm.OpenStyleEditorCommand.ExecuteAsync(null);
        asked.ShouldBe((LabelStyle.NoteId, LabelKind.Note));
        vm.StyleOptions.Select(option => option.Name).ShouldBe(new[] { "Note", "Clue" });
        vm.SelectedStyle!.Id.ShouldBe(LabelStyle.NoteId);
    }

    [AvaloniaTest]
    public void Alignment_Usual_IsCentredForPlainText_AndTopLeftForMarkdown()
    {
        var usual = LabelStyles.Resolve(LabelStyle.DefaultId);
        Trizbort.Avalonia.Drawing.MapLabelDrawingAdapter.PlaceOf(usual, false)
            .ShouldBe((global::Avalonia.Media.TextAlignment.Center, 0.5));
        Trizbort.Avalonia.Drawing.MapLabelDrawingAdapter.PlaceOf(usual, true)
            .ShouldBe((global::Avalonia.Media.TextAlignment.Left, 0.0));

        var set = usual with { Align = LabelAlign.Right, VerticalAlign = LabelVerticalAlign.Bottom };
        Trizbort.Avalonia.Drawing.MapLabelDrawingAdapter.PlaceOf(set, true)
            .ShouldBe((global::Avalonia.Media.TextAlignment.Right, 1.0));
    }

    /// <summary>
    ///   A label's sample is as tall as its text, in Map Theme and a label's Style tab alike, so a big title isn't cut
    ///   off (Lee, 7 Dec 2026); a note's takes the height it's given.
    /// </summary>
    [AvaloniaTest]
    public void ALabelsSample_GrowsToFitABigFont()
    {
        var usual = LabelStyles.Resolve(LabelStyle.DefaultId);
        double HeightFor(float size, bool markdown = false)
        {
            var preview = new Trizbort.Avalonia.Controls.LabelStylePreview
            {
                Look = usual with { FontSize = size }, Sample = "Map by Chris Dymond and Lee Oades. 2026", Markdown = markdown
            };
            preview.Measure(new global::Avalonia.Size(500, double.PositiveInfinity));
            return preview.DesiredSize.Height;
        }

        HeightFor(50).ShouldBeGreaterThan(HeightFor(10) + 40, "50 pt text needs more room than 10 pt");
        HeightFor(50).ShouldBeGreaterThan(110, "a long sample wraps onto a second line at 50 pt in 500 wide");
        HeightFor(50, markdown: true).ShouldBe(0, "a note's height is set by its row");
    }

    // ---- Map Theme: the Notes and Labels tabs

    [AvaloniaTest]
    public void NotesAndLabelsTabs_ListTheirStyles_NoneChosenUntilClicked()
    {
        var designer = new ThemeDesignerViewModel { IsEditable = false };
        designer.Initialize(MapTheme.BuiltInThemes()[0]);
        designer.Tab = ThemeDesignerViewModel.NotesTab;
        designer.StyleRows.Select(row => row.Name).ShouldBe(new[] { "Note", "Puzzle", "To do" });
        designer.StyleRows.ShouldAllBe(row => row.Markdown);
        designer.SelectedStyleRow.ShouldBeNull();
        designer.HasSelectedStyle.ShouldBeFalse();

        designer.SelectedStyleRow = designer.StyleRows[1];
        designer.HasSelectedStyle.ShouldBeTrue();
        designer.SelectedStyleRow!.Name.ShouldBe("Puzzle");
        designer.ClearStyleSelection();
        designer.HasSelectedStyle.ShouldBeFalse();
        designer.StatusNew.ShouldBe("New notes use \"Note\"");

        designer.Tab = ThemeDesignerViewModel.LabelsTab;
        designer.StyleRows.Select(row => row.Name).ShouldBe(new[] { "Label", "Title", "Subtitle", "Small print" });
        designer.StyleRows.ShouldAllBe(row => !row.Markdown);
        designer.StatusNew.ShouldBe("New labels use \"Label\"");

        designer.Tab = ThemeDesignerViewModel.MapTab;
        designer.StyleRows.ShouldBeEmpty();
    }

    [AvaloniaTest]
    public void ChangingAStyle_IsAStepToUndo_AndShowsInItsSample()
    {
        var designer = Designer(ThemeDesignerViewModel.LabelsTab);
        var size = float.Parse(designer.StyleFontSize);
        designer.StyleLarger();
        designer.StyleBold = true;
        designer.StyleTextColor = System.Drawing.Color.Navy;
        designer.SelectedStyleRow!.Look.FontSize.ShouldBe(size + 1);
        designer.SelectedStyleRow.Look.Bold.ShouldBeTrue();
        designer.SelectedStyleRow.Look.TextColor.ToArgb().ShouldBe(System.Drawing.Color.Navy.ToArgb());
        designer.HasChanges.ShouldBeTrue();

        designer.Undo();
        designer.Undo();
        designer.Undo();
        designer.HasChanges.ShouldBeFalse();
        designer.SelectedStyleRow!.Look.FontSize.ShouldBe(size);
    }

    [AvaloniaTest]
    public void NoteStyles_SetHeadingsLinksAndLines()
    {
        var designer = Designer(ThemeDesignerViewModel.NotesTab);
        designer.HeadingSize.ShouldBe("auto");
        designer.HeadingLarger();
        designer.HeadingColor = System.Drawing.Color.Firebrick;
        designer.LinkColor = System.Drawing.Color.Teal;
        designer.RuleColor = System.Drawing.Color.Gray;
        var look = designer.SelectedStyleRow!.Look;
        look.HeadingSize.ShouldBeGreaterThan(0);
        look.HeadingColor.ToArgb().ShouldBe(System.Drawing.Color.Firebrick.ToArgb());
        look.LinkColor.ToArgb().ShouldBe(System.Drawing.Color.Teal.ToArgb());
        look.RuleColor.ToArgb().ShouldBe(System.Drawing.Color.Gray.ToArgb());
    }

    [AvaloniaTest]
    public void Duplicate_MakesACopyStraightAfterIt_Chosen_AndRenamingKeepsNamesUnique()
    {
        var designer = Designer(ThemeDesignerViewModel.NotesTab);
        designer.DuplicateStyle();
        designer.StyleRows.Select(row => row.Name).ShouldBe(new[] { "Note", "Note copy" });
        designer.SelectedStyleRow!.Name.ShouldBe("Note copy");

        designer.SelectedStyleRow.Name = "Puzzle";
        designer.StyleRows.Select(row => row.Name).ShouldBe(new[] { "Note", "Puzzle" });
        designer.StyleRows[1].Name = "Note";
        designer.StyleRows.Select(row => row.Name).ShouldBe(new[] { "Note", "Note 2" });
    }

    [AvaloniaTest]
    public void NewStyle_TakesTheFirstStylesLook_AtTheEnd()
    {
        var designer = Designer(ThemeDesignerViewModel.LabelsTab);
        designer.NewStyle();
        designer.StyleRows.Select(row => row.Name).ShouldBe(new[] { "Label", "New label style" });
        designer.SelectedStyleRow!.Name.ShouldBe("New label style");
    }

    [AvaloniaTest]
    public void TheLastStyleOfAKind_CantBeDeleted_AndBuiltInStylesCantBeChanged()
    {
        Designer(ThemeDesignerViewModel.NotesTab).CanDeleteStyle.ShouldBeFalse();

        var builtIn = Designer(ThemeDesignerViewModel.NotesTab, builtIn: true);
        builtIn.CanDeleteStyle.ShouldBeFalse();
        builtIn.StyleLarger();
        builtIn.DuplicateStyle();
        builtIn.HasChanges.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void DeletingAStyleInUse_MovesItsNotes_WhenTheThemeIsApplied()
    {
        var clue = LabelStyles.Current.Add(LabelKind.Note, "Clue");
        var notes = Enumerable.Range(0, 2)
            .Select(_ => new MapLabel(Project.Current) { Markdown = true, StyleId = clue.Id }).ToList();
        foreach (var note in notes) Project.Current.Elements.Add(note);

        var designer = Designer(ThemeDesignerViewModel.NotesTab);
        designer.SelectedStyleRow = designer.StyleRows.Single(row => row.Name == "Clue");
        designer.StatusUse.ShouldBe("Used by 2 notes");
        designer.SelectedStyleUses.ShouldBe(2);
        designer.OtherStyles.Select(other => other.Name).ShouldBe(new[] { "Note" });

        designer.DeleteStyle(LabelStyle.NoteId);
        designer.StyleRows.Select(row => row.Name).ShouldBe(new[] { "Note" });
        designer.StatusUse.ShouldBe("Used by 2 notes"); // Note will have them

        designer.Working.Apply(false);
        LabelStyles.Has(clue.Id).ShouldBeFalse();
        notes.ShouldAllBe(note => note.StyleId == LabelStyle.NoteId);
    }

    [AvaloniaTest]
    public void AThemeSaved_HasNoMovesInIt()
    {
        var entry = new ThemeEntry(MapTheme.Capture("Mine"), ThemeGroup.Mine);
        var designer = entry.EnsureDesigner();
        designer.Tab = ThemeDesignerViewModel.NotesTab;
        designer.SelectStyle(designer.StyleRows[0].Id);
        designer.DuplicateStyle();
        designer.DeleteStyle(null);
        designer.Working.LabelStyleMoves.ShouldNotBeNull();
        entry.ToSave().LabelStyleMoves.ShouldBeNull();
    }
}
