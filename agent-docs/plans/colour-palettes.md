# Colours: a palette for each map (plan, 9 Dec 2026)

> Lee, 9 Dec 2026: "A map will typically contain a set of related colours in a palette, with the option to add to
> the palette, so for ease of use I think we should offer a bunch of them." Today, colouring several things the same
> means finding the colour again, or copying its hex code.

Not built yet. This is the design to agree before building. Questions for Lee are at the end.

The pictures are mockups, not the app: they're drawn from [`palette-mockups.html`](images/colour-palettes/palette-mockups.html)
by `images/colour-palettes/shoot.py` (Playwright), so they can be changed and drawn again.

## What we have now

- **`ColorPickerButton`** is used about 34 times, in Map Theme, Map Settings, Room Properties (one room and several),
  Join, Background and App Settings. Its flyout has:
  - Default/Transparent;
  - 20 fixed named colours (Black ... Tan);
  - a hex box;
  - **More** (Avalonia's `ColorView` spectrum);
  - OK / Cancel.
- **What's coloured on a map:**
  - the theme's colours (canvas, grid, border, lines, selected, hover, start and end);
  - the regions (fill and text);
  - a room's own fill, second fill, border and text;
  - a join's colour;
  - label and note styles (text, outline, fill, rule);
  - backgrounds (fill and border);
  - room property marks.
- **Nothing remembers a colour you picked**, so there's no "the blue I used for water" to pick again.

## What other apps do

- **Office (Word, PowerPoint, Excel):**
  - A document theme has 12 colour slots: 2 dark, 2 light and 6 accents are shown in every colour picker, plus 2
    for hyperlinks. Below them is a grid of lighter and darker shades of each.
  - Choosing a theme colour records the **slot**, not the colour, so changing the theme recolours everything that
    used it.
  - Then come Standard Colours, **Recent Colours** and More Colours.
- **Figma:**
  - The picker switches between **document colours** (the colours already used in the file) and saved **colour
    styles/variables** from libraries.
  - A style is named, and changing it updates everything that uses it.
- **Webflow:** swatches became **colour variables**. Changing a variable updates it everywhere it's used.
- **Cartography (ColorBrewer, Cynthia Brewer, Penn State):**
  - Palettes are chosen by the data: **qualitative** for categories (our regions and properties), sequential for
    ordered values, and diverging.
  - Qualitative sets include Set1, Set2, Set3, Pastel1, Pastel2, Dark2, Paired and Accent, with 8–12 colours each.
  - Colour-blind-safe qualitative sets are rare: only a 4-colour one passes ColorBrewer's own check.
- **Colour-blind-safe sets:**
  - **Okabe–Ito**: 8 colours, the most widely recommended. `#E69F00` orange, `#56B4E9` sky blue, `#009E73` bluish
    green, `#F0E442` yellow, `#0072B2` blue, `#D55E00` vermilion, `#CC79A7` reddish purple, `#000000` black.
  - **Paul Tol's** sets (SRON). His "light" set is meant for fills behind black text; his dark colours for text on
    white.
  - Never let colour alone carry the meaning. Recast's properties already have marks as well as colours, and the map
    key names them.

Sources:
- [Office theme colours (Microsoft)](https://msdn.microsoft.com/library/cc964302(v=office.12))
- [Figma colour styles and variables](https://help.figma.com/hc/en-us/articles/15343107263511)
- [Webflow variables](https://help.webflow.com/lesson/variables)
- [ColorBrewer](https://www.wikipedia.com/wiki/ColorBrewer)
- [Okabe–Ito hex codes](https://conceptviz.app/es/blog/okabe-ito-palette-hex-codes-complete-reference)
- [Paul Tol](https://personal.sron.nl/~pault/)

## The idea

Three things, in the order they'd be built:

1. **The picker remembers.** It gets a row **In this map** (every colour the map already uses) and a row **Recent**
   (the last 10 you picked, in any map). Nothing to set up, and no change to the file. This alone fixes "find the
   colour again".
2. **A palette for each map.**
   - The map keeps a small set of named colours ("Water", "Forest", "Danger", ...).
   - It's shown first in every colour picker, with **+ Add to palette** to keep the colour you're on.
   - A new map starts from one of a **bunch of ready-made palettes**, and you can switch or edit it at any time.
   - A theme carries a palette too, so applying the Parchment theme gives you inks that suit parchment.
3. **Linked colours (later).**
   - A room, region or style can use "Water" itself, not a copy of its hex. Change Water in the palette and
     everything using it changes, as Office's theme slots and Figma's variables do.
   - It's powerful but touches every colour in the file. It's worth doing once 1 and 2 are in use and we know how
     palettes get used.

### The colour picker, redesigned

Top to bottom, the flyout would show:

| Section | What it is |
|---|---|
| **Palette · Sea and shore** (the map's palette's name) | Its colours, each with its name beside it, in three columns (tooltip: the hex). **+ Add** keeps the colour being chosen, asking for a name (suggested from the nearest named colour). **Edit...** opens Map Settings > Palette. Right-click a colour: Rename, Change colour, Lighter and darker, Remove from palette. |
| **In this map** | Every distinct colour the map uses (theme, regions, rooms, joins, labels, backgrounds, marks), most used first, up to two rows. |
| **Recent** | The last 10 picked, anywhere. Kept in app settings. |
| **Standard** | Today's 20 named colours, unchanged. |
| hex box, **More**, OK / Cancel | Unchanged. |

![The colour picker: the map's palette with names, then In this map, Recent and Standard.](images/colour-palettes/palette-picker.png)

**+ Add** opens a small panel in the flyout, so there's no second window. Right-clicking a palette colour gives a
short menu:

![Adding the colour you're on to the palette, with a suggested name.](images/colour-palettes/palette-add.png) ![Right-clicking a palette colour.](images/colour-palettes/palette-swatch-menu.png)

Each swatch row could also offer lighter and darker shades on hover, or a row of them under the palette, as Office
does: a palette colour at 80/60/40% lighter and 25/50% darker. That's useful for a region's fill and its text, or a
background behind rooms of the same colour. *Question 3.*

![Shades: each palette colour lighter and darker, Office style.](images/colour-palettes/palette-shades.png)

### The map's palette

- **Where it lives:** Map Settings gets a **Palette** page:
  - the palette's name;
  - its colours as named swatches (rename, recolour, reorder by dragging, delete);
  - **Start from...**, listing the ready-made palettes, each shown as a strip of its colours;
  - **Save as my palette** (kept for every map, like My themes) and **Import / Export** (a small `.trizbort-palette`
    JSON file).

  ![Map Settings > Palette: the palette's name, its colours (named, with their hex codes, dragged into order), Start from..., and Save, Import and Export.](images/colour-palettes/palette-settings.png)

  **Start from...** lists the palettes, each as a strip of its colours, with a sample map in them:

  ![Start from a palette: My palettes, For kinds of game, Well known; a sample of the shore in Sea and shore.](images/colour-palettes/palette-gallery.png)
- **In the file:** written with the map settings:

  ```xml
  <palette name="Sea and shore">
    <colour name="Water" value="#3B7EA1" />
    ...
  </palette>
  ```

  Older versions skip it.
- **In themes:** `MapTheme.Palette` (optional). Applying a theme **adds** its colours that the map's palette doesn't
  have (matched by name), as label styles are merged now. It never removes the map's own colours.
- **A new map:** it gets the palette of the default theme (Classic's), so its pickers aren't empty.

### Ready-made palettes ("a bunch of them")

There would be about a dozen, each of 6–10 named colours, in two kinds:

**Well-known sets** (good for regions and properties, as they're designed to be told apart):

| Palette | Colours | Good for |
|---|---|---|
| **Colour-blind safe** (Okabe–Ito) | orange `#E69F00`, sky blue `#56B4E9`, bluish green `#009E73`, yellow `#F0E442`, blue `#0072B2`, vermilion `#D55E00`, reddish purple `#CC79A7`, black `#000000` | Anyone sharing maps: everyone can tell them apart |
| **Pastel** (ColorBrewer Pastel1) | `#FBB4AE` `#B3CDE3` `#CCEBC5` `#DECBE4` `#FED9A6` `#FFFFCC` `#E5D8BD` `#FDDAEC` `#F2F2F2` | Room and region fills with dark text |
| **Soft** (ColorBrewer Set2) | `#66C2A5` `#FC8D62` `#8DA0CB` `#E78AC3` `#A6D854` `#FFD92F` `#E5C494` `#B3B3B3` | Regions, backgrounds |
| **Strong** (ColorBrewer Dark2) | `#1B9E77` `#D95F02` `#7570B3` `#E7298A` `#66A61E` `#E6AB02` `#A6761D` `#666666` | Text, joins, marks on a light map |
| **Light** (Paul Tol "light") | `#77AADD` `#99DDFF` `#44BB99` `#BBCC33` `#AAAA00` `#EEDD88` `#EE8866` `#FFAABB` `#DDDDDD` | Fills behind black text, colour-blind safe |

The ColorBrewer and Tol values are from their published sets. Check each against the source before shipping.
ColorBrewer is Apache 2.0, so the app's third-party notices would credit it.

**Palettes for kinds of game** (our own: names that mean something on an interactive fiction map; the values are a
first try, to be tuned by eye on the Classic, Parchment and Dark themes):

| Palette | Named colours |
|---|---|
| **Dungeon** | Stone `#8A8D91`, Dark stone `#4A4E54`, Torchlight `#E8A33D`, Moss `#5E7F3A`, Water `#3B7EA1`, Blood `#9E2A2B`, Gold `#C9A227`, Bone `#E8DFC8` |
| **Forest** | Pine `#2F5D3A`, Leaf `#7FB069`, Bark `#6B4F3A`, Path `#C8B08A`, Stream `#5B9BC8`, Berry `#8E3B5F`, Sunlight `#F2D16B`, Mist `#D9E2DC` |
| **Sea and shore** | Deep water `#1F4E79`, Shallows `#6FB7D6`, Sand `#E8D5A6`, Rock `#7D7A73`, Seaweed `#4F7A4A`, Coral `#E07A5F`, Foam `#F4F7F6`, Driftwood `#9C8466` |
| **Castle** | Granite `#6E6E73`, Banner red `#A4262C`, Royal blue `#2B4C8C`, Gold leaf `#C8A13B`, Tapestry green `#3D6B4F`, Oak `#7A5534`, Candle `#F3E3B5`, Dungeon `#3A3A40` |
| **Town** | Brick `#B5523B`, Slate `#5A6470`, Plaster `#EFE6D4`, Garden `#6FA05A`, Market `#E3A33A`, Canal `#4F8FB0`, Timber `#7B5B3E`, Lamp `#F5D76E` |
| **Space station** | Hull `#9AA5B1`, Panel `#3E4A59`, Warning `#F2A900`, Alarm `#D7263D`, Coolant `#2EC4B6`, Console `#7BD389`, Void `#14161F`, Light `#E8F1F8` |
| **Haunted house** | Shadow `#2E2A33`, Dust `#A89F91`, Candle `#E9C46A`, Blood `#7F1D1D`, Ghost `#D8E2E9`, Rot `#5B6B3A`, Velvet `#5B2A4E`, Moonlight `#9DB4C0` |
| **Parchment inks** | Sepia `#704214`, Iron gall `#2F2A25`, Ochre `#C08A2E`, Verdigris `#4F8A73`, Madder `#A63D2F`, Indigo `#2E4A7D`, Faded `#B8A88A`, Vellum `#F3E9D2` |

The built-in themes would carry one each: Classic the Colour-blind safe set, Parchment the Parchment inks, Dark a
muted set made for dark backgrounds (to design), High contrast the Strong set, and Sketch the Pastel set.

### Linked colours (stage 3, outline only)

- **How it works:** a colour can be a palette reference: `palette:Water` beside its resolved hex in the file
  (`fillColor="#3B7EA1" fillPalette="Water"`).
  - Older versions read the hex and ignore the reference.
  - Recast draws the palette's current Water.
  - Recolouring Water in the palette recolours everything that refers to it, as one undo step.
- **In the picker:** choosing a palette swatch makes a reference. A swatch from any other row, or a hex, makes a
  plain colour. A small link mark on the button shows which it is, with **Unlink** to keep the colour but drop the
  reference.
- **Deleting a palette colour** asks whether to keep the colours where they're used (unlinked) or replace them with
  another.
- **The cost:** every coloured property (about 30) gains a reference alongside it, along with its saving, loading,
  copying and undo. That's the reason to do it last.

![A linked colour: the fill button shows Shallows with a link mark; the picker offers Unlink.](images/colour-palettes/palette-linked.png)

![Removing a palette colour that rooms use: keep their colour, or use another palette colour.](images/colour-palettes/palette-remove.png)

## Stages and size

1. **In this map + Recent** in `ColorPickerButton`:
   - a `MapColours.Used(Project)` in Core, and recent colours in `ApplicationSettings`;
   - tests and a guide picture.
   - Small, with no file change.
2. **Map palette:**
   - `MapPalette` in Core (name, named colours), saved with the map settings and the theme;
   - the ready-made palettes as embedded JSON (names worded through the language packs: `palette.dungeon.water`, ...);
   - the Map Settings > Palette page and the picker's palette row with **+**;
   - "my palettes" in the app's folder, and import/export.
   - Medium.
3. **Linked colours** as above. Large.
4. **Extras**, any time:
   - an eyedropper (pick a colour off the map);
   - copy and paste between colour buttons (right-click);
   - a warning when text and fill are too close in contrast (WCAG's 4.5:1), with **Fix** to darken or lighten the
     text.

## Questions for Lee

1. Stage 1 first (picker remembers), or go straight to the palette?
2. Should a palette belong to the **map** (as here), or should there be one palette for all your maps as well?
3. Shades: show lighter and darker versions of each palette colour (Office style), or keep the picker short?
4. Which ready-made palettes do you want? Are the game ones (Dungeon, Forest, Sea and shore, Castle, Town, Space
   station, Haunted house, Parchment inks) the right kinds?
5. Linked colours: worth the size, or are named swatches enough?
