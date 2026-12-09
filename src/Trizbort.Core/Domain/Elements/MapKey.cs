using System;
using System.Collections.Generic;
using System.Linq;
using Trizbort.Domain.Application;
using Trizbort.Domain.Misc;
using Trizbort.Setup;
using Trizbort.Util;

namespace Trizbort.Domain.Elements;

/// <summary>What a line of the map key explains.</summary>
public enum MapKeyEntryKind
{
  StartRoom,
  EndRoom,
  Property,
  Region
}

/// <summary>
///   A line of the map key: the start or end room's sign, a room property's mark (<see cref="Property" />), or a
///   region's colours (<see cref="Region" />). <see cref="Name" /> is what it says, in the app's language.
/// </summary>
public sealed record MapKeyEntry(MapKeyEntryKind Kind, string Name, RoomProperty Property = null, Region Region = null);

/// <summary>
///   The map key (Lee, 9 Dec 2026): a box on the map saying what its marks and colours mean. It lists what the map
///   uses: the start and end rooms' signs, each room property some room has, and the regions when the map has more
///   than one. One per map, moved by dragging; the app sizes it to what it lists (<see cref="Fit" />), so only where it
///   is is saved. Map > Map Key shows and hides it.
/// </summary>
public class MapKey : Element, IMoveable
{
  private Vector _position;
  private Vector _size = new(5 * Settings.GridSize, 3 * Settings.GridSize);

  public MapKey(Project project) : base(project)
  {
  }

  public MapKey(Project project, int id) : base(project, id)
  {
  }

  /// <summary>Over the rooms and joins, as a label is.</summary>
  public override Depth Depth => Depth.High;

  public override string Name { get => new UiText("element.mapKey").InWords(); set { } }

  public override Vector Position {
    get => _position;
    set {
      if (_position == value) return;
      _position = value;
      RaiseChanged();
    }
  }

  /// <summary>How big it's drawn: set by the app when it draws it, not saved.</summary>
  public Vector Size => _size;

  public float X => Position.X;
  public float Y => Position.Y;
  public Rect InnerBounds => new(Position, _size);

  /// <summary>The size it's drawn at, worked out by the app from what it lists. Not a change to the map.</summary>
  public void Fit(Vector size)
  {
    _size = size;
  }

  /// <summary>Picked up anywhere on it.</summary>
  public override float Distance(Vector pos, bool includeMargins)
  {
    var bounds = InnerBounds;
    return bounds.Contains(pos) ? 0 : pos.DistanceFromRect(bounds);
  }

  public override bool IsBoxedBy(Rect rect)
  {
    var bounds = InnerBounds;
    return rect.Contains(new Vector(bounds.Left, bounds.Top)) && rect.Contains(new Vector(bounds.Right, bounds.Bottom));
  }

  public override bool Intersects(Rect rect) => InnerBounds.IntersectsWith(rect);

  public override Rect UnionBoundsWith(Rect rect, bool includeMargins)
  {
    var bounds = InnerBounds;
    if (includeMargins) bounds.Inflate(Settings.LineWidth);
    return rect == Rect.Empty ? bounds : rect.Union(bounds);
  }

  public override Vector GetPortPosition(Port port) => Position;

  public override Vector GetPortStalkPosition(Port port) => Position;

  public override bool HasTooltip() => false;

  /// <summary>What the key lists for <paramref name="project" />'s map, in order.</summary>
  public static IReadOnlyList<MapKeyEntry> EntriesFor(Project project)
  {
    var entries = new List<MapKeyEntry>();
    if (project == null) return entries;
    var rooms = project.Elements.OfType<Room>().Where(room => !room.IsReference).ToList();

    if (rooms.Any(room => room.IsStartRoom))
      entries.Add(new MapKeyEntry(MapKeyEntryKind.StartRoom, new UiText("mapKey.startRoom").InWords()));
    if (rooms.Any(room => room.IsEndRoom))
      entries.Add(new MapKeyEntry(MapKeyEntryKind.EndRoom, new UiText("mapKey.endRoom").InWords()));

    foreach (var property in Settings.RoomProperties ?? new List<RoomProperty>())
    {
      var used = property.IsDark ? rooms.Any(room => room.IsDark) : rooms.Any(room => room.HasProperty(property.Name));
      if (used) entries.Add(new MapKeyEntry(MapKeyEntryKind.Property, property.DisplayName, property));
    }

    // regions, when rooms are in more than one (the map's usual region among them, named "No region")
    var regionNames = rooms.Select(room => string.IsNullOrWhiteSpace(room.Region) ? Region.DefaultRegion : room.Region)
      .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    if (regionNames.Count > 1)
      foreach (var region in Settings.Regions ?? new List<Region>())
        if (regionNames.Any(name => string.Equals(name, region.RegionName, StringComparison.OrdinalIgnoreCase)))
          entries.Add(new MapKeyEntry(MapKeyEntryKind.Region, Region.DisplayName(region.RegionName).InWords(), Region: region));

    return entries;
  }

  public void Save(XmlScribe scribe)
  {
    scribe.Attribute("x", X);
    scribe.Attribute("y", Y);
    scribe.Attribute("ZOrder", ZOrder);
  }

  public void Load(XmlElementReader element)
  {
    _position = new Vector(element.Attribute("x").ToFloat(), element.Attribute("y").ToFloat());
    ZOrder = element.Attribute("ZOrder").ToInt();
  }
}
