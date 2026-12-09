using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using CompassPoint = Trizbort.Domain.Misc.CompassPoint;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Setup;

[JsonObject(ItemRequired = Required.Always)]
public sealed class MapTheme
{
  public string Format { get; set; } = "trizbort-theme";
  public int Version { get; set; } = 1;
  public string Name { get; set; }
  public Dictionary<string, string> Colors { get; set; }
  public List<ThemeRegion> Regions { get; set; }
  public ThemeFont RoomFont { get; set; }
  public ThemeFont ObjectFont { get; set; }
  public ThemeFont SubtitleFont { get; set; }
  public ThemeFont LineFont { get; set; }
  public float LineWidth { get; set; }
  public float ArrowSize { get; set; }
  public float TextOffset { get; set; }
  /// <summary>
  ///   Not used since 0.20: Dark's corner is sized with the map's room properties, not by the theme (Lee, 8 Dec 2026).
  ///   Still written, as <see cref="UnusedDarkCornerSize" />, so older versions can read the file; never applied.
  /// </summary>
  public float DarknessStripeSize { get; set; } = UnusedDarkCornerSize;

  public const float UnusedDarkCornerSize = 24;
  public float ObjectListOffset { get; set; }
  public float ConnectionStalkLength { get; set; }
  public RoomShape DefaultRoomShape { get; set; }
  public float GridSize { get; set; }
  public bool GridVisible { get; set; }
  public bool ShowOrigin { get; set; }
  public bool DocumentSpecificMargins { get; set; }
  public float HorizontalMargin { get; set; }
  public float VerticalMargin { get; set; }
  public bool WrapTextAtDashes { get; set; }

  // Optional so that themes exported before hand-drawn became a map setting still load.
  [JsonProperty(Required = Required.Default)]
  public bool HandDrawn { get; set; }

  /// <summary>Where object lists go beside a room (a compass point such as "South"), unless inside. Optional.</summary>
  [JsonProperty(Required = Required.Default)]
  public string ObjectsPosition { get; set; }

  [JsonProperty(Required = Required.Default)]
  public bool ObjectsInside { get; set; }

