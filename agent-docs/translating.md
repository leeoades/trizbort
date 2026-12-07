# Translating Recast: how to make a language pack well

Read this before making or changing a language pack in `lang/` (the pack format is in `lang/README.md`, the words in
`lang/glossary.md`). It's what we learnt from the first German pack, so that the next language doesn't need a review
to put it right.

## What went wrong with German (December 2026)

`lang/de.json` was first made by an agent translating `en-GB.json` one string at a time, much like a machine
translator: without `context.csv`, without a glossary and without anyone who speaks German looking at it. A German
speaker then had it reviewed against `context.csv` (with ChatGPT), and 714 of its 1,641 strings changed; 164 of them
had the wrong meaning. The kinds of mistake, which any language will make the same way:

| Mistake | Strings | Examples (English → first German) |
| --- | --- | --- |
| The everyday sense of a word that means something else in Recast | most of the 164 | room → "Platz" (space), Space key → "Raum", join → "Beitritt" (joining a club), property → "Immobilie" (real estate), tracking → "Sendungsverfolgung" (parcel tracking), characters → "Charaktere", hatch → "Luke", outline → "Gliederung", Right → "Richtig" (correct), move 3 of 40 → "verschieben", Clear colour → "Klare Farbe", Solid → "Solide" |
| A short label read as an order to the user | many | Enter → "Treten Sie ein" (come in), Quit → "Hör auf" (stop it!), Glow around the room → "Leuchten Sie im Raum", Join Rooms → "Treten Sie Räumen bei" |
| Names translated | several | Inform 6 Source → "Informieren Sie 6 Quelle", Markdown → "Abschlag" (a discount), Adventuron → "Abenteuer", the italic button I → "Ich" |
| Not the words every other program uses | 221 | Cut, Exit, key names (Strg, Umschalt, Entf, Pos1), Settings: each language has standard words for these |
| Explanations that say the feature does something else | 67 | "Automap took you to be in {0}" → "Automap led you to {0}": the translator didn't know what the feature does |
| The same idea in different words on different screens | many | |
| Mechanics | 18; about 50 | Spaces or line breaks at the ends lost (Recast joins some strings into one sentence); the same access key twice on one menu |

The tests then checked only the `{0}` blanks and that there was one access key at most; they now check the spaces at the ends and the names too. The rest needed someone who knew what Recast does and what the words mean
in the language.

## How to make a pack

1. **Glossary first.** Add your language's section to `lang/glossary.md`: a word for every idea in the table there,
   checked against the words the platforms already use in that language (Windows' and macOS's own menus and key names,
   LibreOffice, Inkscape). Then use only those words.
2. **One screen at a time, with its context.** Work through `en-GB.json` by key prefix (a dialog, a menu), with each
   string's `context.csv` row: where it's shown and its notes. Decide for each one: is it a **label** (menu item, button,
   checkbox, heading: short, a noun or infinitive, never an order) or **prose** (a tooltip or message: the language's
   normal polite form, German "Sie")? Keep a menu's access keys different from each other as you go.
3. **Know the feature.** If an explanation isn't clear, read the user guide page (`Docs/`) or the code that shows it
   before translating it, and translate what Recast does, not the English words.
4. **No plain machine translation, string by string.** If an LLM helps, give it the glossary, the rules in
   `lang/README.md` ("Things to keep"), and a whole screen with the context rows, and check what comes back against the
   glossary.
5. **Keep** `{0}`, one `_` before a letter, `...`, the spaces and line breaks at each end, Markdown, game commands
   (`tb see`, `n`, `u`), file names and the names listed in the glossary.
6. **Check.** Run the app tests (`LanguagePackTests` checks the blanks, the access keys, the spaces at the ends and the
   names). Then back-translate the riskiest strings (single words, short labels, glossary words) and compare the
   meaning with the English.
7. **A native speaker looks at the running app** before it's released, ideally someone who plays IF or uses a drawing
   program: text that doesn't fit, counts (0, 1, many), sentences built from several strings, menus' access keys. Write
   any word they settle into the glossary.

## Changing text later

New English text gets a `context.csv` row (the tests add it): fill in **where** and **notes** so a translator knows
whether it's a label or prose, and say what a glossary word means there if it could be read another way. Note any
string that's joined to another (a leading space) and any `_` that isn't an access key.
