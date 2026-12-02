using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Shouldly;
using Trizbort.Automap;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Editor;
using Trizbort.Setup;
using AutomapEngine = Trizbort.Automap.Automap;

namespace Trizbort.Core.Tests;

[TestFixture]
public sealed class AutomapLanguagePackTests : IsolatedProjectTests
{
  private static AutomapLanguagePack SpanishPack() => AutomapLanguagePack.Parse(
    """
    {
      "language": "es",
      "name": "Español",
      "englishName": "Spanish",
      "movementCommands": { "North": [ "norte" ] },
      "exitWords": [
        { "directions": [ "East" ], "words": [ "este" ] }
      ],
      "wordsToStripFromCommands": [ "al" ],
      "wordsMeaningGo": [ "ir" ],
      "nonJourneyCommands": [ "mirar" ]
    }
    """);

  [Test]
  public void BuiltInEnglish_IsSeparateFromTheInterfaceLanguageCatalog()
  {
    AutomapLanguagePack.English.Language.ShouldBe("en");
    AutomapLanguagePack.English.MovementCommands[MappableDirection.North]
      .ShouldContain("north");
    AutomapLanguagePack.AvailableLanguages.Select(language => language.Code)
      .ShouldContain("en");
    AutomapSettings.Default.GameLanguage.ShouldBe("en");
  }

  [Test]
  public void PackJson_RoundTripsMovementAndExitWords()
  {
    var pack = SpanishPack();

    var loaded = AutomapLanguagePack.Parse(pack.ToJson());

    loaded.Language.ShouldBe("es");
    loaded.MovementCommands[MappableDirection.North].ShouldContain("norte");
    loaded.ExitWords.Single().Words.ShouldContain("este");
    loaded.WordsToStripFromCommands.ShouldContain("al");
    loaded.WordsMeaningGo.ShouldContain("ir");
    loaded.NonJourneyCommands.ShouldContain("mirar");
  }

  [Test]
  public async Task GameLanguage_RecognizesMovementAndDescriptionExitsFromItsPack()
  {
    var transcript = Files.File("spanish-transcript.txt");
    File.WriteAllText(transcript,
      "Example Game\n\nPrimera Sala\nHay una salida al este.\n\n>ir al norte\n\nSegunda Sala\nOtra habitación.\n");
    var settings = AutomapSettings.Default;
    settings.FileName = transcript;
    settings.GuessExits = true;
    var parser = new AutomapEngine((_, _) => { }, NonInteractiveEditorPrompts.Instance);

    await parser.StartCl(new AutomapCanvas(), settings, SpanishPack());

    var rooms = Project.Current.Elements.OfType<Room>().ToArray();
    rooms.Length.ShouldBe(2);
    var first = rooms.Single(room => room.Name == "Primera Sala");
    var guessedExit = Project.Current.Elements.OfType<Connection>()
      .Single(connection => connection.GetSourceRoom() == first && connection.GetTargetRoom() == first);
    guessedExit.GetSourceRoom(out var guessedExitPort);
    guessedExitPort.ShouldBe(CompassPoint.East);
    var moved = Project.Current.Elements.OfType<Connection>()
      .Single(connection => connection.GetSourceRoom() == first && connection.GetTargetRoom().Name == "Segunda Sala");
    moved.GetSourceRoom(out var movedPort);
    movedPort.ShouldBe(CompassPoint.North);
  }
}
