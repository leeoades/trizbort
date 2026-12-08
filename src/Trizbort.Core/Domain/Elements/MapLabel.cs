using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Trizbort.Domain.Application;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Setup;
using Trizbort.Util;

namespace Trizbort.Domain.Elements;

public class MapLabel : Element, ISizeable
{
  private string _text = new UiText("label.newText").InWords();
  private Vector _position;
  private Vector _size = new(3 * Settings.GridSize, 2 * Settings.GridSize);

  public MapLabel(Project project) : base(project)
  {
    Initialize();
  }

  public MapLabel(Project project, int id) : base(project, id)
  {
    Initialize();
  }

  public override Depth Depth => Depth.Medium;
  public override bool HasDialog => true;

  public override string Name {
    get { return Text; }
    set { Text = value; }
  }

  public string Text {
    get { return _text; }
    set {
      value = value ?? string.Empty;
      if (_text == value) return;
      _text = value;
      RaiseChanged();
    }
  }

  /// <summary>
  ///   A note: the text is Markdown (<see cref="Trizbort.Domain.Misc.LabelMarkdown" />): headings, bold and italic,
  ///   lists, tables, and links to rooms, drawn left-aligned. Otherwise a label: one line, drawn as written. Saved as the
  ///   optional <c>markdown</c> attribute, which older versions ignore (they show the text as written).
  /// </summary>
  public bool Markdown {
    get { return _markdown; }
    set { SetField(ref _markdown, value); }
  }

  private bool _markdown;

  /// <summary>A label (one line of plain text) or a note (Markdown): which styles it can take (Lee, 4 Dec 2026).</summary>
  public LabelKind Kind => Markdown ? LabelKind.Note : LabelKind.Label;

  /// <summary>The label's style: its look comes from there.</summary>
  public string StyleId {
    get { return _styleId; }
    set { SetField(ref _styleId, string.IsNullOrEmpty(value) ? LabelStyle.DefaultId : value); }
  }

  private string _styleId = LabelStyle.DefaultId;

  /// <summary>
  ///   A look of its own, read from a map saved before labels lost them (Lee, 4 Dec 2026): turned into a style when
  ///   the map's styles are loaded (<see cref="LabelStyleSet.Adopt" />), then null.
  /// </summary>
  public LabelStyle LegacyOwn { get; set; }

  /// <summary>Its style: the one it names when that's for its kind, otherwise the first of its kind.</summary>
  public LabelStyle Style => LabelStyles.Current.Find(StyleId, Kind);

  /// <summary>The look as drawn: its style's.</summary>
  public ResolvedLabelStyle Look => LabelStyleSet.Resolve(Style);

  public RoomShape Shape => Look.Shape;
  public BorderDashStyle BorderStyle => Look.BorderStyle;
  public bool HasBackground => Look.HasBackground;
  public Color TextColor => Look.TextColor;
  public Color BorderColor => Look.BorderColor;
  public Color BackgroundColor => Look.BackgroundColor;

  public override Vector Position {
    get { return _position; }
    set { SetField(ref _position, value); }
  }

  public Vector Size {
    get { return _size; }
    set { SetField(ref _size, value); }
  }

  public float X => Position.X;
  public float Y => Position.Y;
  public float Width => Size.X;
  public float Height => Size.Y;
  public Rect InnerBounds => new(Position, Size);

  private void Initialize()
  {
    Text = new UiText("label.newText").InWords();
    for (var point = CompassPoint.Min; point <= CompassPoint.Max; point++)
      PortList.Add(new Room.CompassPort(point, this));
  }

  private void SetField<T>(ref T field, T value)
  {
    if (EqualityComparer<T>.Default.Equals(field, value)) return;
    field = value;
    RaiseChanged();
  }

  public Port PortAt(CompassPoint point)
  {
    return PortList.Cast<Room.CompassPort>().First(port => port.CompassPoint == point);
  }

  public override Vector GetPortPosition(Port port)
  {
    return InnerBounds.GetCorner(((Room.CompassPort)port).CompassPoint, Shape, new CornerRadii());
  }

  public override Vector GetPortStalkPosition(Port port)
  {
    var bounds = InnerBounds;
    bounds.Inflate(Settings.ConnectionStalkLength);
    return bounds.GetCorner(((Room.CompassPort)port).CompassPoint);
  }

  public override float Distance(Vector pos, bool includeMargins)
  {
    return pos.DistanceFromRect(UnionBoundsWith(Rect.Empty, includeMargins));
  }

  public override bool Intersects(Rect rect)
  {
    return InnerBounds.IntersectsWith(rect);
  }

  public override Rect UnionBoundsWith(Rect rect, bool includeMargins)
  {
    var bounds = InnerBounds;
    if (includeMargins) bounds.Inflate(Settings.LineWidth);
    return rect == Rect.Empty ? bounds : rect.Union(bounds);
  }

  public void Save(XmlScribe scribe)
  {
    scribe.Attribute("text", Text);
    scribe.Attribute("x", X);
    scribe.Attribute("y", Y);
    scribe.Attribute("w", Width);
    scribe.Attribute("h", Height);
    // the look as drawn, for older versions, which know nothing of styles
    var look = Look;
    scribe.Attribute("shape", look.Shape.ToString());
    scribe.Attribute("borderstyle", look.BorderStyle.ToString());
    scribe.Attribute("background", look.HasBackground);
    scribe.Attribute("textColor", look.TextColor);
    scribe.Attribute("borderColor", look.BorderColor);
    scribe.Attribute("backgroundColor", look.BackgroundColor);
    scribe.Attribute("ZOrder", ZOrder);
    if (Markdown) scribe.Attribute("markdown", Markdown);
    // the style, and the label's own tweaks to it (Recast reads these, not the look above)
    scribe.Attribute("style", StyleId);
  }

  public void Load(XmlElementReader element)
  {
    Text = element.Attribute("text").Text;
    Position = new Vector(element.Attribute("x").ToFloat(), element.Attribute("y").ToFloat());
    Size = new Vector(element.Attribute("w").ToFloat(Width), element.Attribute("h").ToFloat(Height));
    ZOrder = element.Attribute("ZOrder").ToInt();
    Markdown = element.Attribute("markdown").ToBool();

    var style = element.Attribute("style").Text;
    if (!string.IsNullOrEmpty(style))
    {
      StyleId = style;
      // a look of its own, from Recast 0.16 to 0.18: made a style once the map's styles are loaded
      var own = new LabelStyle();
      own.LoadValues(element, "own-");
      LegacyOwn = own.IsEmpty ? null : own;
      return;
    }

    // a map from before styles: the first label style, with everything the label had as a look of its own for now;
    // once the map's styles are loaded, what that style gives anyway is dropped, and the rest made a style (Adopt)
    StyleId = LabelStyle.DefaultId;
    LegacyOwn = new LabelStyle {
      Shape = Enum.TryParse<RoomShape>(element.Attribute("shape").Text, out var shape) ? shape : RoomShape.SquareCorners,
      BorderStyle = Enum.TryParse<BorderDashStyle>(element.Attribute("borderstyle").Text, out var border)
        ? border
        : BorderDashStyle.None,
      HasBackground = element.Attribute("background").ToBool(),
      TextColor = element.Attribute("textColor").ToColor(Color.Black),
      BorderColor = element.Attribute("borderColor").ToColor(Color.Black),
      BackgroundColor = element.Attribute("backgroundColor").ToColor(Color.White)
    };
  }
}
