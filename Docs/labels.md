# Labels

[Back to the guide](index.md)

There are two kinds, each with styles of its own:

- **A label** is one line of plain text: a title, a region's name, a short mark. Press **L** to add one where the
  mouse is, or right-click and choose **Add > Map Label**.
- **A note** is written in Markdown, with headings, lists, tables and links to rooms: a list of treasures, how a puzzle
  goes. Press **N**, or right-click and choose **Add > Note**.

Double-click either to edit it.

## Formatting a note with Markdown

A note's text is Markdown. You don't need to remember the marks: the toolbar puts them in for you.

![The label editor, with a table of treasures and the Add a Link panel open.](images/label-editor.png)

- **B**, **I** and **<>** make the selected words bold, italic or code (**Ctrl+B**, **Ctrl+I**).
- **H** makes a heading, the list buttons make a bulleted or numbered list, and **—** draws a line across.
- **Insert Table** puts in a small table to type over.
- **Add Link...** (**Ctrl+K**) lists the map's rooms or objects. Search, pick one and press **Insert Link**, or click
  a room on the map. Select some words first and they become the link. Click a room link on the map to go to that
  room.

On the map, the table above looks like this:

![The treasure label on the map, with links to the rooms.](images/main-window.png)

If you'd rather type the marks:

- **Headings:** `# Treasures`, `## Above ground`.
- **Bold, italic and code:** `**bold**`, `*italic*`, `` `code` ``.
- **Lists:** `- lamp`, or `1. first`. Put two spaces before a line for a list inside a list.
- **A line across:** `---`.
- **A table:** a row a line, with the cells between `|`s, and `|---|---|` under the first row to make it the heading.
- **A link to a room:** `[[Giant Room]]`, or `[[Giant Room|the giant's room]]` to show other words.
- **A web link:** `[the walkthrough](https://...)`.

Rooms with the same name ("Maze") have their number in the link: `[[Maze#42]]`. Right-click a room and choose **Copy
Room Link** to get its link, then paste it into the label.

A note's text starts at its top left. Older versions of Trizbort show the text as written.

## Styles

A label's or a note's look comes from a **style**: "Title", "Puzzle", whatever the map needs. The **Style** tab shows
the text in each of the map's styles of its kind: click the one you want. Change a style and everything using it
changes with it.

![The label's Style tab: the label shown in each label style.](images/label-style.png)

Styles are part of the map's look, so they're made and changed in **Map Theme**, on its **Notes** and **Labels** tabs
(see [Settings](settings.md#label-and-note-styles)). **Edit Styles in Map Theme...** opens it at this style.

## Size

A label grows as you type, and shrinks back as you delete, but never smaller than you made it. Drag its handles to
resize it yourself.

Labels can be joined to rooms: with nothing selected, drag from one of the label's ports to a room. They appear in
image and PDF exports, but aren't exported to game source. Select, move, copy and delete them as you would rooms.

Older versions of Trizbort ignore labels. Opening a map with labels in them is safe, but saving it there loses the
labels and their joins.

Next: [Automap](automap.md)
