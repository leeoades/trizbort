using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Util;

namespace Trizbort.Setup;

/// <summary>
///   A label or note style ("Title", "Puzzle"), kept in the map and carried by themes (Lee, 4 Dec 2026). Each is for one
///   <see cref="Kind" /> and sets its whole look itself: there's no "based on" (to make one like another, duplicate it).
///   A value left null is what Recast has always drawn.
/// </summary>
public sealed class LabelStyle
{
  /// <summary>The first label style of a new map ("Label"): also the id the oldest maps' labels have.</summary>
  public const string DefaultId = "default";

  /// <summary>The first note style of a new map ("Note").</summary>
  public const string NoteId = "note";

  public string Id { get; set; }
  public string Name { get; set; }

  /// <summary>Labels or notes: a style is for one of them.</summary>
  public LabelKind Kind { get; set; }

  /// <summary>
  ///   Only in maps saved by Recast 0.16 to 0.18, when a style set what differed from another: read, then flattened
  ///   (<see cref="LabelStyleSet.Flatten" />) so each style has its whole look. Never written.
  /// </summary>
  public string BasedOn { get; set; }

  public string FontName { get; set; }
  public float? FontSize { get; set; }
  public bool? Bold { get; set; }
  public bool? Italic { get; set; }
  public Color? TextColor { get; set; }

  /// <summary>The outline: None for none.</summary>
  public BorderDashStyle? BorderStyle { get; set; }

  public Color? BorderColor { get; set; }
  public bool? HasBackground { get; set; }
  public Color? BackgroundColor { get; set; }
  public RoomShape? Shape { get; set; }

  /// <summary>Where the text sits across the label.</summary>
  public LabelAlign? Align { get; set; }

  /// <summary>Where the text sits up and down the label.</summary>
  public LabelVerticalAlign? VerticalAlign { get; set; }

  // notes only: how their Markdown looks

  /// <summary>The size of a top heading (# Heading); smaller ones in proportion. Null: in proportion to the text.</summary>
  public float? HeadingSize { get; set; }

  /// <summary>The colour of headings. Null: the text colour.</summary>
  public Color? HeadingColor { get; set; }

  /// <summary>The colour of links to rooms and web pages. Null: Recast's blue.</summary>
  public Color? LinkColor { get; set; }

  /// <summary>The colour of table lines and lines across (---). Null: the map's border colour.</summary>
  public Color? RuleColor { get; set; }

  public bool IsNote => Kind == LabelKind.Note;

  /// <summary>True when it sets nothing of its own.</summary>
  public bool IsEmpty => FontName == null && FontSize == null && Bold == null && Italic == null && TextColor == null &&
                         BorderStyle == null && BorderColor == null && HasBackground == null &&
                         BackgroundColor == null && Shape == null && Align == null && VerticalAlign == null &&
                         HeadingSize == null && HeadingColor == null && LinkColor == null && RuleColor == null;

  public LabelStyle Clone() => (LabelStyle)MemberwiseClone();

  /// <summary>Every value from <paramref name="other" /> that it sets, set here too.</summary>
  public void SetFrom(LabelStyle other)
  {
    FontName = other.FontName ?? FontName;
    FontSize = other.FontSize ?? FontSize;
    Bold = other.Bold ?? Bold;
    Italic = other.Italic ?? Italic;
    TextColor = other.TextColor ?? TextColor;
    BorderStyle = other.BorderStyle ?? BorderStyle;
    BorderColor = other.BorderColor ?? BorderColor;
    HasBackground = other.HasBackground ?? HasBackground;
    BackgroundColor = other.BackgroundColor ?? BackgroundColor;
    Shape = other.Shape ?? Shape;
    Align = other.Align ?? Align;
    VerticalAlign = other.VerticalAlign ?? VerticalAlign;
    HeadingSize = other.HeadingSize ?? HeadingSize;
    HeadingColor = other.HeadingColor ?? HeadingColor;
    LinkColor = other.LinkColor ?? LinkColor;
    RuleColor = other.RuleColor ?? RuleColor;
  }

