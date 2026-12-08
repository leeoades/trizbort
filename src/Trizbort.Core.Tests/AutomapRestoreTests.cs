using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Shouldly;
using Trizbort.Automap;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Editor;

namespace Trizbort.Core.Tests;

/// <summary>
///   Lee, 7 Dec 2026: restoring a saved game puts the player wherever the save was. That isn't a way from the room
///   they were in, so automap mustn't join the two.
/// </summary>
[TestFixture]
[Category("Integration")]
public class AutomapRestoreTests : IsolatedProjectTests
{
  private const string Start =
    "Example Game\n\nFirst Room\nA small room.\n\n>e\n\nSecond Room\nAnother room.\n\n";

  private static AutomapSettings Settings()
  {
    var settings = AutomapSettings.Default;
    settings.VerboseTranscript = true;
    settings.AssumeTwoWayConnections = true;
    settings.GuessExits = false;
    return settings;
  }

  private async Task Map(string transcript)
  {
    var path = Files.File("transcript.txt");
    File.WriteAllText(path, transcript);
    var result = await HeadlessAutomap.RunAsync(Project.Current, path, Settings(), NonInteractiveEditorPrompts.Instance);
    result.Succeeded.ShouldBeTrue();
  }

  private static Room RoomNamed(string name) =>
    Project.Current.Elements.OfType<Room>().Single(room => room.Name == name);

  private static bool Joined(Room one, Room other) =>
    Project.Current.Elements.OfType<Connection>().Any(connection =>
      (connection.GetSourceRoom() == one && connection.GetTargetRoom() == other) ||
      (connection.GetSourceRoom() == other && connection.GetTargetRoom() == one));

  // the shapes interpreters print: just "Ok."; a filename asked for on the same line, after a ">" or not; the
  // filename typed at a prompt of its own; a load
  [TestCase(">restore\nOk.\n\n")]
  [TestCase(">restore\nPlease enter a filename [game.sav]: mysave\nOk.\n\n")]
  [TestCase(">restore\nPlease enter a filename [game.sav]: >mysave\nOk.\n\n")]
  [TestCase(">restore\nEnter a file name.\n(Default is \"game.sav\")\n\n>mysave\n\nOk.\n\n")]
  [TestCase(">RESTORE\nOk.\n\n")]
  [TestCase(">load\nOk.\n\n")]
  public async Task RestoringToARoomNotOnTheMap_DoesntJoinItToTheRoomThePlayerWasIn(string restore)
  {
    await Map(Start + restore + "Cellar\nA damp cellar.\n");

    Joined(RoomNamed("Second Room"), RoomNamed("Cellar")).ShouldBeFalse();
    Project.Current.Elements.OfType<Connection>().Count().ShouldBe(1); // First Room to Second Room
  }

  [TestCase(">restore\nOk.\n\n")]
  [TestCase(">restore\nPlease enter a filename [game.sav]: >mysave\nOk.\n\n")]
  [TestCase(">restore\nEnter a file name.\n(Default is \"game.sav\")\n\n>mysave\n\nOk.\n\n")]
  public async Task RestoringToARoomOnTheMap_AddsNoJoin(string restore)
  {
    await Map(Start + ">e\n\nThird Room\nA third room.\n\n" + restore + "First Room\nA small room.\n");

    Joined(RoomNamed("Third Room"), RoomNamed("First Room")).ShouldBeFalse();
    Project.Current.Elements.OfType<Connection>().Count().ShouldBe(2);
  }

  // Lee's case: the game says only "Ok.", and the player goes north from wherever the save was
  [TestCase(">restore\nOk.\n\n")]
  [TestCase(">restore\nPlease enter a filename [game.sav]: >mysave\nOk.\n\n")]
  [TestCase(">restart\n\n")]
  public async Task MovingStraightAfterRestoring_DoesntJoinTheRoomThePlayerWasIn(string restore)
  {
    await Map(Start + restore + ">n\n\nPantry\nA pantry.\n");

    Joined(RoomNamed("Second Room"), RoomNamed("Pantry")).ShouldBeFalse();
    Project.Current.Elements.OfType<Connection>().Count().ShouldBe(1);
  }

  [Test]
  public async Task AfterRestoring_MovingOnJoinsFromTheRestoredRoom()
  {
    await Map(Start + ">restore\nPlease enter a filename [game.sav]: >mysave\nOk.\n\nCellar\nA damp cellar.\n\n" +
              ">n\n\nPantry\nA pantry.\n");

    Joined(RoomNamed("Cellar"), RoomNamed("Pantry")).ShouldBeTrue();
    Joined(RoomNamed("Second Room"), RoomNamed("Cellar")).ShouldBeFalse();
  }
}
