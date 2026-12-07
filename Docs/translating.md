# Translating Recast

[Back to the guide](index.md)

Recast's menus, windows, messages and tooltips can be translated separately from the language of the game you're
mapping. English (UK) is built in; other interface languages are small downloads. You can help by translating the
text, even if you don't write code.

## What to translate

The interface language files are in the repository's `lang/` folder:

| File | What it contains |
|---|---|
| `en-GB.json` | English (UK), the source text and keys. Don't translate this file. |
| `en-US.json` | English (US), included as a language pack. |
| `<code>.json` | A language pack, for example `fr.json`. |
| `languages.json` | The languages people can choose in Application Settings. |
| `context.csv` | Translator's notes: where a string appears and how it is used. |

Each pack has the same keys, with translated text under `strings`. Keep the keys unchanged. For example:

```json
{
  "language": "fr",
  "name": "Français",
  "englishName": "French",
  "strings": {
    "appSettings.general": "Général"
  }
}
```

Translate the values, not the keys. A pack can leave a string untranslated; Recast will show its English source text
until that entry is translated.

## Translator's notes

Use `context.csv` beside the English source to see where each string appears and any notes about it, and
`glossary.md` for what Recast's own words mean (a *room* is a place in the game, a *join* the line between two rooms).
Your language's style guide, `lang/style/<code>.md`, has the words and conventions already chosen for it: use those.
`scripts/lang-todo.py` lists what needs translating since the last release. In particular:

- Keep placeholders such as `{0}` and `{1}`; Recast fills them in with values such as a language name or an error. You
  can move a placeholder to fit the sentence.
- Keep `_` before an access-key letter in menu items and options where the notes call for it. Avoid using the same
  access key twice in the same menu.
- Keep `...` when it indicates that an item opens another window.
- Preserve Markdown, links, line breaks and other formatting in a string. Keep product and technology names such as
  Recast, Trizbort, Inform, TADS and PNG as written.
- Keep labels and buttons short; space is limited, and the notes may explain the context.

If a string's purpose isn't clear from the notes, ask in the pull request rather than guessing.

## Contribute a language

1. Copy `lang/en-GB.json` to `lang/<code>.json`, using the language's usual code (for example `fr` or `pt-BR`).
2. Set `language`, `name` and `englishName`, then translate as many values in `strings` as you can. Leave keys and
   JSON structure intact.
3. Add the language's `code`, `name`, `englishName` and two-letter ISO `countryCode` to `lang/languages.json`. The
   country code selects the flag shown beside the language; add a drawing to the Avalonia `CountryFlag` control for a
   new country.
4. Open a pull request with the translated pack and catalog entry. Include any questions or choices that would help a
   reviewer continue the translation.

For a quick local check, put the pack in a `Languages` folder beside Recast's settings file, then choose it in
**Application Settings > General > Language**. The settings folders are listed in [More help](more-help.md#where-your-settings-are-kept).

The developer notes in [`lang/README.md`](../lang/README.md) cover the pack format and the checks used when changing
the application strings. Once accepted, a release publishes the pack, and Recast downloads the version that matches
the running release.

The initial German interface pack is a machine-translated draft and needs review by a fluent German speaker.

## Game language is separate

Automap's game language tells it which words in the *game transcript* mean movement and exits. It is not the language
of Recast's menus and settings. To contribute those words, see [Supporting games in other languages](game-languages.md).