  /// <summary>Takes every value from <paramref name="other" />, unset ones too: its look becomes this one's.</summary>
  public void SetLookFrom(LabelStyle other)
  {
    FontName = other.FontName;
    FontSize = other.FontSize;
    Bold = other.Bold;
    Italic = other.Italic;
    TextColor = other.TextColor;
    BorderStyle = other.BorderStyle;
    BorderColor = other.BorderColor;
    HasBackground = other.HasBackground;
    BackgroundColor = other.BackgroundColor;
    Shape = other.Shape;
    Align = other.Align;
    VerticalAlign = other.VerticalAlign;
    HeadingSize = other.HeadingSize;
    HeadingColor = other.HeadingColor;
    LinkColor = other.LinkColor;
    RuleColor = other.RuleColor;
  }

  /// <summary>Writes the values it sets as attributes, each name with <paramref name="prefix" /> before it.</summary>
  public void SaveValues(XmlScribe scribe, string prefix = "")
  {
    if (FontName != null) scribe.Attribute(prefix + "fontName", FontName);
    if (FontSize is { } size) scribe.Attribute(prefix + "fontSize", size);
    if (Bold is { } bold) scribe.Attribute(prefix + "bold", bold);
    if (Italic is { } italic) scribe.Attribute(prefix + "italic", italic);
    if (TextColor is { } text) scribe.Attribute(prefix + "textColor", text);
    if (BorderStyle is { } border) scribe.Attribute(prefix + "borderstyle", border.ToString());
    if (BorderColor is { } line) scribe.Attribute(prefix + "borderColor", line);
    if (HasBackground is { } background) scribe.Attribute(prefix + "background", background);
    if (BackgroundColor is { } fill) scribe.Attribute(prefix + "backgroundColor", fill);
    if (Shape is { } shape) scribe.Attribute(prefix + "shape", shape.ToString());
    if (Align is { } align) scribe.Attribute(prefix + "align", align.ToString());
    if (VerticalAlign is { } vertical) scribe.Attribute(prefix + "verticalAlign", vertical.ToString());
    if (HeadingSize is { } headingSize) scribe.Attribute(prefix + "headingSize", headingSize);
    if (HeadingColor is { } heading) scribe.Attribute(prefix + "headingColor", heading);
    if (LinkColor is { } link) scribe.Attribute(prefix + "linkColor", link);
    if (RuleColor is { } rule) scribe.Attribute(prefix + "ruleColor", rule);
  }

  /// <summary>Reads the values written by <see cref="SaveValues" />; anything missing stays unset.</summary>
  public void LoadValues(XmlElementReader element, string prefix = "")
  {
    string Text(string name) => element.Attribute(prefix + name).Text;

    if (Text("fontName") is { Length: > 0 } font) FontName = font;
    if (Text("fontSize") is { Length: > 0 }) FontSize = element.Attribute(prefix + "fontSize").ToFloat();
    if (Text("bold") is { Length: > 0 }) Bold = element.Attribute(prefix + "bold").ToBool();
    if (Text("italic") is { Length: > 0 }) Italic = element.Attribute(prefix + "italic").ToBool();
    if (Text("textColor") is { Length: > 0 }) TextColor = element.Attribute(prefix + "textColor").ToColor(Color.Black);
    if (Enum.TryParse<BorderDashStyle>(Text("borderstyle"), out var border)) BorderStyle = border;
    if (Text("borderColor") is { Length: > 0 }) BorderColor = element.Attribute(prefix + "borderColor").ToColor(Color.Black);
    if (Text("background") is { Length: > 0 }) HasBackground = element.Attribute(prefix + "background").ToBool();
    if (Text("backgroundColor") is { Length: > 0 })
      BackgroundColor = element.Attribute(prefix + "backgroundColor").ToColor(Color.White);
    if (Enum.TryParse<RoomShape>(Text("shape"), out var shape)) Shape = shape;
    if (Enum.TryParse<LabelAlign>(Text("align"), out var align)) Align = align;
    if (Enum.TryParse<LabelVerticalAlign>(Text("verticalAlign"), out var vertical)) VerticalAlign = vertical;
    if (Text("headingSize") is { Length: > 0 }) HeadingSize = element.Attribute(prefix + "headingSize").ToFloat();
    if (Text("headingColor") is { Length: > 0 }) HeadingColor = element.Attribute(prefix + "headingColor").ToColor(Color.Black);
    if (Text("linkColor") is { Length: > 0 }) LinkColor = element.Attribute(prefix + "linkColor").ToColor(Color.Black);
    if (Text("ruleColor") is { Length: > 0 }) RuleColor = element.Attribute(prefix + "ruleColor").ToColor(Color.Black);
  }
}

