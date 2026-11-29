using System.IO;
using System.Linq;
using NUnit.Framework;
using Shouldly;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Setup;

namespace Trizbort.Core.Tests;

[TestFixture]
[NonParallelizable]
public class RoomPropertiesTests
{
  private Project _previousProject;
  private string _path;

  [SetUp]
  public void SetUp()
  {
    _previousProject = Project.Current;
    Project.Current = new Project();
    Settings.Reset();
    _path = Path.Combine(Path.GetTempPath(), "trizbort-props-" + System.Guid.NewGuid().ToString("N") + ".trizbort");
  }

  [TearDown]
  public void TearDown()
  {
    Project.Current.Dispose();
    Project.Current = _previousProject;
    Settings.Reset();
    if (File.Exists(_path)) File.Delete(_path);
  }

  private Project SaveAndOpen(Project project)
  {
    new LegacyMapFileEngine(project).Save(_path).ShouldBeTrue();
    Settings.Reset();
    var opened = new Project();
    new LegacyMapFileEngine(opened).Load(_path).ShouldBeTrue();
    return opened;
  }

  [Test]
  public void ANewMap_HasDarkFirst_ThenTheUsualProperties()
  {
    Settings.RoomProperties.Select(p => p.Name).ShouldBe(new[] { "Dark", "Underwater", "Light source", "Dangerous" });
    Settings.RoomProperties[0].Mark.ShouldBe(PropertyMark.Corner);
  }

  [Test]
  public void RoomsAndTheMapsList_AreSavedAndOpened()
  {
    var project = Project.Current;
    Settings.RoomProperties.Add(new RoomProperty { Name = "Spores", Mark = PropertyMark.Pattern, Pattern = MarkPattern.Stars, Size = 9, Color = "#6A9F3A" });
    var room = new Room(project) { Name = "Grotto", IsDark = true };
    room.SetProperty("Spores", true);
    room.SetProperty("Underwater", true);
    project.Elements.Add(room);

    var opened = SaveAndOpen(project);

    var back = opened.Elements.OfType<Room>().Single();
    back.IsDark.ShouldBeTrue();
    back.Properties.ShouldBe(new[] { "Spores", "Underwater" });
    back.HasProperty("dark").ShouldBeTrue();
    var spores = Settings.FindRoomProperty("spores");
    spores.ShouldNotBeNull();
    spores.Mark.ShouldBe(PropertyMark.Pattern);
    spores.Pattern.ShouldBe(MarkPattern.Stars);
    spores.Size.ShouldBe(9);
    spores.Color.ShouldBe("#6A9F3A");
    opened.Dispose();
  }

  [Test]
  public void DarkIsNotAnOtherProperty_AndNamesAreNotRepeated()
  {
    var room = new Room(Project.Current);

    room.Properties = new[] { "Dark", "Underwater", "underwater", "" };

    room.Properties.ShouldBe(new[] { "Underwater" });
    room.IsDark.ShouldBeFalse();
    room.SetProperty("Dark", true);
    room.IsDark.ShouldBeTrue();
    room.SetProperty("Underwater", false);
    room.Properties.ShouldBeEmpty();
  }

  [Test]
  public void UseList_CarriesRenamesAndDeletionsToTheRooms()
  {
    var project = Project.Current;
    var room = new Room(project);
    room.Properties = new[] { "Underwater", "Dangerous" };
    project.Elements.Add(room);
    var list = Settings.RoomProperties.Select(p =>
    {
      var copy = p.Clone();
      copy.Key = p.Name;
      return copy;
    }).ToList();
    list.Single(p => p.Name == "Underwater").Name = "Flooded";
    list.RemoveAll(p => p.Name == "Dangerous");
    list.Add(new RoomProperty { Name = "Spores" });

    RoomProperties.UseList(project, list);

    room.Properties.ShouldBe(new[] { "Flooded" });
    Settings.RoomProperties.Select(p => p.Name).ShouldBe(new[] { "Dark", "Flooded", "Light source", "Spores" });
    Settings.RoomProperties.ShouldAllBe(p => p.Key == null);
  }

  [Test]
  public void ATheme_MarksTheMapsPropertiesByName_WithoutAddingAny()
  {
    var theme = MapTheme.Capture("Mine");
    theme.RoomProperties.Single(p => p.Name == "Underwater").Mark = PropertyMark.Badge;
    theme.RoomProperties.Add(new RoomProperty { Name = "Not on this map" });
    Settings.RoomProperties.RemoveAll(p => p.Name == "Dangerous");

    theme.Apply(false);

    Settings.FindRoomProperty("Underwater").Mark.ShouldBe(PropertyMark.Badge);
    Settings.FindRoomProperty("Not on this map").ShouldBeNull();
    Settings.FindRoomProperty("Dangerous").ShouldBeNull();
  }

  [Test]
  public void AThemeFromBeforeRoomProperties_StillLoads_AndLeavesTheMarksAlone()
  {
    var theme = MapTheme.Capture("Old");
    theme.RoomProperties = null;
    var file = Path.ChangeExtension(_path, ".trizbort-theme");
    try
    {
      theme.Save(file);
      File.ReadAllText(file).ShouldNotContain("RoomProperties\": [");
      var loaded = MapTheme.Load(file);
      Settings.RoomProperties[1].Mark = PropertyMark.Pattern;

      loaded.Apply(false);

      Settings.RoomProperties[1].Mark.ShouldBe(PropertyMark.Pattern);
    }
    finally
    {
      if (File.Exists(file)) File.Delete(file);
    }
  }

  [Test]
  public void NameProblem_RefusesEmptyRepeatedAndSeparatorNames()
  {
    RoomProperties.NameProblem("", new[] { "Dark" }).ShouldNotBeNull();
    RoomProperties.NameProblem("a|b", new[] { "Dark" }).ShouldNotBeNull();
    RoomProperties.NameProblem("dark", new[] { "Dark" }).ShouldNotBeNull();
    RoomProperties.NameProblem("Spores", new[] { "Dark" }).ShouldBeNull();
  }
}
