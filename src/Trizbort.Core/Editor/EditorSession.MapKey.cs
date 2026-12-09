using System.Linq;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Misc;
using Trizbort.Setup;

namespace Trizbort.Editor;

// The map key: a box saying what the map's signs, marks and colours mean. Lee, 9 Dec 2026.
public sealed partial class EditorSession
{
  /// <summary>The map's key, if it shows one.</summary>
  public MapKey MapKey => Project.Elements.OfType<MapKey>().FirstOrDefault();

  public bool HasMapKey => MapKey != null;

  /// <summary>
  ///   Shows the map key, in the top left of the view, or takes it away: one undo step either way. Shown, it's selected,
  ///   ready to drag where it's wanted.
  /// </summary>
  public void ToggleMapKey()
  {
    var key = MapKey;
    if (key != null)
    {
      Execute(new UiText("undo.hideMapKey"), () =>
      {
        Selection.Remove(key);
        Project.Elements.Remove(key);
      });
      RaiseChanged(EditorChange.Model);
      return;
    }

    key = new MapKey(Project);
    var view = Viewport.VisibleWorldBounds;
    var corner = view.Width > 0 && view.Height > 0
      ? new Vector(view.Left + Settings.GridSize, view.Top + Settings.GridSize)
      : Viewport.Origin;
    key.Position = Settings.Snap(corner);
    var top = Project.Elements.Count == 0 ? 0 : Project.Elements.Max(element => element.ZOrder);
    key.ZOrder = top + 1;
    Execute(new UiText("undo.showMapKey"), () => Project.Elements.Add(key), new Element[] { key });
    Selection.Set(new Element[] { key });
    Project.ActiveSelectedElement = key;
    RaiseChanged(EditorChange.Model);
  }
}