/// <summary>A label's look, every value worked out (from its style, or what Recast has always drawn).</summary>
public sealed record ResolvedLabelStyle(
  string FontName,
  float FontSize,
  bool Bold,
  bool Italic,
  Color TextColor,
  BorderDashStyle BorderStyle,
  Color BorderColor,
  bool HasBackground,
  Color BackgroundColor,
  RoomShape Shape,
  LabelAlign Align = LabelAlign.Usual,
  LabelVerticalAlign VerticalAlign = LabelVerticalAlign.Usual,
  float HeadingSize = 0,
  Color HeadingColor = default,
  Color LinkColor = default,
  Color RuleColor = default)
{
  public FontStyle FontStyle => (Bold ? FontStyle.Bold : FontStyle.Regular) | (Italic ? FontStyle.Italic : FontStyle.Regular);

  /// <summary>The blue of links where a style doesn't say.</summary>
  public static readonly Color UsualLinkColor = Color.FromArgb(0x1A, 0x5F, 0xB4);
}

/// <summary>The map's label and note styles (in <see cref="Settings.LabelStyles" />).</summary>
public static class LabelStyles
{
  /// <summary>A new map's styles: Label and Note, setting nothing, so they look as labels always have.</summary>
  public static List<LabelStyle> Initial() =>
    new() {
      new LabelStyle { Id = LabelStyle.DefaultId, Name = new UiText("labelStyle.label").InWords(), Kind = LabelKind.Label },
      new LabelStyle { Id = LabelStyle.NoteId, Name = new UiText("labelStyle.note").InWords(), Kind = LabelKind.Note }
    };

  /// <summary>The map's styles.</summary>
  public static LabelStyleSet Current => new(Settings.LabelStyles ??= Initial());

  /// <summary>The map's first label style: what new labels take.</summary>
  public static LabelStyle Default => Current.First(LabelKind.Label);

  public static LabelStyle Find(string id) => Current.Find(id);
  public static bool Has(string id) => Current.Has(id);
  public static ResolvedLabelStyle Resolve(string id) => Current.Resolve(id);
}

/// <summary>
///   A list of label and note styles (the map's, or a copy being edited), in order: the first of each kind is what new
///   labels or notes take.
/// </summary>
public sealed class LabelStyleSet
{
  public LabelStyleSet(List<LabelStyle> styles)
  {
    Styles = styles;
  }

  public List<LabelStyle> Styles { get; }

  /// <summary>The first label style.</summary>
  public LabelStyle Default => First(LabelKind.Label);

  /// <summary>The style with this id; the first label style for an id the list doesn't have.</summary>
  public LabelStyle Find(string id) => Styles.FirstOrDefault(style => style.Id == id) ?? Default;

  /// <summary>The style with this id when it's for <paramref name="kind" />; otherwise the first style of that kind.</summary>
  public LabelStyle Find(string id, LabelKind kind) =>
    Styles.FirstOrDefault(style => style.Id == id && style.Kind == kind) ?? First(kind);

  public bool Has(string id) => Styles.Any(style => style.Id == id);

  /// <summary>The styles for labels, or for notes, in order.</summary>
  public IEnumerable<LabelStyle> OfKind(LabelKind kind) => Styles.Where(style => style.Kind == kind);

  /// <summary>The first style of a kind (what new ones take); one is made if there's none.</summary>
  public LabelStyle First(LabelKind kind)
  {
    var first = Styles.FirstOrDefault(style => style.Kind == kind);
    if (first != null) return first;
    var made = LabelStyles.Initial().First(style => style.Kind == kind);
    if (Has(made.Id)) made.Id = NewId();
    Styles.Add(made);
    return made;
  }

  /// <summary>Every value of the style with this id worked out.</summary>
  public ResolvedLabelStyle Resolve(string id) => Resolve(Find(id));

