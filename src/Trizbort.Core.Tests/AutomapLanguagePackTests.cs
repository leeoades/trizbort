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
    File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "GameLanguages", "es.json")));

  private static AutomapLanguagePack GermanPack() => AutomapLanguagePack.Parse(
    File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "GameLanguages", "de.json")));

  [Test]
  public void BuiltInEnglish_IsSeparateFromTheInterfaceLanguageCatalog()
  {
    AutomapLanguagePack.English.Language.ShouldBe("en");
    AutomapLanguagePack.English.MovementCommands[MappableDirection.North]
      .ShouldContain("north");
    AutomapLanguagePack.AvailableLanguages.Select(language => language.Code).ShouldContain("en");
    AutomapLanguagePack.AvailableLanguages.Select(language => language.Code).ShouldContain("de");
    AutomapLanguagePack.AvailableLanguages.Select(language => language.Code).ShouldContain("es");
    AutomapLanguagePack.AvailableLanguages.Single(language => language.Code == "en").CountryCode.ShouldBe("GB");
    AutomapLanguagePack.AvailableLanguages.Single(language => language.Code == "de").CountryCode.ShouldBe("DE");
    AutomapLanguagePack.AvailableLanguages.Single(language => language.Code == "es").CountryCode.ShouldBe("ES");
    AutomapSettings.Default.GameLanguage.ShouldBe("en");
  }

  [Test]
  public void PackJson_RoundTripsMovementAndExitWords()
  {
    var pack = SpanishPack();

    var loaded = AutomapLanguagePack.Parse(pack.ToJson());

    loaded.Language.ShouldBe("es");
    loaded.MovementCommands[MappableDirection.North].ShouldContain("norte");
    loaded.ExitWords.First(group => group.Directions.Contains(MappableDirection.East)).Words.ShouldContain("al este");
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

  [Test]
  public async Task GermanGameLanguage_RecognizesMovementAndDescriptionExits()
  {
    var transcript = Files.File("german-transcript.txt");
    File.WriteAllText(transcript,
      "Beispielspiel\n\nErster Raum\nEin Weg führt nach Osten.\n\nZweiter Raum\nEin weiterer Raum.\n\n>gehe nach Norden\n\nDritter Raum\nNoch ein Raum.\n\n>NO\n\nVierter Raum\nEin weiterer Raum.\n");
    var settings = AutomapSettings.Default;
    settings.FileName = transcript;
    settings.GuessExits = true;
    var parser = new AutomapEngine((_, _) => { }, NonInteractiveEditorPrompts.Instance);

    await parser.StartCl(new AutomapCanvas(), settings, GermanPack());

    var rooms = Project.Current.Elements.OfType<Room>().ToArray();
    rooms.Length.ShouldBe(4);
    var first = rooms.Single(room => room.Name == "Erster Raum");
    var second = rooms.Single(room => room.Name == "Zweiter Raum");
    var guessedExit = Project.Current.Elements.OfType<Connection>()
      .Single(connection => connection.GetSourceRoom() == first && connection.GetTargetRoom() == first);
    guessedExit.GetSourceRoom(out var guessedExitPort);
    guessedExitPort.ShouldBe(CompassPoint.East);
    var moved = Project.Current.Elements.OfType<Connection>()
      .Single(connection => connection.GetSourceRoom() == second && connection.GetTargetRoom().Name == "Dritter Raum");
    moved.GetSourceRoom(out var movedPort);
    movedPort.ShouldBe(CompassPoint.North);
    var third = rooms.Single(room => room.Name == "Dritter Raum");
    var abbreviation = Project.Current.Elements.OfType<Connection>()
      .Single(connection => connection.GetSourceRoom() == third && connection.GetTargetRoom().Name == "Vierter Raum");
    abbreviation.GetSourceRoom(out var abbreviationPort);
    abbreviationPort.ShouldBe(CompassPoint.NorthEast);
  }
}