  /// <summary>
  ///   The label and note styles (Lee, 4 Dec 2026), in order: the first of each kind is what new labels and notes take.
  ///   Optional: themes from before have none, and leave the map's styles as they are.
  /// </summary>
  [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
  public List<ThemeLabelStyle> LabelStyles { get; set; }

  /// <summary>
  ///   Styles deleted in the theme designer, and the style their labels go to: done to the map when the theme is
  ///   applied. Only while designing; never saved in a theme file.
  /// </summary>
  [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
  public List<LabelStyleMove> LabelStyleMoves { get; set; }

  /// <summary>The start room's sign (<see cref="BadgeSymbol" />). Optional: older themes have a pin.</summary>
  [JsonProperty(Required = Required.Default)]
  public string StartBadge { get; set; } = nameof(BadgeSymbol.Pin);

  /// <summary>The end room's sign. Optional: older themes have Flag (they drew a glow, which is gone).</summary>
  [JsonProperty(Required = Required.Default)]
  public string EndBadge { get; set; } = nameof(BadgeSymbol.Flag);

  /// <summary>The radius of rooms' signs. Optional: older themes have the usual 6.</summary>
  [JsonProperty(Required = Required.Default)]
  public float BadgeSize { get; set; } = Settings.DefaultBadgeSize;

  public static MapTheme Capture(string name)
  {
    var colors = new Dictionary<string, string>();
    for (var index = 0; index < Domain.Misc.Colors.Count; index++)
    {
      Domain.Misc.Colors.ToName(index, out var colorName);
      colors.Add(colorName, ColorTranslator.ToHtml(Settings.Color[index]));
    }

    return new MapTheme {
      Name = name,
      Colors = colors,
      Regions = Settings.Regions.Select(region => new ThemeRegion {
        Name = region.RegionName, Fill = ColorTranslator.ToHtml(region.RColor),
        Text = ColorTranslator.ToHtml(region.TextColor)
      }).ToList(),
      RoomFont = Settings.RoomFontMetadata.Clone(),
      ObjectFont = Settings.ObjectFontMetadata.Clone(),
      SubtitleFont = Settings.SubtitleFontMetadata.Clone(),
      LineFont = Settings.LineFontMetadata.Clone(),
      LineWidth = Settings.LineWidth,
      ArrowSize = Settings.ConnectionArrowSize,
      TextOffset = Settings.TextOffsetFromConnection,
      DarknessStripeSize = UnusedDarkCornerSize,
      ObjectListOffset = Settings.ObjectListOffsetFromRoom,
      StartBadge = Settings.StartBadge.ToString(),
      EndBadge = Settings.EndBadge.ToString(),
      BadgeSize = Settings.BadgeSize,
      ConnectionStalkLength = Settings.ConnectionStalkLength,
      DefaultRoomShape = Settings.DefaultRoomShape,
      GridSize = Settings.GridSize,
      GridVisible = Settings.IsGridVisible,
      ShowOrigin = Settings.ShowOrigin,
      DocumentSpecificMargins = Settings.DocumentSpecificMargins,
      HorizontalMargin = Settings.DocHorizontalMargin,
      VerticalMargin = Settings.DocVerticalMargin,
      WrapTextAtDashes = Settings.WrapTextAtDashes,
      HandDrawn = Settings.HandDrawn,
      ObjectsPosition = Settings.DefaultObjectsPosition.ToString(),
      ObjectsInside = Settings.DefaultObjectsInside,
      LabelStyles = Setup.LabelStyles.Current.Styles.Select(ThemeLabelStyle.From).ToList()
    };
  }

  /// <summary>True when two themes describe the same look (names are ignored).</summary>
  public static bool SameLook(MapTheme a, MapTheme b)
  {
    if (a == null || b == null) return false;
    var first = a.Name;
    var second = b.Name;
    var (firstCorner, secondCorner) = (a.DarknessStripeSize, b.DarknessStripeSize);
    try
    {
      // the name, and the dark corner older themes still carry, aren't part of the look
      a.Name = string.Empty;
      b.Name = string.Empty;
      a.DarknessStripeSize = b.DarknessStripeSize = UnusedDarkCornerSize;
      return JsonConvert.SerializeObject(a) == JsonConvert.SerializeObject(b);
    }
    finally
    {
      (a.DarknessStripeSize, b.DarknessStripeSize) = (firstCorner, secondCorner);
      a.Name = first;
      b.Name = second;
    }
  }

  public static MapTheme Load(string fileName)
  {
    var theme = JsonConvert.DeserializeObject<MapTheme>(File.ReadAllText(fileName));
    if (theme == null) throw new UiTextException(new UiText("theme.error.theFileDoesNotContainATheme"));
    theme.Validate();
    return theme;
  }

  /// <summary>A named colour from the theme ("canvas", "border", ...), or <paramref name="fallback" /> when it has none.</summary>
  public Color ColorOf(string name, Color fallback)
  {
    return Colors != null && Colors.TryGetValue(name, out var value) ? ParseColor(value) : fallback;
  }

  /// <summary>A copy that can be changed without touching this one.</summary>
  public MapTheme Clone() => JsonConvert.DeserializeObject<MapTheme>(JsonConvert.SerializeObject(this));

  /// <summary>The theme as text, for comparing and for undo in the designer.</summary>
  public string ToJson() => JsonConvert.SerializeObject(this);

  public static MapTheme FromJson(string json) => JsonConvert.DeserializeObject<MapTheme>(json);

  /// <summary>Sets a named colour ("canvas", "border", ...).</summary>
  public void SetColor(string name, Color color)
  {
    Colors ??= new Dictionary<string, string>();
    Colors[name] = ColorTranslator.ToHtml(color);
  }

  /// <summary>Sets the fill and/or text colour of the default region, the colours rooms get unless a region says otherwise.</summary>
  public void SetDefaultRegionColors(Color? fill, Color? text)
  {
    Regions ??= new List<ThemeRegion>();
    var region = Regions.FirstOrDefault(r => string.Equals(r.Name, Region.DefaultRegion, StringComparison.OrdinalIgnoreCase));
    if (region == null)
    {
      var (oldFill, oldText) = RegionColors(Region.DefaultRegion);
      region = new ThemeRegion { Name = Region.DefaultRegion, Fill = ColorTranslator.ToHtml(oldFill), Text = ColorTranslator.ToHtml(oldText) };
      Regions.Insert(0, region);
    }

    if (fill is { } f) region.Fill = ColorTranslator.ToHtml(f);
    if (text is { } t) region.Text = ColorTranslator.ToHtml(t);
  }

  /// <summary>The fill and text colours the theme gives a region (the default region when it isn't listed).</summary>
  public (Color Fill, Color Text) RegionColors(string regionName)
  {
    var region = Regions?.FirstOrDefault(r => string.Equals(r.Name, regionName, StringComparison.OrdinalIgnoreCase)) ??
                 Regions?.FirstOrDefault(r => string.Equals(r.Name, Region.DefaultRegion, StringComparison.OrdinalIgnoreCase));
    return region == null
      ? (Color.White, ColorOf("border", Color.MidnightBlue))
      : (ParseColor(region.Fill), ParseColor(region.Text));
  }

  public void Save(string fileName)
  {
    Validate();
    File.WriteAllText(fileName, JsonConvert.SerializeObject(this, Formatting.Indented));
  }

  public static bool HasIndividualStyles(Project project)
  {
    var defaultCorners = new CornerRadii();
    if (project.Elements.OfType<Room>().Any(room =>
          room.RoomBorderColor != Color.Transparent || room.RoomFillColor != Color.Transparent ||
          room.RoomNameColor != Color.Transparent || room.RoomSubtitleColor != Color.Transparent ||
          room.RoomObjectTextColor != Color.Transparent || room.SecondFillColor != Color.Transparent ||
          room.Shape != Settings.DefaultRoomShape || room.BorderStyle != BorderDashStyle.Solid ||
          room.HandDrawnStyle != HandDrawnStyle.MapDefault || !room.AllCornersEqual ||
          room.Corners.TopLeft != defaultCorners.TopLeft || room.Corners.TopRight != defaultCorners.TopRight ||
          room.Corners.BottomLeft != defaultCorners.BottomLeft ||
          room.Corners.BottomRight != defaultCorners.BottomRight))
      return true;

    if (project.Elements.OfType<Connection>().Any(connection => connection.ConnectionColor != Color.Transparent))
      return true;

    // labels have no looks of their own: their styles are part of the theme
    return false;
  }

  public void Apply(bool replaceIndividualStyles)
  {
    Validate();
    // Resolve every value before changing the document, including font availability.
    var colors = Colors.ToDictionary(pair => pair.Key, pair => ParseColor(pair.Value));
    var regions = Regions.Select(region => new Region {
      RegionName = region.Name, RColor = ParseColor(region.Fill), TextColor = ParseColor(region.Text)
    }).ToList();
    var fonts = new List<Font>();
    var fontsCreated = false;
    try
    {
      if (OperatingSystem.IsWindows())
      {
        foreach (var font in new[] { RoomFont, ObjectFont, SubtitleFont, LineFont })
          fonts.Add(font.CreateFont());
      }

      fontsCreated = true;
    }
    finally
    {
      if (!fontsCreated)
        foreach (var font in fonts)
          font?.Dispose();
    }

    foreach (var pair in colors)
    {
      Domain.Misc.Colors.FromName(pair.Key, out var index);
      Settings.Color[index] = pair.Value;
    }

    // Region membership is map content. Merge palettes without deleting map-only regions.
    foreach (var region in regions)
    {
      var existing = Settings.Regions.FirstOrDefault(item => string.Equals(
        item.RegionName,
        region.RegionName,
        StringComparison.OrdinalIgnoreCase));
      if (existing == null)
      {
        Settings.Regions.Add(region);
      }
      else
      {
        existing.RColor = region.RColor;
        existing.TextColor = region.TextColor;
      }
    }

    if (OperatingSystem.IsWindows() && fonts.Count == 4)
    {
      Settings.RoomNameFont = fonts[0];
      Settings.ObjectFont = fonts[1];
      Settings.SubtitleFont = fonts[2];
      Settings.LineFont = fonts[3];
    }
    else
    {
      Settings.RoomFontMetadata = RoomFont;
      Settings.ObjectFontMetadata = ObjectFont;
      Settings.SubtitleFontMetadata = SubtitleFont;
      Settings.LineFontMetadata = LineFont;
    }
    Settings.LineWidth = LineWidth;
    Settings.ConnectionArrowSize = ArrowSize;
    Settings.TextOffsetFromConnection = TextOffset;
    Settings.ObjectListOffsetFromRoom = ObjectListOffset;
    Settings.StartBadge = Settings.ReadBadge(StartBadge, BadgeSymbol.Pin);
    Settings.EndBadge = Settings.ReadBadge(EndBadge, BadgeSymbol.Flag);
    Settings.BadgeSize = Math.Clamp(BadgeSize, Settings.MinBadgeSize, Settings.MaxBadgeSize);
    Settings.ConnectionStalkLength = ConnectionStalkLength;
    // rooms that had the map's default shape (and its usual corners) follow the new default; rooms shaped on their own
    // keep theirs unless asked to change (Lee, 29 Nov 2026)
    var oldShape = Settings.DefaultRoomShape;
    if (!replaceIndividualStyles && oldShape != DefaultRoomShape)
    {
      var usual = new CornerRadii();
      foreach (var room in Project.Current.Elements.OfType<Room>().Where(room => room.Shape == oldShape && room.AllCornersEqual &&
                 room.Corners.TopLeft == usual.TopLeft))
      {
        room.Shape = DefaultRoomShape;
        room.StraightEdges = DefaultRoomShape == RoomShape.SquareCorners;
      }
    }

    Settings.DefaultRoomShape = DefaultRoomShape;
    if (Enum.TryParse<CompassPoint>(ObjectsPosition, true, out var objectsAt))
    {
      Settings.DefaultObjectsPosition = ObjectListPlacement.Normalise(objectsAt, ObjectsInside);
      Settings.DefaultObjectsInside = ObjectsInside;
    }
    Settings.GridSize = GridSize;
    Settings.IsGridVisible = GridVisible;
    Settings.ShowOrigin = ShowOrigin;
    Settings.DocumentSpecificMargins = DocumentSpecificMargins;
    Settings.DocHorizontalMargin = HorizontalMargin;
    Settings.DocVerticalMargin = VerticalMargin;
    Settings.WrapTextAtDashes = WrapTextAtDashes;
    Settings.HandDrawn = HandDrawn;
    if (replaceIndividualStyles)
    {
      foreach (var room in Project.Current.Elements.OfType<Room>())
      {
        room.RoomBorderColor = room.RoomFillColor = room.RoomNameColor =
          room.RoomSubtitleColor = room.RoomObjectTextColor = room.SecondFillColor = Color.Transparent;
        room.Shape = DefaultRoomShape;
        room.StraightEdges = DefaultRoomShape == RoomShape.SquareCorners;
        room.Corners = new CornerRadii();
        room.AllCornersEqual = true;
        room.HandDrawnStyle = HandDrawnStyle.MapDefault;
        room.BorderStyle = BorderDashStyle.Solid;
      }

      foreach (var connection in Project.Current.Elements.OfType<Connection>())
        connection.ConnectionColor = Color.Transparent;
    }

    if (LabelStyles != null)
      ApplyLabelStyles(Project.Current);
    else if (replaceIndividualStyles)
    {
      // a theme from before label styles: its colours on the first label style
      var labelDefault = Setup.LabelStyles.Default;
      labelDefault.TextColor = colors["lineText"];
      labelDefault.BorderColor = colors["border"];
      labelDefault.BackgroundColor = regions.Single(region => region.RegionName == Region.DefaultRegion).RColor;
    }

    Project.Current.IsDirty = true;
    Settings.NotifyThemeApplied();
  }

  /// <summary>
  ///   Puts the theme's label and note styles on the map (Lee, 4 Dec 2026). A map style is the theme's when it has the
  ///   same id (the same map, or a built-in theme) or, failing that, the same kind and name; its look and name become the
  ///   theme's. Styles the theme has and the map doesn't are added. The map's other styles stay, after the theme's.
  ///   Styles deleted in the designer go, their labels moved to the style chosen.
  /// </summary>
  private void ApplyLabelStyles(Project project)
  {
    var set = Setup.LabelStyles.Current;
    var ordered = new List<LabelStyle>();
    var byThemeId = new Dictionary<string, LabelStyle>();
    foreach (var themed in LabelStyles)
    {
      var wanted = themed.ToStyle();
      var existing = set.Styles.FirstOrDefault(style => style.Id == wanted.Id && style.Kind == wanted.Kind && !ordered.Contains(style)) ??
                     set.Styles.FirstOrDefault(style => style.Kind == wanted.Kind && !ordered.Contains(style) &&
                                                        string.Equals(style.Name, wanted.Name, StringComparison.CurrentCultureIgnoreCase));
      if (existing == null)
      {
        if (string.IsNullOrEmpty(wanted.Id) || set.Has(wanted.Id) || ordered.Any(style => style.Id == wanted.Id))
          wanted.Id = LabelStyleSet.NewId();
        existing = wanted;
      }
      else
      {
        existing.Name = wanted.Name;
        existing.SetLookFrom(wanted);
      }

      ordered.Add(existing);
      if (!string.IsNullOrEmpty(themed.Id)) byThemeId[themed.Id] = existing;
    }

    var others = set.Styles.Where(style => !ordered.Contains(style)).ToList();
    var labels = project.Elements.OfType<MapLabel>().ToList();
    foreach (var move in LabelStyleMoves ?? new List<LabelStyleMove>())
    {
      var kind = move.LabelKind;
      var gone = others.FirstOrDefault(style => style.Id == move.FromId && style.Kind == kind) ??
                 others.FirstOrDefault(style => style.Kind == kind &&
                                                string.Equals(style.Name, move.FromName, StringComparison.CurrentCultureIgnoreCase));
      if (gone == null) continue;
      var to = move.ToId != null && byThemeId.TryGetValue(move.ToId, out var target) && target.Kind == kind
        ? target
        : ordered.Concat(others).First(style => style.Kind == kind && style != gone);
      foreach (var label in labels.Where(label => label.StyleId == gone.Id)) label.StyleId = to.Id;
      others.Remove(gone);
    }

    Settings.LabelStyles = ordered.Concat(others).ToList();
    var applied = Setup.LabelStyles.Current;
    applied.First(LabelKind.Label);
    applied.First(LabelKind.Note);
  }

  public void Validate()
  {
    if (Format != "trizbort-theme" || Version != 1)
      throw new UiTextException(new UiText("theme.error.thisIsNotASupportedTrizbortThemeExpected"));
    if (string.IsNullOrWhiteSpace(Name)) throw new UiTextException(new UiText("theme.error.theThemeNeedsAName"));
    if (Colors == null || Colors.Count != Domain.Misc.Colors.Count)
      throw new UiTextException(new UiText("theme.error.theThemeMustIncludeAllMapColours"));
    foreach (var pair in Colors)
    {
      if (!Domain.Misc.Colors.FromName(pair.Key, out _))
        throw new UiTextException(new UiText("theme.error.unknownColour", pair.Key));
      ParseColor(pair.Value);
    }

    for (var index = 0; index < Domain.Misc.Colors.Count; index++)
    {
      Domain.Misc.Colors.ToName(index, out var name);
      if (!Colors.ContainsKey(name)) throw new UiTextException(new UiText("theme.error.missingColour", name));
    }

    if (Regions == null || Regions.Count == 0 ||
        Regions.Any(region => region == null || !Region.ValidRegionName(region.Name)) ||
        Regions.Select(region => region.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Regions.Count ||
        Regions.All(region => region.Name != Region.DefaultRegion))
      throw new UiTextException(new UiText("theme.error.theThemeNeedsUniquelyNamedRegionsIncludingNoregion"));
    foreach (var region in Regions)
    {
      ParseColor(region.Fill);
      ParseColor(region.Text);
    }

    foreach (var font in new[] { RoomFont, ObjectFont, SubtitleFont, LineFont })
    {
      if (font == null) throw new UiTextException(new UiText("theme.error.theThemeMustIncludeAllFourFonts"));
      font.Validate();
    }

    if (!Enum.IsDefined(typeof(RoomShape), DefaultRoomShape))
      throw new UiTextException(new UiText("theme.error.invalidDefaultRoomShape"));
    ValidateRange(LineWidth, 0, 100, "lineWidth");
    ValidateRange(GridSize, 2, 4096, "gridSize");
    ValidateRange(ArrowSize, 0, 4096, "arrowSize");
    ValidateRange(TextOffset, 0, 4096, "textOffset");
    ValidateRange(DarknessStripeSize, 0, 4096, "darknessStripeSize");
    ValidateRange(ObjectListOffset, 0, 4096, "objectListOffset");
    ValidateRange(BadgeSize, Settings.MinBadgeSize, Settings.MaxBadgeSize, "badgeSize");
    ValidateRange(ConnectionStalkLength, 0, 4096, "connectionStalkLength");
    ValidateRange(HorizontalMargin, 0, 4096, "horizontalMargin");
    ValidateRange(VerticalMargin, 0, 4096, "verticalMargin");
    if (LabelStyles != null)
      foreach (var style in LabelStyles)
      {
        if (style == null || string.IsNullOrWhiteSpace(style.Name))
          throw new UiTextException(new UiText("theme.error.labelStylesNeedNames"));
        style.Validate();
      }
  }

  internal static Color ParseColor(string value)
  {
    if (string.IsNullOrWhiteSpace(value)) throw new UiTextException(new UiText("theme.error.emptyThemeColour"));
    try
    {
      return ColorTranslator.FromHtml(value);
    }
    catch (ArgumentException exception)
    {
      throw new UiTextException(new UiText("theme.error.invalidColour", value), exception);
    }
  }

  internal static void ValidateRange(float value, float min, float max, string name)
  {
    if (!float.IsFinite(value) || value < min || value > max)
      throw new UiTextException(new UiText("theme.error.range", new UiText("theme.field." + name), min, max));
  }

  /// <remarks>
  ///   Their names are in the app's language (Lee, 9 Dec 2026): a theme is matched by its look, never its name, so a
  ///   built-in theme is found in any language.
  /// </remarks>
  public static IReadOnlyList<MapTheme> BuiltInThemes()
  {
    return new[] {
      CreateBuiltIn(
        new UiText("theme.builtIn.classic").InWords(),
        Color.White,
        Color.White,
        Color.MidnightBlue,
        Color.LightGray,
        RoomShape.SquareCorners,
        "Arial"),
      CreateBuiltIn(
        new UiText("theme.builtIn.parchment").InWords(),
        Color.FromArgb(245, 233, 205),
        Color.FromArgb(255, 248, 226),
        Color.FromArgb(83, 57, 35),
        Color.FromArgb(221, 205, 174),
        RoomShape.RoundedCorners,
        "Georgia"),
      CreateBuiltIn(
        new UiText("theme.builtIn.dark").InWords(),
        Color.FromArgb(30, 33, 39),
        Color.FromArgb(48, 53, 62),
        Color.FromArgb(225, 230, 238),
        Color.FromArgb(65, 70, 80),
        RoomShape.RoundedCorners,
        "Segoe UI"),
      CreateBuiltIn(
        new UiText("theme.builtIn.highContrast").InWords(),
        Color.White,
        Color.White,
        Color.Black,
        Color.LightGray,
        RoomShape.SquareCorners,
        "Arial"),
      CreateBuiltIn(
        new UiText("theme.builtIn.sketch").InWords(),
        Color.White,
        Color.White,
        Color.FromArgb(60, 60, 60),
        Color.FromArgb(232, 232, 232),
        RoomShape.SquareCorners,
        "Segoe Print",
        true)
    };
  }

  private static MapTheme CreateBuiltIn(
    string name,
    Color canvas,
    Color fill,
    Color ink,
    Color grid,
    RoomShape shape,
    string fontName,
    bool handDrawn = false)
  {
    var colors = new Dictionary<string, string>();
    for (var index = 0; index < Domain.Misc.Colors.Count; index++)
    {
      Domain.Misc.Colors.ToName(index, out var colorName);
      colors[colorName] = ColorTranslator.ToHtml(ink);
    }

    colors["canvas"] = ColorTranslator.ToHtml(canvas);
    colors["grid"] = ColorTranslator.ToHtml(grid);
    colors["selectedLine"] = "Gold";
    colors["hoverLine"] = "DarkOrange";
    colors["startRoom"] = "#34A853"; // green, for the start pin
    colors["endRoom"] = "#202124"; // the chequered flag's dark squares
    return new MapTheme {
      Name = name, Colors = colors,
      Regions = new List<ThemeRegion> {
        new() {
          Name = Region.DefaultRegion, Fill = ColorTranslator.ToHtml(fill), Text = ColorTranslator.ToHtml(ink)
        }
      },
      RoomFont = new ThemeFont { Name = fontName, Size = 13 },
      ObjectFont = new ThemeFont { Name = fontName, Size = 11 },
      SubtitleFont = new ThemeFont { Name = fontName, Size = 9 },
      LineFont = new ThemeFont { Name = fontName, Size = 9 },
      LineWidth = 2, ArrowSize = 12, TextOffset = 4, DarknessStripeSize = 24,
      ObjectListOffset = 4, ConnectionStalkLength = 32, DefaultRoomShape = shape,
      GridSize = 32, GridVisible = true, ShowOrigin = true, WrapTextAtDashes = true, HandDrawn = handDrawn,
      ObjectsPosition = nameof(CompassPoint.South),
      LabelStyles = BuiltInLabelStyles(canvas, fill, ink, fontName)
    };
  }

  /// <summary>
  ///   A built-in theme's label and note styles (Lee, 4 Dec 2026): notes Note, Puzzle and To do, labels Label, Title,
  ///   Subtitle and Small print, in the theme's colours. Their ids are the same in every built-in theme, so changing
  ///   theme restyles the same styles.
  /// </summary>
  private static List<ThemeLabelStyle> BuiltInLabelStyles(Color canvas, Color fill, Color ink, string fontName)
  {
    var dark = canvas.GetBrightness() < 0.5f;
    // a warm accent for puzzles: coral on a dark map, brick on a light one
    var accent = dark ? Color.FromArgb(255, 154, 138) : Color.FromArgb(178, 54, 40);
    var quiet = Mix(ink, canvas, 0.45f);
    string Html(Color color) => ColorTranslator.ToHtml(color);
    string Name(string key) => new UiText(key).InWords();

    ThemeLabelStyle Note(string id, string key) => new() {
      Id = id, Name = Name(key), Kind = nameof(LabelKind.Note), Font = fontName, Size = 9, Text = Html(ink),
      Outline = nameof(BorderDashStyle.Solid), OutlineColor = Html(Mix(ink, canvas, 0.3f)), Background = true,
      BackgroundColor = Html(Mix(fill, ink, 0.06f)), Shape = nameof(RoomShape.RoundedCorners),
      Align = nameof(LabelAlign.Usual), VerticalAlign = nameof(LabelVerticalAlign.Usual), RuleColor = Html(Mix(ink, canvas, 0.6f))
    };

    ThemeLabelStyle Label(string id, string key, float size, bool bold = false, bool italic = false, Color? text = null) => new() {
      Id = id, Name = Name(key), Kind = nameof(LabelKind.Label), Font = fontName, Size = size, Bold = bold, Italic = italic,
      Text = Html(text ?? ink), Outline = nameof(BorderDashStyle.None), OutlineColor = Html(ink), Background = false,
      BackgroundColor = Html(fill), Shape = nameof(RoomShape.SquareCorners), Align = nameof(LabelAlign.Usual),
      VerticalAlign = nameof(LabelVerticalAlign.Usual)
    };

    var puzzle = Note("puzzle", "labelStyle.puzzle");
    puzzle.OutlineColor = puzzle.HeadingColor = Html(accent);
    puzzle.BackgroundColor = Html(Mix(fill, accent, dark ? 0.18f : 0.08f));
    puzzle.RuleColor = Html(Mix(accent, canvas, 0.4f));

    var toDo = Note("todo", "labelStyle.toDo");
    toDo.Text = Html(Mix(ink, canvas, 0.2f));
    toDo.Outline = nameof(BorderDashStyle.Dot);
    toDo.OutlineColor = Html(quiet);
    toDo.Background = false;

    return new List<ThemeLabelStyle> {
      Note(LabelStyle.NoteId, "labelStyle.note"), puzzle, toDo,
      Label(LabelStyle.DefaultId, "labelStyle.label", 10),
      Label("title", "labelStyle.title", 16, bold: true),
      Label("subtitle", "labelStyle.subtitle", 11, italic: true),
      Label("small", "labelStyle.smallPrint", 8, text: quiet)
    };
  }

  /// <summary><paramref name="a" /> with <paramref name="amount" /> (0 to 1) of <paramref name="b" /> mixed in.</summary>
  private static Color Mix(Color a, Color b, float amount) => Color.FromArgb(
    (int)Math.Round(a.R + (b.R - a.R) * amount), (int)Math.Round(a.G + (b.G - a.G) * amount),
    (int)Math.Round(a.B + (b.B - a.B) * amount));
}

[JsonObject(ItemRequired = Required.Always)]
public sealed class ThemeRegion
{
  public string Name { get; set; }
  public string Fill { get; set; }
  public string Text { get; set; }
}

[JsonObject(ItemRequired = Required.Always)]
public sealed class ThemeFont
{
  public string Name { get; set; }
  public float Size { get; set; }
  public FontStyle Style { get; set; }

  public ThemeFont Clone() => new() { Name = Name, Size = Size, Style = Style };

  public static ThemeFont Capture(Font font)
  {
    if (font == null) return new ThemeFont { Name = "Arial", Size = 13, Style = FontStyle.Regular };
    return new ThemeFont { Name = RequestedName(font), Size = font.Size, Style = font.Style };
  }

  public void Validate()
  {
    if (string.IsNullOrWhiteSpace(Name)) throw new UiTextException(new UiText("theme.error.emptyThemeFontName"));
    MapTheme.ValidateRange(Size, 2, 256, "fontSize");
    if ((Style & ~(FontStyle.Bold | FontStyle.Italic | FontStyle.Underline | FontStyle.Strikeout)) != 0)
      throw new UiTextException(new UiText("theme.error.invalidThemeFontStyle"));
  }

  public Font CreateFont()
  {
    var font = new Font(Name, Size, Style, GraphicsUnit.World);
    if (!string.Equals(font.FontFamily.Name, Name, StringComparison.OrdinalIgnoreCase))
    {
      font.Dispose();
      throw new UiTextException(new UiText("theme.error.fontNotInstalled", Name));
    }

    return font;
  }

  private static string RequestedName(Font font)
  {
    var original = font.OriginalFontName;
    return string.IsNullOrEmpty(original) ? font.Name : original;
  }
}

/// <summary>A label or note style in a theme: its whole look, colours written as in the rest of the theme.</summary>
[JsonObject(ItemRequired = Required.Default)]
public sealed class ThemeLabelStyle
{
  /// <summary>The style's id, so a theme made from a map puts its looks back on the same styles, renamed or not.</summary>
  public string Id { get; set; }

  public string Name { get; set; }

  /// <summary>"Label" or "Note".</summary>
  public string Kind { get; set; } = nameof(LabelKind.Label);

  public string Font { get; set; }
  public float Size { get; set; }
  public bool Bold { get; set; }
  public bool Italic { get; set; }
  public string Text { get; set; }
  public string Outline { get; set; }
  public string OutlineColor { get; set; }
  public bool Background { get; set; }
  public string BackgroundColor { get; set; }
  public string Shape { get; set; }
  public string Align { get; set; }
  public string VerticalAlign { get; set; }

  // notes: empty for the usual

  public float HeadingSize { get; set; }
  public string HeadingColor { get; set; }
  public string LinkColor { get; set; }
  public string RuleColor { get; set; }

  [JsonIgnore]
  public LabelKind LabelKind => Enum.TryParse<LabelKind>(Kind, true, out var kind) ? kind : LabelKind.Label;

  /// <summary>A map style as a theme has it: every value worked out.</summary>
  public static ThemeLabelStyle From(LabelStyle style)
  {
    var look = LabelStyleSet.Resolve(style);
    static string Html(Color color) => color.IsEmpty ? null : ColorTranslator.ToHtml(color);
    return new ThemeLabelStyle {
      Id = style.Id, Name = style.Name, Kind = style.Kind.ToString(),
      Font = look.FontName, Size = look.FontSize, Bold = look.Bold, Italic = look.Italic,
      Text = ColorTranslator.ToHtml(look.TextColor),
      Outline = look.BorderStyle.ToString(), OutlineColor = ColorTranslator.ToHtml(look.BorderColor),
      Background = look.HasBackground, BackgroundColor = ColorTranslator.ToHtml(look.BackgroundColor),
      Shape = look.Shape.ToString(), Align = look.Align.ToString(), VerticalAlign = look.VerticalAlign.ToString(),
      HeadingSize = look.HeadingSize, HeadingColor = Html(look.HeadingColor), LinkColor = Html(look.LinkColor),
      RuleColor = Html(look.RuleColor)
    };
  }

  /// <summary>The style, with every value set (notes' Markdown colours left unset when the theme has none).</summary>
  public LabelStyle ToStyle()
  {
    static Color? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : MapTheme.ParseColor(value);
    return new LabelStyle {
      Id = Id, Name = Name, Kind = LabelKind,
      FontName = string.IsNullOrWhiteSpace(Font) ? null : Font,
      FontSize = Size > 0 ? Size : null,
      Bold = Bold, Italic = Italic,
      TextColor = Optional(Text),
      BorderStyle = Enum.TryParse<BorderDashStyle>(Outline, true, out var outline) ? outline : BorderDashStyle.None,
      BorderColor = Optional(OutlineColor),
      HasBackground = Background,
      BackgroundColor = Optional(BackgroundColor),
      Shape = Enum.TryParse<RoomShape>(Shape, true, out var shape) ? shape : RoomShape.SquareCorners,
      Align = Enum.TryParse<LabelAlign>(Align, true, out var align) ? align : LabelAlign.Usual,
      VerticalAlign = Enum.TryParse<LabelVerticalAlign>(VerticalAlign, true, out var vertical) ? vertical : LabelVerticalAlign.Usual,
      HeadingSize = HeadingSize > 0 ? HeadingSize : null,
      HeadingColor = Optional(HeadingColor),
      LinkColor = Optional(LinkColor),
      RuleColor = Optional(RuleColor)
    };
  }

  public void Validate()
  {
    if (!Enum.TryParse<LabelKind>(Kind, true, out _))
      throw new UiTextException(new UiText("theme.error.unknownLabelKind", Kind));
    if (Size != 0) MapTheme.ValidateRange(Size, 2, 256, "fontSize");
    if (HeadingSize != 0) MapTheme.ValidateRange(HeadingSize, 2, 256, "fontSize");
    foreach (var color in new[] { Text, OutlineColor, BackgroundColor, HeadingColor, LinkColor, RuleColor })
      if (!string.IsNullOrWhiteSpace(color)) MapTheme.ParseColor(color);
  }

  public ThemeLabelStyle Clone() => (ThemeLabelStyle)MemberwiseClone();
}

/// <summary>A style deleted in the theme designer: its labels go to another style when the theme is applied.</summary>
[JsonObject(ItemRequired = Required.Default)]
public sealed class LabelStyleMove
{
  public string FromId { get; set; }
  public string FromName { get; set; }
  public string Kind { get; set; }
  public string ToId { get; set; }

  [JsonIgnore]
  public LabelKind LabelKind => Enum.TryParse<LabelKind>(Kind, true, out var kind) ? kind : LabelKind.Label;
}