  /// <summary>Every value of <paramref name="style" />, from what Recast has always drawn where it sets nothing.</summary>
  public static ResolvedLabelStyle Resolve(LabelStyle style)
  {
    var roomFont = Settings.RoomFontMetadata;
    return new ResolvedLabelStyle(
      string.IsNullOrEmpty(style.FontName) ? roomFont?.Name ?? "Arial" : style.FontName,
      style.FontSize ?? roomFont?.Size ?? 13f,
      style.Bold ?? (roomFont != null && roomFont.Style.HasFlag(FontStyle.Bold)),
      style.Italic ?? (roomFont != null && roomFont.Style.HasFlag(FontStyle.Italic)),
      style.TextColor ?? Color.Black,
      style.BorderStyle ?? BorderDashStyle.None,
      style.BorderColor ?? Color.Black,
      style.HasBackground ?? false,
      style.BackgroundColor ?? Color.White,
      style.Shape ?? RoomShape.SquareCorners,
      style.Align ?? LabelAlign.Usual,
      style.VerticalAlign ?? LabelVerticalAlign.Usual,
      style.HeadingSize ?? 0,
      style.HeadingColor ?? Color.Empty,
      style.LinkColor ?? Color.Empty,
      style.RuleColor ?? Color.Empty);
  }

  /// <summary>
  ///   Gives each style that was based on another (maps from Recast 0.16 to 0.18) the values it took from there, so it
  ///   looks the same with no "based on".
  /// </summary>
  public void Flatten()
  {
    var byId = Styles.Where(style => style.Id != null).GroupBy(style => style.Id).ToDictionary(g => g.Key, g => g.First());
    var flat = new Dictionary<LabelStyle, LabelStyle>();
    foreach (var style in Styles)
    {
      var look = style.Clone();
      var seen = new HashSet<string> { style.Id ?? string.Empty };
      var parentId = style.Id == LabelStyle.DefaultId ? null : style.BasedOn ?? LabelStyle.DefaultId;
      while (parentId != null && seen.Add(parentId) && byId.TryGetValue(parentId, out var parent))
      {
        // what the style doesn't set, from the one above it
        var above = parent.Clone();
        above.SetFrom(look);
        look = above;
        parentId = parent.Id == LabelStyle.DefaultId ? null : parent.BasedOn ?? LabelStyle.DefaultId;
      }

      flat[style] = look;
    }

    foreach (var style in Styles)
    {
      style.SetLookFrom(flat[style]);
      style.BasedOn = null;
    }
  }

  /// <summary><paramref name="name" />, or with a number after it, so no other style of the kind has it.</summary>
  public string UniqueName(LabelKind kind, string name, LabelStyle except = null)
  {
    var taken = OfKind(kind).Where(style => style != except).Select(style => style.Name)
      .ToHashSet(StringComparer.CurrentCultureIgnoreCase);
    var unique = name;
    for (var n = 2; taken.Contains(unique); n++) unique = $"{name} {n}";
    return unique;
  }

  public static string NewId() => Guid.NewGuid().ToString("N")[..8];

  /// <summary>A new style of <paramref name="kind" /> with a name not yet used, at the end of its kind.</summary>
  public LabelStyle Add(LabelKind kind, string name)
  {
    var style = new LabelStyle { Id = NewId(), Name = UniqueName(kind, name), Kind = kind };
    var last = Styles.FindLastIndex(s => s.Kind == kind);
    Styles.Insert(last + 1, style);
    return style;
  }

  /// <summary>A copy of <paramref name="style" />, named <paramref name="name" /> (made unique), straight after it.</summary>
  public LabelStyle Duplicate(LabelStyle style, string name)
  {
    var copy = style.Clone();
    copy.Id = NewId();
    copy.Name = UniqueName(style.Kind, name);
    var at = Styles.IndexOf(style);
    Styles.Insert(at < 0 ? Styles.Count : at + 1, copy);
    return copy;
  }

  /// <summary>
  ///   Deletes a style, unless it's the last of its kind. Returns false when it can't. Labels in it are the caller's to
  ///   move first.
  /// </summary>
  public bool Delete(LabelStyle style)
  {
    if (style == null || OfKind(style.Kind).Count() < 2) return false;
    return Styles.Remove(style);
  }

