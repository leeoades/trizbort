# Glossary for translators

The words Recast uses for its own ideas, what each means here, and the everyday meanings that are wrong in Recast.
It's the same for every language. Each language's own words for them, and its other decisions, are in its style
guide, `lang/style/<code>.md` (German: [`style/de.md`](style/de.md)): settle the words there first, then use them in
every string. Most of the mistakes in the first German pack were these words translated in their everyday sense (see
`agent-docs/translating.md`).

## What the words mean in Recast

| English | In Recast | Not |
| --- | --- | --- |
| room | A place in the game, drawn as a box on the map. It can be a forest or a beach. | A room of a house; space ("room for"). |
| join, connection | The line between two rooms: a way from one place to another. | Joining a club; a network or phone connection. |
| connector, port | The point on a room's edge where a join is fixed. | An electrical plug or socket; a network port. |
| split join | A join drawn as two short stubs, one at each room, each labelled with the other room. | A broken or deleted connection. |
| dangling connection | A join with an end that isn't fixed to a room. | Something hanging. |
| one-way | A join you can only follow one way: drawn with an arrow. | A one-way street sign. |
| label | Text placed on the map (with Markdown). | A sticker, tag or price label. |
| region | A group of rooms with its own colours. | A country's region. |
| area | A part of the map moved somewhere else on the canvas. | Floor area. |
| property (room property) | A tag the user defines (`Locked`, `Treasure`) and marks rooms with. | Real estate; an object's technical setting. |
| object | A thing in the game listed in a room (a lamp, a key). | A programming object. |
| canvas | The area the map is drawn on. | Painter's cloth. |
| outline | The line round a shape. | A document outline. |
| theme | A saved look for maps (colours, fonts, shapes). | A subject or topic. |
| style | A label's saved look. | Fashion. |
| tidy | Rearrange the rooms neatly (a command). | An adjective ("a tidy map"). |
| Automap | The feature that draws the map from a game's transcript. A name: keep it. | |
| mapping | Automap adding rooms and joins as you play. | Assigning one thing to another. |
| tracking only | Automap following where you are without changing the map. | Parcel tracking; paused playback. |
| transcript | The text file of a game session the interpreter writes. | A court or school transcript. |
| move | One command typed in the game (a turn), as in "move 12 of 40". Also moving things on the map: different words. | Moving house. |
| directions | The route from room to room (Project > Directions), or the compass directions of a join. | Instructions. |
| token | The picture on the room you're in. | A security or login token. |
| source (Inform 7 Source...) | Program code for an IF system, made from the map. | A spring; an origin. |
| smart save | Saving the map and its PDF and picture together (a feature name). | |
| characters | Letters in a text-length limit. | People in a story. |
| hatch, dots, waves | Patterns a room property can be drawn with. | A trapdoor; points; sea waves. |
| solid, dotted, dashed | Line styles. | Firm; spotted. |
| clear (Clear colour, Clear text) | A verb: remove it. | Transparent or plain. |
| right, left, up, down | Directions or sides (a key, alignment, resizing). | Correct; increase or decrease. |
| Enter, Delete, Home, Space, Shift | Names of keys: use the name printed on the keys in your language. | The words' meanings. |
| B, I (font buttons) | Bold and italic buttons: keep the letters (or your language's usual ones). | The word "I". |

Keep as written in every language: Recast, Trizbort, Automap, Inform, TADS, ZIL, Adventuron, Hugo, Alan, Quest,
Markdown, PNG, PDF, SVG, JPEG, BMP, GitHub. The tests check this.
