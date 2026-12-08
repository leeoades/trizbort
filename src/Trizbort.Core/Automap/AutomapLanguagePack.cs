using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Trizbort.Domain.Enums;

namespace Trizbort.Automap;

public sealed class AutomapLanguagePack
{
  private const string LanguagesResource = "Trizbort.Automap.Languages.languages.json";
  private const string EnglishResource = "Trizbort.Automap.Languages.en.json";

  public string Language { get; private set; }
  public string Name { get; private set; }
  public string EnglishName { get; private set; }
  public string AppVersion { get; set; }
  public IReadOnlyDictionary<MappableDirection, IReadOnlyList<string>> MovementCommands { get; private set; }
  public IReadOnlyList<AutomapExitWords> ExitWords { get; private set; }
  public IReadOnlyList<string> WordsToStripFromCommands { get; private set; }
  public IReadOnlyList<string> WordsMeaningGo { get; private set; }
  public IReadOnlyList<string> NonJourneyCommands { get; private set; }

  /// <summary>
  ///   Commands after which the player could be anywhere (restore, load, restart): automap forgets where they are
  ///   until the game shows a room. Packs from before 0.20 don't have them, so they get the English ones.
  /// </summary>
  public IReadOnlyList<string> AnywhereCommands { get; private set; } = _englishAnywhereCommands;

  private static readonly string[] _englishAnywhereCommands = ["restore", "load", "restart"];

  public static AutomapLanguagePack English { get; } = Parse(ReadEmbedded(EnglishResource));

  public static IReadOnlyList<AutomapLanguageInfo> AvailableLanguages { get; } =
    ParseLanguageList(ReadEmbedded(LanguagesResource));

  private static string ReadEmbedded(string resource)
  {
    using var stream = typeof(AutomapLanguagePack).Assembly.GetManifestResourceStream(resource)
      ?? throw new InvalidOperationException($"Missing embedded automap language resource {resource}.");
    using var reader = new StreamReader(stream);
    return reader.ReadToEnd();
  }

  public static AutomapLanguagePack Parse(string json)
  {
    JObject root;
    try
    {
      root = JObject.Parse(json);
    }
    catch (JsonException e)
    {
      throw new FormatException("This isn't an automap language pack:" + " " + e.Message, e);
    }

    var language = (string)root["language"];
    if (!IsLanguageCode(language))
      throw new FormatException("This automap language pack doesn't say its language.");

    var movement = new Dictionary<MappableDirection, IReadOnlyList<string>>();
    if (root["movementCommands"] is not JObject movementCommands)
      throw new FormatException("This automap language pack doesn't contain movement commands.");
    foreach (var property in movementCommands.Properties())
    {
      if (!Enum.TryParse(property.Name, true, out MappableDirection direction) ||
          direction == MappableDirection.None || !Enum.IsDefined(direction))
        throw new FormatException($"Unknown movement direction '{property.Name}'.");
      movement[direction] = ReadWords(property.Value, $"movement commands for {property.Name}");
    }
    if (movement.Count == 0) throw new FormatException("This automap language pack has no movement commands.");

    var exitWords = new List<AutomapExitWords>();
    if (root["exitWords"] is not JArray exitGroups)
      throw new FormatException("This automap language pack doesn't contain exit words.");
    foreach (var group in exitGroups.OfType<JObject>())
    {
      if (group["directions"] is not JArray directions)
        throw new FormatException("An exit-word group doesn't list its directions.");
      var mappedDirections = directions.Select(token =>
      {
        var name = (string)token;
        if (!Enum.TryParse(name, true, out MappableDirection direction) ||
            direction == MappableDirection.None || !Enum.IsDefined(direction))
          throw new FormatException($"Unknown exit direction '{name}'.");
        return direction;
      }).ToArray();
      exitWords.Add(new AutomapExitWords(mappedDirections, ReadWords(group["words"], "exit words")));
    }
    if (exitWords.Count == 0) throw new FormatException("This automap language pack has no exit words.");

    return new AutomapLanguagePack
    {
      Language = language,
      Name = (string)root["name"] ?? language,
      EnglishName = (string)root["englishName"] ?? (string)root["name"] ?? language,
      AppVersion = (string)root["appVersion"],
      MovementCommands = movement,
      ExitWords = exitWords,
      WordsToStripFromCommands = ReadWords(root["wordsToStripFromCommands"], "words to ignore in commands"),
      WordsMeaningGo = ReadWords(root["wordsMeaningGo"], "words meaning go"),
      NonJourneyCommands = ReadWords(root["nonJourneyCommands"], "non-journey commands"),
      AnywhereCommands = root["anywhereCommands"] == null
        ? _englishAnywhereCommands
        : ReadWords(root["anywhereCommands"], "commands after which the player could be anywhere")
    };
  }

  public string ToJson()
  {
    var movement = new JObject();
    foreach (var pair in MovementCommands.OrderBy(pair => pair.Key))
      movement[pair.Key.ToString()] = new JArray(pair.Value);

    var exits = new JArray(ExitWords.Select(group => new JObject
    {
      ["directions"] = new JArray(group.Directions.Select(direction => direction.ToString())),
      ["words"] = new JArray(group.Words)
    }));
    var root = new JObject
    {
      ["language"] = Language,
      ["name"] = Name,
      ["englishName"] = EnglishName,
      ["movementCommands"] = movement,
      ["exitWords"] = exits,
      ["wordsToStripFromCommands"] = new JArray(WordsToStripFromCommands),
      ["wordsMeaningGo"] = new JArray(WordsMeaningGo),
      ["nonJourneyCommands"] = new JArray(NonJourneyCommands),
      ["anywhereCommands"] = new JArray(AnywhereCommands)
    };
    if (!string.IsNullOrEmpty(AppVersion)) root["appVersion"] = AppVersion;
    return root.ToString(Formatting.Indented) + "\n";
  }

  public static IReadOnlyList<AutomapLanguageInfo> ParseLanguageList(string json)
  {
    JObject root;
    try
    {
      root = JObject.Parse(json);
    }
    catch (JsonException e)
    {
      throw new FormatException("This isn't an automap language list:" + " " + e.Message, e);
    }

    var list = new List<AutomapLanguageInfo>();
    if (root["languages"] is JArray languages)
    {
      foreach (var language in languages.OfType<JObject>())
      {
        var code = (string)language["code"];
        if (!IsLanguageCode(code)) continue;
        var name = (string)language["name"] ?? code;
        list.Add(new AutomapLanguageInfo(code, name, (string)language["englishName"] ?? name)
        {
          CountryCode = (string)language["countryCode"] ?? string.Empty
        });
      }
    }
    if (!list.Any(language => language.Code == English.Language))
      list.Insert(0, new AutomapLanguageInfo(English.Language, English.Name, English.EnglishName) { CountryCode = "GB" });
    return list;
  }

  private static IReadOnlyList<string> ReadWords(JToken token, string description)
  {
    if (token is not JArray words)
      throw new FormatException($"This automap language pack doesn't contain {description}.");
    return words.Values<string>().Where(word => !string.IsNullOrWhiteSpace(word)).ToArray();
  }

  private static bool IsLanguageCode(string code) =>
    !string.IsNullOrEmpty(code) && code.All(character =>
      character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-');
}

public sealed record AutomapExitWords(IReadOnlyList<MappableDirection> Directions, IReadOnlyList<string> Words);

public sealed record AutomapLanguageInfo(string Code, string Name, string EnglishName)
{
  public string CountryCode { get; init; } = string.Empty;

  public string Display => Name == EnglishName ? Name : $"{Name} ({EnglishName})";
}
