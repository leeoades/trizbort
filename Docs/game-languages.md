# Supporting games in other languages

[Back to the guide](index.md)

Automap can recognize movement commands and exit words in a game's transcript using a **game-language pack**. Choose
the game's language in the Automapping dialog. This setting is independent of Recast's interface language: for
example, you can use Recast in English while mapping a game in French.

English is built in. Other game languages are downloaded when selected. The catalog currently lists the languages
available in `game-languages/languages.json`; you can help by adding a pack for another language or improving one
already there. Each choice shows the flag for its catalog country.

## What a pack contains

Each file in `game-languages/` is a JSON vocabulary pack, such as `en.json`. It has a language code and names, then:

- `movementCommands`: movement words and abbreviations mapped to a direction. The direction names are fixed: `North`,
  `NorthEast`, `East`, `SouthEast`, `South`, `SouthWest`, `West`, `NorthWest`, `Up`, `Down`, `In` and `Out`.
- `exitWords`: words or phrases in a room description, paired with the direction or directions they suggest. For
  instance, a phrase meaning “in every direction” can suggest all eight compass directions.
- `wordsToStripFromCommands`: filler words ignored while recognizing movement.
- `wordsMeaningGo`: leading verbs removed before Automap checks a movement command.
- `nonJourneyCommands`: commands such as “look” or “inventory” that don't mean the player travelled to another room.

Use `game-languages/en.json` as the working example. Translate the words and phrases, not the direction names or JSON
property names. Use common abbreviations that players actually type, and include variations the game uses in its
descriptions. Don't add words that are likely to match ordinary prose or another direction.

The Spanish and German packs are initial starter vocabularies and have not yet been reviewed by fluent speakers of
those languages.

Game-language packs only provide vocabulary; Automap's transcript format and parsing rules still apply. For example,
it looks for the usual `>` prompt and currently recognizes a single movement direction per prompt. A pack can't change
those rules or translate Recast's interface.

## Contribute a pack

1. Copy `game-languages/en.json` to `game-languages/<code>.json`, using a short language code such as `fr` or `pt-BR`.
2. Set `language`, `name` and `englishName`. Translate the vocabulary arrays, keeping the JSON shape and direction
   names unchanged.
3. Add the pack's `code`, `name`, `englishName` and two-letter ISO `countryCode` to `game-languages/languages.json`.
   Choose a representative country for languages used in more than one country. For a new country, add its drawing to
   the Avalonia `CountryFlag` control.
4. Open a pull request. Include examples of the words from real games or transcripts where possible, and note
   ambiguous words that could point in more than one direction.

To try a pack locally before submitting it, place it in the `GameLanguages` folder beside Recast's settings file and
choose it in the Automapping dialog. The settings folder for each system is listed in
[More help](more-help.md#where-your-settings-are-kept). A local pack without an `appVersion` is used as-is, so you can
edit it and try again without waiting for a release.

After review, Recast's release process publishes the pack for download. If a translation needs to be corrected, update
the JSON file and submit another pull request; no application-code changes are needed for vocabulary edits.

## Also translating the interface?

Game words and Recast's menus are separate translations, with separate files and catalogs. See
[Translating Recast](translating.md) to help with the interface language.

