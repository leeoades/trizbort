# Translating Recast: how to make a language pack well

Read this before making or changing a language pack in `lang/`. It's what we learnt from the first German pack, and
the way of working recommended after its review (ChatGPT, December 2026), so that no language needs that review again.

## The files

| File | What it's for | Languages |
| --- | --- | --- |
| `agent-docs/translating.md` (this) | How to work: the three kinds of job below, and the steps | every |
| [`lang/glossary.md`](../lang/glossary.md) | What Recast's own words mean (a *room* is a place in the game), and the everyday meanings that are wrong | every |
| `lang/context.csv` | Each string's key, English, where it's shown and notes for translators | every |
| `lang/style/<code>.md` ([German](../lang/style/de.md)) | That language's settled words and conventions: decided once, inherited by every later job | one |
| `lang/<code>.json` | The pack itself (format: `lang/README.md`) | one |
| `scripts/lang-todo.py` | The mechanical half: to-do lists, putting translations into the pack, checks | every |

The style guide matters most: once *join*, *room*, *Automap*, *tracking*, *Tidy Map* or *Smart Save* has a word, every
later job uses it and doesn't decide again.

## Judgement here, everything mechanical in scripts

Whoever translates (an agent or a person) decides the words: what a string means, which word fits, label or
sentence, whether it reads well. Scripts and tests do the rest: which strings need doing, comparing versions, writing
the files, checking blanks, access keys, spaces and names, counting. So never retype or regenerate a whole pack, and
don't edit the JSON by hand: get the list from `lang-todo.py`, fill in the translation column, and let
`lang-todo.py --apply` write it (it checks each one first, and writes nothing if any is wrong).

## Three kinds of job

**1. A full audit: a new language, or now and then a whole pack again.** The expensive one, done once per language
(with a native speaker's review), plus an occasional full re-check. Follow *How to make a pack* below. It starts the
language's style guide and ends with a pack that's the baseline.

**2. Keeping a language up to date: each release, or each change to the English.** Only the strings that are new,
changed or gone since the last release:

```
python scripts/lang-todo.py de -o de-todo.csv          # since the newest recast-v tag; or --since <tag or commit>
```

Translate only those rows (a screen at a time, with their where and notes), using the style guide's words. A string
that needs a word the style guide doesn't have: decide it, add it to the style guide, then use it. A *changed* row
shows the old English beside the new: change the translation as much as the meaning changed. Then
`python scripts/lang-todo.py de --apply de-todo.csv` and run the tests. Rows left empty are skipped, so a long list can
be done in parts; what's left stays in English (as Recast shows any string a pack hasn't translated).

**3. Checks: every change, every language.** Deterministic, so no model needed: `LanguagePackTests` run on every pull
request on all three systems (keys, `{0}` blanks, one access key, the spaces at the ends, names kept), and
`python scripts/lang-todo.py --check` runs the same checks on the files straight away. A pull request that changes
`en-GB.json` gets job 2 for each language, in the same pull request or the next.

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

## How to make a pack (job 1)

1. **Style guide first.** Start `lang/style/<code>.md` (laid out as [`de.md`](../lang/style/de.md)): a word for every
   idea in `lang/glossary.md`, checked against the words the platforms already use in that language (Windows' and
   macOS's own menus and key names, LibreOffice, Inkscape), and the conventions: how labels are worded, the polite
   form, quotation marks. Then use only those words. Copy `en-GB.json` to `<code>.json` with no strings, and
   `lang-todo.py <code>` lists every string as missing.
2. **One screen at a time, with its context.** Work through `en-GB.json` by key prefix (a dialog, a menu), with each
   string's `context.csv` row: where it's shown and its notes. Decide for each one: is it a **label** (menu item, button,
   checkbox, heading: short, a noun or infinitive, never an order) or **prose** (a tooltip or message: the language's
   normal polite form, German "Sie")? Keep a menu's access keys different from each other as you go.
3. **Know the feature.** If an explanation isn't clear, read the user guide page (`Docs/`) or the code that shows it
   before translating it, and translate what Recast does, not the English words.
4. **No plain machine translation, string by string.** If an LLM helps, give it the glossary, the rules in
   `lang/README.md` ("Things to keep"), the style guide, and a whole screen with the context rows, and check what comes
   back against the style guide.
5. **Keep** `{0}`, one `_` before a letter, `...`, the spaces and line breaks at each end, Markdown, game commands
   (`tb see`, `n`, `u`), file names and the names listed in the glossary.
6. **Check.** `lang-todo.py --apply` and the app tests (`LanguagePackTests`) check the blanks, the access keys, the
   spaces at the ends and the names. Then back-translate the riskiest strings (single words, short labels, glossary
   words) and compare the meaning with the English.
7. **A native speaker looks at the running app** before it's released, ideally someone who plays IF or uses a drawing
   program: text that doesn't fit, counts (0, 1, many), sentences built from several strings, menus' access keys. Write
   any word they settle into the style guide.

## Changing text later

New English text gets a `context.csv` row (the tests add it): fill in **where** and **notes** so a translator knows
whether it's a label or prose, and say what a glossary word means there if it could be read another way. Note any
string that's joined to another (a leading space) and any `_` that isn't an access key. A new idea of Recast's own goes
in `lang/glossary.md`. Then each language gets job 2.
