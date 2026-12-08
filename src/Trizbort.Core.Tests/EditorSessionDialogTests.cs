using System.Drawing;
using System.Linq;
using NUnit.Framework;
using Shouldly;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Editor;
using Trizbort.Setup;

namespace Trizbort.Core.Tests;

/// <summary>Ticket 076: the Label dialog's OK is one undo step, whatever the number of properties it changes.</summary>
[TestFixture]
[NonParallelizable]
[Category("Unit")]
public class EditorSessionDialogTests
{
  private static readonly UiText _labelEditTitle = new("undo.editLabelProperties");

  private Project _previousProject;
  private Project _project;
  private EditorSession _session;

  [SetUp]
  public void SetUp()
  {
    _previousProject = Project.Current;
    _project = new Project();
    Project.Current = _project;
    _session = new EditorSession();
  }

  [TearDown]
  public void TearDown()
  {
    _session.Dispose();
    var current = Project.Current;
    Project.Current = _previousProject;
    if (current != null && current != _previousProject) current.Dispose();
    if (_project != current) _project.Dispose();
  }

  [Test]
  public void LabelEdit_ChangingTextAndStyle_IsOneUndoStep()
  {
    var title = LabelStyles.Current.Add(LabelKind.Label, "Title");
    title.TextColor = Color.Red;
    var label = new MapLabel(_project) { Text = "Before" };
    _project.Elements.Add(label);
    var labelId = label.Id;

    _session.Apply(_labelEditTitle, label, () =>
    {
      label.Text = "After";
      label.StyleId = title.Id;
    });

    _session.Undo.UndoTitle.InWords().ShouldBe(_labelEditTitle);

    _session.PerformUndo();

    // Undo restores a new project object, so look the label up again instead of reusing the old reference.
    var restored = _session.Project.Elements.OfType<MapLabel>().Single(l => l.Id == labelId);
    restored.Text.ShouldBe("Before");
    restored.StyleId.ShouldBe(LabelStyle.DefaultId);
    restored.TextColor.ToArgb().ShouldBe(Color.Black.ToArgb());

    // The single step is gone: nothing further to undo, and redo brings back the whole edit.
    _session.Undo.UndoTitle.InWords().ShouldNotBe(_labelEditTitle.InWords());
    _session.Undo.RedoTitle.InWords().ShouldBe(_labelEditTitle);
  }

  [Test]
  public void LabelEdit_NoChanges_RecordsNothing()
  {
    var label = new MapLabel(_project) { Text = "Same" };
    _project.Elements.Add(label);
    var undoBefore = _session.Undo.UndoTitle;

    _session.Apply(_labelEditTitle, label, () => { });

    _session.Undo.UndoTitle.InWords().ShouldBe(undoBefore);
  }
}
