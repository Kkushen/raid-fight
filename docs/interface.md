# How the interface looks

Every screen and every new part of one follows this page. Look here first, use the helper that is there, and hold the result against a finished screen before it goes in.

**In one sentence:** calm dark grey, old gold for what is chosen or matters, painted pictures, clear capitals. A little past, a little future.

## Colours

All in `Paints` in `unreal/Source/Raid/Public/PaintedHud.h`. No other colours in a screen, except those below that come from the rules.

| Name | Colour | For |
|---|---|---|
| `Night`, `Plate` | `141517`, `27282b` | The ground, and what lies on it. Grey without any blue |
| `White` | `e9e6df` | Text, a little warm. Pure white only for what is chosen or under the mouse |
| `Grey` | `b0aeaa` | What is less important. Never darker, or it can't be read |
| `Hair` | white, faint | Thin lines, empty tracks, diamonds that are not filled |
| `Brass`, `Bronze` | `d0ad70`, `8f7850` | Gold lines and their quiet version |
| `Glint` | `f2ddb0` | What waits for the player, and what is lit |
| `Better`, `Worse` | `79c98a`, `ec7c62` | More and less, can and can't |
| `OnGold` | `211d15` | Letters on a gold button |

Beside those there are the colours of classes (`ClassColour`), of an item's quality (`QualityColour`) and of the schools of magic. They mark whose or what something is, and are never decoration.

## Parts

| What | Drawn with | How it looks |
|---|---|---|
| The ground of a page | `Wall` | Dark grey, a little lighter in the middle |
| A large panel | `Sheet` | The only thing with a gold frame. All four corners cut. One or two on a page |
| Rows, cards, tiles | `Slab` with `Dull` | A plate without a line around it, cut at the upper left and lower right |
| The same when chosen | `Slab` with `Chosen` | Warm, a thin gold line, heavier at the two cut corners, a soft light around it |
| A button | `Press`, `Priced` | Grey steel, bronze at the two cut corners |
| The button that goes on | `Press` with `bMain` | Gold with dark letters. At most one on a page, for what most people came to do |
| A key | `KeyBox` | A light grey cap with `White` letters, `Glint` only while it waits to be pressed. Every action that has a key shows it |
| Tabs of a page | `NavTab` | The open one has gold light from below and a bright line |
| A heading | `Section`, `Head` | Jost in capitals with a thin line below |
| Text | `Say`, `Tell` | Open Sans, at least 11, and 13 or more where it matters |
| A stat, spell, habit, call or order | `Tile`, or `Gem` in a diamond | Its painting. A plain drawing only below 24 |
| Somebody | `Face`, `Painting` | Their face, not the sign of their class |
| An item | `Treasure` in a `Hollow` | Its whole picture, with a line in the colour of its quality below and only a breath of that light above the line. `CardHigh` says how high a card has to be |
| A value | `Thin` | A thin light bar on a dark grey track |
| How well somebody does something | `Pieces` | Twenty small pieces in the colour of the class |
| What a thing means | `Tip` | Under the mouse, beside what it is about and never over it |
| What an item gives | `ItemTip` | Each of its stats and what that means, wherever an item is shown |
| What somebody wears | `Inspect` | While the mouse is on a raider and there is loot to hand out. The slot of the picked item is marked |

The health of a boss and Bloodlust have a frame of their own. Nothing else has.

## Rules

- **Gold means something.** Chosen, waiting for the player, or the frame of a page. If everything is gold, nothing is.
- **Diamonds** are for people, talents and the main orders. **Cut rectangles** are for everything else. Nothing is round, except the heads of bosses on the war table.
- No explanations on the screen. A name, a number, a picture, and a `Tip` for the rest.
- Everything can be done with the keyboard, and with the mouse as well.
- Buttons that finish a page stand at its foot, the small ones over a fight are cut like all others.
- A name that is too long gets a second line, a text gets dots and its `Tip` says the rest. Never smaller letters than 11 for that.
- Guild pages are made for 16:9. A narrower window shows them smaller as a whole (`Measure`), a wider one has room at the sides.
- Numbers that change stand at the right edge, so that they don't jump.
- Light is still. Something moves or glows only to say that it has just happened or that it waits.
- Over a fight there are no large plates. What is behind matters more.

## New pictures

Spells, talents, stats, habits, calls and orders are painted from the drawings in `unreal/Interface/symbols.txt` by `unreal/Tools/paint_spells.py`. Items are made in `unreal/Tools/items/`. Whatever comes from somewhere else has to be free to pass on and stands in `CREDITS.md`.
