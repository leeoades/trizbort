# German (de): style guide

The decisions already made for German, so that each new string uses them rather than deciding again. Use these words
and conventions; if a string needs a word that isn't here, decide it once, add it here, and use it from then on. What
Recast's words mean (in every language) is in [`../glossary.md`](../glossary.md); how to work is in
`agent-docs/translating.md`.

Settled by the review of December 2026 (a German speaker, with ChatGPT, against `context.csv`).

## Conventions

- **Labels** (menu items, buttons, check boxes, tabs, headings) are short infinitives or nouns: "Karte aufräumen",
  "Raum hinzufügen", "Ausprobieren". Never an order with "Sie" ("Treten Sie ein" for Enter was wrong).
- **Prose** (tooltips, messages, explanations, the guide) addresses the user as "Sie".
- **Quotation marks:** „…“, also for a button or menu named in a sentence: „Zur vorherigen Version neu starten“.
- **Names of other things on screen** are quoted in their German wording, so they match what the user sees.
- **Words built into sentences** (0 filled with a noun phrase): word the sentence so it needs no der/die/das that
  would have to agree with what fills it ("Neu verfügbar: 0.").
- **Game commands** (n, u, tb see) and **GitHub's own buttons** ("Comment") stay in English.

## Words

| English | German | Notes |
| --- | --- | --- |
| room | Raum | Never "Platz". |
| join, connection | Verbindung | Never "Beitritt". |
| connector, port | Anschlusspunkt | Never "Stecker". |
| split join | Geteilte Verbindung | |
| dangling connections | Verbindungen mit freien Enden | |
| one-way arrow | Pfeil für Einwegverbindung | |
| label | Beschriftung | Never "Etikett". A label is one line of plain text. |
| note (Markdown, on the map) | Notiz | Notizstil, Beschriftungsstil; never "Anmerkung", "Hinweis". |
| Map style (Map Theme's tab) / sample text | Kartenstil / Beispieltext | |
| heading (in a note) | Überschrift | |
| canvas | Zeichenfläche | |
| grid | Raster | |
| outline | Kontur | Never "Gliederung". |
| theme / style / property | Design / Stil / Eigenschaft | Never "Thema", "Immobilie". |
| Automap / mapping / tracking only | Automap / Kartierung / Nur Positionsverfolgung | Never "Zuordnung", "Sendungsverfolgung". |
| move (a turn) / move (on the map) | Zug / verschieben | |
| directions (route) | Wegbeschreibung, Route berechnen | |
| source code | Quellcode | "Inform _7-Quellcode…" |
| smart save | Intelligentes Speichern | |
| Cut, Exit/Quit, Undo, Redo | Ausschneiden, Beenden, Rückgängig machen, Wiederherstellen | |
| Settings / Preferences | Einstellungen | |
| keys | Strg, Umschalt, Entf, Pos1, Bild auf, Bild ab, Leertaste, Eingabe, Pfeil nach oben | |
| compass | Norden, Nordosten…; short: N, NO, O, SO, S, SW, W, NW | Game commands (n, u) stay as typed in the game. |
| characters (text length) | Zeichen | |
| hatch | Schraffur | |
| solid (line) | Durchgezogen | |
| drag handle | Anfasser | |
| legend (map theme sample) | Legende | |
| map key (the box on the map explaining its signs and colours) | Legende | Never "Schlüssel". |
| token | Token | |
| sign (a room's little badge: start, end, moving room) | Symbol | Never "Schild", "Zeichen". |
| tidy (the map) | aufräumen: „Karte aufräumen“ | |
| join rooms | Räume verbinden | |
| test version / normal version | Testversion / reguläre Version | Help > Test Versions, and betas. |
| build (of a test version) | Build; in a sentence "Testbuild 2 für „…“" | |
| feedback | Feedback (labels), Rückmeldung (sentences) | |
