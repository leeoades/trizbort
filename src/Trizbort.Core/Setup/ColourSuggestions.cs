using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Misc;
using CoreColors = Trizbort.Domain.Misc.Colors;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Setup;

/// <summary>
///   The colour picker's suggestions (Lee, 9 Dec 2026): "I'm not very arty, so just show me some sets of colours to
///   choose from." Each set is eight colours that go together; the picker shows one set, and a pale version of each
///   for fills, with buttons for the next and previous set. No names to give and nothing to manage. With them, the
///   colours the map already uses (<see cref="UsedIn" />): what you've picked and used, not merely picked.
/// </summary>
public static class ColourSuggestions
{
  /// <summary>How far towards white a pale colour is: light enough for a room's fill under dark text.</summary>
  public const float PaleAmount = 0.65f;

  /// <summary>The most colours "In this map" shows.</summary>
  public const int MostUsed = 20;

  private static readonly string[][] _sets = {
    // sea and shore
    new[] { "#1F4E79", "#6FB7D6", "#E8D5A6", "#7D7A73", "#4F7A4A", "#E07A5F", "#9C8466", "#2F2A25" },
    // dungeon
    new[] { "#8A8D91", "#4A4E54", "#E8A33D", "#5E7F3A", "#3B7EA1", "#9E2A2B", "#C9A227", "#E8DFC8" },
    // forest
    new[] { "#2F5D3A", "#7FB069", "#6B4F3A", "#C8B08A", "#5B9BC8", "#8E3B5F", "#F2D16B", "#D9E2DC" },
    // colour-blind safe (Okabe and Ito)
    new[] { "#E69F00", "#56B4E9", "#009E73", "#F0E442", "#0072B2", "#D55E00", "#CC79A7", "#000000" },
    // castle
    new[] { "#6E6E73", "#A4262C", "#2B4C8C", "#C8A13B", "#3D6B4F", "#7A5534", "#F3E3B5", "#3A3A40" },
    // soft (ColorBrewer Set2)
    new[] { "#66C2A5", "#FC8D62", "#8DA0CB", "#E78AC3", "#A6D854", "#FFD92F", "#E5C494", "#B3B3B3" },
    // town
    new[] { "#B5523B", "#5A6470", "#EFE6D4", "#6FA05A", "#E3A33A", "#4F8FB0", "#7B5B3E", "#F5D76E" },
    // parchment inks
    new[] { "#704214", "#2F2A25", "#C08A2E", "#4F8A73", "#A63D2F", "#2E4A7D", "#B8A88A", "#F3E9D2" },
    // space station
    new[] { "#9AA5B1", "#3E4A59", "#F2A900", "#D7263D", "#2EC4B6", "#7BD389", "#14161F", "#E8F1F8" },
    // haunted house
    new[] { "#2E2A33", "#A89F91", "#E9C46A", "#7F1D1D", "#D8E2E9", "#5B6B3A", "#5B2A4E", "#9DB4C0" },
    // strong (ColorBrewer Dark2)
    new[] { "#1B9E77", "#D95F02", "#7570B3", "#E7298A", "#66A61E", "#E6AB02", "#A6761D", "#666666" },
    // light, colour-blind safe (Paul Tol)
    new[] { "#77AADD", "#99DDFF", "#44BB99", "#BBCC33", "#AAAA00", "#EEDD88", "#EE8866", "#FFAABB" },
  };

  private static readonly Lazy<IReadOnlyList<IReadOnlyList<Color>>> _colours = new(() =>
    _sets.Select(set => (IReadOnlyList<Color>)set.Select(ColorTranslator.FromHtml).ToList()).ToList());

  /// <summary>The sets, each of eight colours that go together.</summary>
  public static IReadOnlyList<IReadOnlyList<Color>> Sets => _colours.Value;

  /// <summary>Set <paramref name="index" />, wrapping round either way.</summary>
  public static IReadOnlyList<Color> Set(int index) => Sets[Wrap(index)];

  /// <summary><paramref name="index" /> brought into the sets' range, wrapping round.</summary>
  public static int Wrap(int index) => ((index % Sets.Count) + Sets.Count) % Sets.Count;

  /// <summary>A pale version of <paramref name="colour" />, for fills.</summary>
  public static Color Pale(Color colour, float amount = PaleAmount)
  {
    int Towards(int value) => (int)Math.Round(value + (255 - value) * amount);
    return Color.FromArgb(255, Towards(colour.R), Towards(colour.G), Towards(colour.B));
  }

  /// <summary>
  ///   The colours <paramref name="project" />'s map uses, the most used first (at most <see cref="MostUsed" />): the
  ///   theme's, the regions', the rooms', joins' and backgrounds' own, the label styles' and the room properties'
  ///   marks. The selection and hover colours aren't on the map, so they're left out.
  /// </summary>
  public static IReadOnlyList<Color> UsedIn(Project project)
  {
    var counts = new Dictionary<int, int>();
    var order = new List<Color>();

    void Count(Color colour, int weight = 1)
    {
      if (colour.IsEmpty || colour.A == 0) return;
      var argb = Color.FromArgb(255, colour.R, colour.G, colour.B).ToArgb();
      if (counts.TryGetValue(argb, out var count))
        counts[argb] = count + weight;
      else
      {
        counts[argb] = weight;
        order.Add(Color.FromArgb(argb));
      }
    }

    void CountMaybe(Color? colour)
    {
      if (colour.HasValue) Count(colour.Value);
    }

    if (Settings.Color != null)
      for (var index = 0; index < CoreColors.Count; index++)
        if (index != CoreColors.SelectedLine && index != CoreColors.HoverLine)
          Count(Settings.Color[index]);

    var rooms = project?.Elements.OfType<Room>().ToList() ?? new List<Room>();
    foreach (var region in Settings.Regions ?? new List<Region>())
    {
      var weight = Math.Max(1, rooms.Count(room => string.Equals(room.Region, region.RegionName, StringComparison.OrdinalIgnoreCase)));
      Count(region.RColor, weight);
      Count(region.TextColor, weight);
    }

    foreach (var property in Settings.RoomProperties ?? new List<RoomProperty>())
      if (!string.IsNullOrWhiteSpace(property.Color))
        Count(property.ColorOr(Color.Empty));

    foreach (var style in Settings.LabelStyles ?? new List<LabelStyle>())
    {
      CountMaybe(style.TextColor);
      CountMaybe(style.BorderColor);
      CountMaybe(style.BackgroundColor);
      CountMaybe(style.HeadingColor);
      CountMaybe(style.LinkColor);
      CountMaybe(style.RuleColor);
    }

    if (project != null)
      foreach (var element in project.Elements)
        switch (element)
        {
          case Room room:
            Count(room.RoomFillColor);
            Count(room.SecondFillColor);
            Count(room.RoomBorderColor);
            Count(room.RoomNameColor);
            Count(room.RoomSubtitleColor);
            Count(room.RoomObjectTextColor);
            break;
          case Connection connection:
            Count(connection.ConnectionColor);
            break;
          case Background background:
            Count(background.FillColor);
            Count(background.BorderColor);
            break;
        }

    return order.OrderByDescending(colour => counts[colour.ToArgb()]).Take(MostUsed).ToList();
  }
}
