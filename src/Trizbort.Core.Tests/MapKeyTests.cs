using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Shouldly;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Misc;
using Trizbort.Editor.Commands;
using Trizbort.Setup;

namespace Trizbort.Core.Tests;

/// <summary>The map key (Lee, 9 Dec 2026): a box saying what the map's signs, marks and colours mean.</summary>
[NonParallelizable]
public class MapKeyTests : CanvasGestureTestBase
{
  [Test]
  public void AnEmptyMap_HasNothingToExplain()
  {
    AddRoom(0, 0);
    MapKey.EntriesFor(CurrentProject).ShouldBeEmpty();
  }

  [Test]
  public void ItLists_TheSignsAndPropertiesTheMapUses()
  {
    var start = AddRoom(0, 0);
    start.IsStartRoom = true;
    var cellar = AddRoom(100, 0);
    cellar.IsDark = true;
    var pool = AddRoom(200, 0);
    var underwater = Settings.RoomProperties.First(p => !p.IsDark && p.Mark == PropertyMark.EdgeBand);
    pool.SetProperty(underwater.Name, true);

    var entries = MapKey.EntriesFor(CurrentProject);

    entries.Select(e => e.Kind).ShouldBe(new[] { MapKeyEntryKind.StartRoom, MapKeyEntryKind.Property, MapKeyEntryKind.Property });
    entries[1].Property.IsDark.ShouldBeTrue();
    entries[2].Property.ShouldBe(underwater);
  }

  [Test]
  public void Regions_AreListed_OnlyWhenRoomsAreInMoreThanOne()
  {
    var forest = new Region { RegionName = "Key test forest" };
    Settings.Regions.Add(forest);
    try
    {
      var a = AddRoom(0, 0);
      var b = AddRoom(100, 0);
      a.Region = forest.RegionName;
      b.Region = forest.RegionName;
      MapKey.EntriesFor(CurrentProject).ShouldBeEmpty();

      b.Region = Region.DefaultRegion;
      var regions = MapKey.EntriesFor(CurrentProject).Where(e => e.Kind == MapKeyEntryKind.Region).ToList();
      regions.Count.ShouldBe(2);
      regions.ShouldContain(e => e.Region == forest);
    }
    finally
    {
      Settings.Regions.Remove(forest);
    }
  }

  [Test]
  public async Task MapKey_ShowsAndHidesIt_EachOneUndoStep()
  {
    var toggle = CommandCatalogue.CreateDefault().Find("project.toggleMapKey");
    toggle.ShouldNotBeNull();
    Session.Prompts = Trizbort.Editor.NonInteractiveEditorPrompts.Instance;

    await toggle.ExecuteAsync(Session);
    Session.HasMapKey.ShouldBeTrue();
    Session.Selection.Items.ShouldBe(new Element[] { Session.MapKey });

    await toggle.ExecuteAsync(Session);
    Session.HasMapKey.ShouldBeFalse();

    Session.PerformUndo();
    Session.HasMapKey.ShouldBeTrue();
    Session.PerformUndo();
    Session.HasMapKey.ShouldBeFalse();
  }

  [Test]
  public void ItIsPickedUpAnywhereOnIt()
  {
    var key = new MapKey(CurrentProject) { Position = new Vector(10, 10) };
    key.Fit(new Vector(100, 60));
    CurrentProject.Elements.Add(key);

    new Trizbort.Editor.HitTester(Session).HitElement(new Vector(60, 40)).ShouldBe(key);
  }

  [Test]
  public void SavedAndLoaded_WhereItIs()
  {
    var key = new MapKey(CurrentProject) { Position = new Vector(96, 160) };
    CurrentProject.Elements.Add(key);
    var file = Path.GetTempFileName();
    try
    {
      new LegacyMapFileEngine(CurrentProject).Save(file).ShouldBeTrue();
      File.ReadAllText(file).ShouldContain("<key ");
      var loaded = new Project();
      new LegacyMapFileEngine(loaded).Load(file).ShouldBeTrue();
      loaded.Elements.OfType<MapKey>().Single().Position.ShouldBe(new Vector(96, 160));
      loaded.Dispose();
    }
    finally
    {
      File.Delete(file);
    }
  }
}