  /// <summary>
  ///   Brings labels from an older map up to date (Lee, 4 Dec 2026): styles flattened; a plain label with more than one
  ///   line becomes a note (its text escaped, so it reads the same); a note in a style for labels gets a note style
  ///   (the style itself when only notes use it); and a label that had a look of its own gets a style with that look,
  ///   named after its own ("Title 2"), shared by labels that looked the same.
  /// </summary>
  public void Adopt(IEnumerable<MapLabel> labels)
  {
    var all = labels.ToList();
    Flatten();

    foreach (var label in all.Where(label => !label.Markdown && label.Text.Contains('\n')))
    {
      label.Text = LabelMarkdown.Escape(label.Text);
      label.Markdown = true;
    }

    // each label in a style for its kind
    foreach (var group in all.GroupBy(label => label.StyleId).ToList())
    {
      var style = Styles.FirstOrDefault(s => s.Id == group.Key);
      if (style == null)
      {
        foreach (var label in group) label.StyleId = First(label.Kind).Id;
        continue;
      }

      var wrong = group.Where(label => label.Kind != style.Kind).ToList();
      if (wrong.Count == 0) continue;
      var kind = wrong[0].Kind;
      LabelStyle target;
      if (wrong.Count == group.Count() && style.Id != LabelStyle.DefaultId && OfKind(style.Kind).Count() > 1)
      {
        style.Kind = kind;
        target = style;
      }
      else if (style.IsEmpty)
      {
        target = First(kind);
      }
      else
      {
        target = style.Clone();
        target.Id = NewId();
        target.Kind = kind;
        target.Name = UniqueName(kind, style.Name);
        Styles.Add(target);
      }

      foreach (var label in wrong) label.StyleId = target.Id;
    }

    // a look of its own: a style with it
    var made = new Dictionary<string, LabelStyle>();
    foreach (var label in all.Where(label => label.LegacyOwn != null))
    {
      var own = label.LegacyOwn;
      label.LegacyOwn = null;
      var style = Find(label.StyleId, label.Kind);
      var look = Resolve(style);
      if (own.Shape == look.Shape) own.Shape = null;
      if (own.BorderStyle == look.BorderStyle) own.BorderStyle = null;
      if (own.HasBackground == look.HasBackground) own.HasBackground = null;
      if (own.TextColor?.ToArgb() == look.TextColor.ToArgb()) own.TextColor = null;
      if (own.BorderColor?.ToArgb() == look.BorderColor.ToArgb()) own.BorderColor = null;
      if (own.BackgroundColor?.ToArgb() == look.BackgroundColor.ToArgb()) own.BackgroundColor = null;
      if (own.FontName == look.FontName) own.FontName = null;
      if (own.FontSize == look.FontSize) own.FontSize = null;
      if (own.Bold == look.Bold) own.Bold = null;
      if (own.Italic == look.Italic) own.Italic = null;
      if (own.Align == look.Align) own.Align = null;
      if (own.VerticalAlign == look.VerticalAlign) own.VerticalAlign = null;
      if (own.IsEmpty) continue;

      var key = string.Join("|", style.Id, own.FontName, own.FontSize, own.Bold, own.Italic, own.TextColor?.ToArgb(),
        own.BorderStyle, own.BorderColor?.ToArgb(), own.HasBackground, own.BackgroundColor?.ToArgb(), own.Shape,
        own.Align, own.VerticalAlign);
      if (!made.TryGetValue(key, out var styled))
      {
        styled = style.Clone();
        styled.SetFrom(own);
        styled.Id = NewId();
        styled.Name = UniqueName(style.Kind, style.Name);
        Styles.Insert(Styles.IndexOf(style) + 1, styled);
        made[key] = styled;
      }

      label.StyleId = styled.Id;
    }

    // a style of each kind, for new labels and notes
    First(LabelKind.Label);
    First(LabelKind.Note);
  }

  /// <summary>A deep copy, to edit without touching the map.</summary>
  public LabelStyleSet Copy() => new(Styles.Select(style => style.Clone()).ToList());
}
