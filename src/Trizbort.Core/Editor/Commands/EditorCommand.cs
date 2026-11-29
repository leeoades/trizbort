using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Trizbort.Editor.Commands;

/// <summary>
///   One user-invokable editor action. Menus, toolbar, context menus and key bindings are all generated from
///   these definitions.
/// </summary>
public sealed record EditorCommand
{
  public string Id { get; init; }

  public string Title { get; init; }

  /// <summary>
  ///   The key of the title's text in a language pack, when it isn't "command.&lt;id&gt;": a title that differs by
  ///   platform has a key for each ("command.file.exit.quit" is Quit, off Windows).
  /// </summary>
  public string TextKey { get; init; }

  /// <summary>
  ///   The title on a right-click menu, when it needs more than the menu bar's (which has its submenu to say what
  ///   it's about): "Automap: I'm Here" for Project > Automap > I'm Here. Null to use <see cref="Title" />.
  /// </summary>
  public string ContextTitle { get; init; }

  /// <summary>Slash-separated menu location, e.g. <c>Edit/Rooms/Swap</c>. Null for hidden (key-only) commands.</summary>
  public string MenuPath { get; init; }

  /// <summary>Separator group inside the menu; commands are ordered by group, then registration order.</summary>
  public string Group { get; init; }

  public IReadOnlyList<KeyGesture> Gestures { get; init; } = Array.Empty<KeyGesture>();

  public CommandScope Scope { get; init; } = CommandScope.Window;

  public ContextTargets ContextTargets { get; init; } = ContextTargets.None;

  public bool ShowInToolbar { get; init; }

  public string IconKey { get; init; }

  public bool Hidden { get; init; }

  /// <summary>
  ///   The gesture is shown next to the menu item but no key binding is generated (the OS handles it, e.g. Alt+F4).
  /// </summary>
  public bool GestureDisplayOnly { get; init; }

  /// <summary>Toolbar position (ascending). Only used when <see cref="ShowInToolbar" /> is set.</summary>
  public int ToolbarOrder { get; init; }

  /// <summary>A separator is drawn in the toolbar whenever this changes between neighbouring buttons.</summary>
  public string ToolbarGroup { get; init; }

  /// <summary>Position in the canvas context menu (ascending, then registration order).</summary>
  public int ContextOrder { get; init; }

  /// <summary>A separator is drawn in the context menu whenever this changes between neighbouring items.</summary>
  public string ContextGroup { get; init; }

  /// <summary>
  ///   The right-click menu's submenu the command is in ("S_hape"), placed where its first command would be; null at
  ///   the top. (On empty map, where the menu is short, there are no submenus.)
  /// </summary>
  public string ContextSubmenu { get; init; }

  public Func<EditorSession, bool> CanExecuteFunc { get; init; }

  public Func<EditorSession, bool> IsCheckedFunc { get; init; }

  public Func<EditorSession, string> DynamicTitle { get; init; }

  public Func<EditorSession, Task> ExecuteAsyncFunc { get; init; }

  /// <summary>
  ///   When set, the command is a submenu whose items are computed each time the menu is shown (for example the
  ///   regions). The command itself then has no action; <see cref="CanExecuteFunc" /> decides whether the submenu is enabled.
  /// </summary>
  public Func<EditorSession, IReadOnlyList<DynamicMenuItem>> DynamicChildren { get; init; }

  public bool CanExecute(EditorSession session)
  {
    return (ExecuteAsyncFunc != null || DynamicChildren != null) && (CanExecuteFunc == null || CanExecuteFunc(session));
  }

  /// <summary>Null when the command is not a toggle.</summary>
  public bool? IsChecked(EditorSession session)
  {
    return IsCheckedFunc == null ? null : IsCheckedFunc(session);
  }

  public string TitleFor(EditorSession session)
  {
    return DynamicTitle == null ? Title : DynamicTitle(session);
  }

  public Task ExecuteAsync(EditorSession session)
  {
    return ExecuteAsyncFunc == null ? Task.CompletedTask : ExecuteAsyncFunc(session);
  }
}

/// <summary>One item of a dynamic submenu (see <see cref="EditorCommand.DynamicChildren" />).</summary>
public sealed class DynamicMenuItem
{
  /// <summary>Plain text; the menu escapes any mnemonic characters.</summary>
  public string Title { get; set; }

  public bool IsChecked { get; set; }

  public bool IsEnabled { get; set; } = true;

  public Action<EditorSession> Execute { get; set; }

  /// <summary>Run instead of <see cref="Execute" /> when set: for an item that opens a dialog.</summary>
  public Func<EditorSession, System.Threading.Tasks.Task> ExecuteAsync { get; set; }

  /// <summary>False for an action (Add New Region...) rather than one of a set of choices.</summary>
  public bool IsCheckable { get; set; } = true;

  /// <summary>Draw a separator above this item.</summary>
  public bool SeparatorBefore { get; set; }
}
