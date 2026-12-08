# Map themes and theme designer: decisions (29 Nov 2026)

> Design note, written while planning; built in 0.17 (PRs #109 and #110). Where the code or the user guide says
> otherwise, they're right. Mockups: https://claude.ai/artifact/D8ZK97qQLk6yq8hHSTcjVw (boards 0, A–D).

## Map Theme dialog: chooser and designer in one
- Left list: **Custom** (the map's own look; listed first with no heading, only when it matches no theme as the dialog opens, and kept while it's open so you can go back to it), **Built-in**, **My themes**. Each has a thumbnail.
- Buttons: **Duplicate** (copies the chosen theme into My themes; the only way to change a built-in theme), **Import Theme…** (copies a file into `<config>/Themes`, kept for every map), **Export Theme…** (writes the chosen theme to a file).
- Right side: the name (editable for My themes), Undo/Redo, Delete (My themes), and two tabs: **Map style** and **Room properties**.
- Built-in themes are read-only: clicking the sample offers "Duplicate to change it".
- **Apply Theme** saves changes to My themes and applies the chosen look (one undo step). It asks Change Them / Keep Them / Cancel only when rooms or lines have their own styling. **Cancel** asks before throwing changes away.
- Applying reshapes rooms that had the map's usual shape. The selection glow uses the theme's selected colour.
- Infer Default Room Style runs automatically when a map file opens, without marking the map changed.

## Map style (the designer, board A "Sample room studio")
- The sample: Lighthouse (start room, subtitle, objects), with a join that has stalks and a label to the dark Cellar. Beach (end room glow), Pier (selected) and Jetty (under the mouse), each labelled.
- Click a part and a toolbar appears beside it, placed away from the room the part is in:
  - text: font, − size +, bold, italic, colour;
  - joins: thickness, arrow, straight-out (stalk), colour; label gap;
  - room: shape, fill, border;
  - dark corner size;
  - end room, selected and hover colours;
  - map: canvas, grid, hand-drawn.
- The object list can be dragged to any of the 8 sides or corners, or inside the room; the drag distance sets the gap. Themes carry this (`ObjectsPosition`/`ObjectsInside`).
- Map Settings no longer has the Colours/Fonts tabs or any look settings.
- Start-room colour isn't drawn anywhere in Recast, so it isn't offered.

## Room properties
- Properties belong to the map (`Settings.RoomProperties`: Dark first, then Underwater, Light source, Dangerous, and the user's own) and are ticked per room in Room Properties. How each is marked travels with the theme, by name.
- The Room properties tab shows a tile per property, named after it. Click one to change its mark. You can add, rename (its rooms follow) or delete (its rooms lose it) properties. Dark can't be renamed or deleted.
- Marks are drawn on top of the room and never change its fill or border: Corner, Edge band (waves/solid/dotted), Pattern (dots/hatch/grid/stars) or Badge (letter, round/square). Corners are chosen with a clickable little-room picker.

## Changed later, in 0.17
- Room properties moved to Map Settings (they belong to the map; themes don't carry them). The theme has an all-marks
  prominence (− / +) instead.
- Object lists: 12 places outside (aligned to the room's edges and middle) and 3 inside along the bottom, with
  grow-to-fit and columns as a Map Settings default and a per-room choice.
- The sample rooms are "Hover over", "Selected Room" and "End Room".

## Labels and notes (4 Dec 2026)
Mockups: boards L1–L5 on the same canvas (L2 chosen). Built in 0.19.
- Two kinds: **labels** (one line of plain text) and **notes** (Markdown). A style is for one kind; the kind is chosen
  by what's added (Add Label, L; Add Note, N), so there's no Markdown tick box. Labels can't be turned into notes or
  back: copy the text across.
- No "based on": each style has its whole look. To make one like another, **Duplicate** it. No Reset either.
- No looks of a label's own: older maps' own looks become styles ("Title 2").
- Styles live in the theme too (Labels and Notes tabs after Map style, a floating toolbar by the clicked style, Map Settings' Styles tab gone). The first
  style of each kind is what new ones take. Built-in themes: Note, Puzzle, To do; Label, Title, Subtitle, Small print.
- Each tab lists its styles with a sample (editable with **Sample text...**), the toolbar beside the chosen one; type
  over a style's name to rename it; a status bar says how many of the map's labels or notes use it, and which style new
  ones take. Notes' styles have heading size and colour, link colour and line colour; no bold or italic (Markdown says).
- Deleting a style in use asks which style its labels move to (done on Apply). The last of a kind can't be deleted.
- Applying a theme matches styles by id, then name; map-only styles stay.

## Still to do
- A map key.
- The Inform export question: when exporting to Inform and the map has custom properties, ask then which to export.
