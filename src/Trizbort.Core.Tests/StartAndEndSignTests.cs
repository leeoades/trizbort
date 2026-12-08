using System.Linq;
using NUnit.Framework;
using Shouldly;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Misc;
using Trizbort.Setup;

namespace Trizbort.Core.Tests;

/// <summary>
///   Lee, 8 Dec 2026: the start and end rooms are marked the same way, by a sign in the corner, each chosen in the theme
///   (symbol, colour, one size for all signs). Glows are for what's happening, not what a room is.
/// </summary>
[TestFixture]
[NonParallelizable]
public class StartAndEndSignTests : IsolatedProjectTests
{
  private Room AddRoom(string name)
  {
    var room = new Room(Project.Current) { Name = name, Position = new Vector(0, 0), Size = new Vector(96, 64) };
    Project.Current.Elements.Add(room);
    return room;
  }

  [Test]
  public void TheEndRoom_HasASign_AfterTheStartRooms()
  {
    var room = AddRoom("Sole Room");
    room.IsStartRoom = true;
    room.IsEndRoom = true;

    var badges = RoomBadges.Of(room);

    badges.Select(b => b.Kind).ShouldBe([RoomBadgeKind.StartRoom, RoomBadgeKind.EndRoom]);
    badges[1].Title.Key.ShouldBe("badge.endRoom");
    badges[1].Description.Key.ShouldBe("badge.endRoomText");
  }

  [Test]
  public void TheSigns_AreTheMapsSize()
  {
    var room = AddRoom("Sole Room");
    room.IsEndRoom = true;
    Settings.BadgeSize = 9;

    RoomBadges.Of(room).Single().Radius.ShouldBe(9);
  }

  [Test]
  public void ATheme_CarriesTheSigns_AndAppliesThem()
  {
    Settings.StartBadge = BadgeSymbol.Star;
    Settings.EndBadge = BadgeSymbol.Tick;
    Settings.BadgeSize = 8;
    var theme = MapTheme.Capture("Mine");
    theme.StartBadge.ShouldBe("Star");
    theme.EndBadge.ShouldBe("Tick");
    theme.BadgeSize.ShouldBe(8);

    Settings.StartBadge = BadgeSymbol.Play;
    Settings.EndBadge = BadgeSymbol.Flag;
    Settings.BadgeSize = 6;
    MapTheme.FromJson(theme.ToJson()).Apply(false);

    Settings.StartBadge.ShouldBe(BadgeSymbol.Star);
    Settings.EndBadge.ShouldBe(BadgeSymbol.Tick);
    Settings.BadgeSize.ShouldBe(8);
  }

  [Test]
  public void AnOlderTheme_WithoutSigns_GivesTheUsualOnes()
  {
    var json = MapTheme.Capture("Older").ToJson()
      .Replace(",\"StartBadge\":\"Play\"", "").Replace(",\"EndBadge\":\"Flag\"", "").Replace(",\"BadgeSize\":6.0", "");
    json.ShouldNotContain("Badge");
    Settings.StartBadge = BadgeSymbol.Dot;

    var older = MapTheme.FromJson(json);
    older.Validate();
    older.Apply(false);

    Settings.StartBadge.ShouldBe(BadgeSymbol.Play);
    Settings.EndBadge.ShouldBe(BadgeSymbol.Flag);
    Settings.BadgeSize.ShouldBe(Settings.DefaultBadgeSize);
  }

  [Test]
  public void TheMap_SavesItsSigns()
  {
    AddRoom("Hall").IsEndRoom = true;
    Settings.StartBadge = BadgeSymbol.Square;
    Settings.EndBadge = BadgeSymbol.Star;
    Settings.BadgeSize = 7;

    new LegacyMapFileEngine(Project.Current).Save(Files.File("signs.trizbort")).ShouldBeTrue();
    Settings.Reset();
    using var loaded = new Project();
    PersistenceRegressionTests.Load(loaded, Files.File("signs.trizbort"));

    Settings.StartBadge.ShouldBe(BadgeSymbol.Square);
    Settings.EndBadge.ShouldBe(BadgeSymbol.Star);
    Settings.BadgeSize.ShouldBe(7);
  }
}
