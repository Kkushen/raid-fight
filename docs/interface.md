# How the game looks

The first part is about screens, the last one about everything else that is seen: the hub, items, fights.

## A new screen in ten lines

1. `Measure`, then `Wall`, or the lounge behind it at half its light. Never a picture or a colour of its own as the ground.
2. `Strip` with `NavTab` on top if there is somewhere else to go. A page that has to be read first (a story, an end) has none, and one gold button at its foot.
3. One `Sheet` for what the page is about, on the right if there is a list, in the middle if there is none. The list stands on the left on the bare ground, under a `Section`.
4. Use `Face` or `Illustration` for raiders. Match the exact outfit and fall back to its studio portrait. Spells and talents are `Gem` or `Tile` with their painting, gear is `ItemCard`. Something that has no painting yet gets one (see New pictures) before the screen goes in.
5. A tree of talents is `Tree`, whosever talents they are. What is taken is `Glint`, what can be taken `Brass`, the rest steps back.
6. Headings are `Head`, everything somebody reads is `Say` or `Tell`. A text has at most three lines, then comes the next page.
7. One `Press` with `bMain`. Going back is a key in the `Strip`, or a plain `Press`.
8. Nothing flies in, turns or pulses. A page fades in with `Shown`, and that is all.
9. Stopping a fight to explain something uses the card of the first fight (`DrawCard`): a title, at most three lines, one key, the fight still visible behind it.
10. Take a picture at 2560x1440 and put it beside the roster. If it is clear which one is new, it is not finished.

Every screen and every new part of one follows this page. Look here first, use the helper that is there, and hold the result against a finished screen before it goes in.

## The look

Dark blue-green panels carry the painted portraits and gear. Use old gold for selection and a vermilion brushstroke for the active navigation tab.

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
| `Danger` | `e8442a` | In a fight: this hits or kills now. Nothing else is this red |
| `Hurt` | `d8542c` | Damage, and what a boss does |
| `Foe` | `b5301d` | The health of a boss and of those with him |
| `Stops` | `5aa9ff` | What can be interrupted, and who can do it |

Beside those there are the colours of classes (`ClassColour`), of an item's quality (`QualityColour`) and of the schools of magic. They mark whose or what something is, and are never decoration. A class colour that fills a bar goes through `Dulled`, which takes the glare out of it. As a line or a name it stays as it is.

## Parts

| What | Drawn with | How it looks |
|---|---|---|
| The ground of a page | `Wall` | The local arena in `Interface/Art/island.png` or the mountain pass in `Interface/Art/pass.png`, at full strength on the loot page and dimmed elsewhere |
| A large panel | `Sheet` | The only thing with a gold frame. All four corners cut. One or two on a page |
| Rows, cards, tiles | `Slab` with `Dull` | A plate without a line around it, cut at the upper left and lower right |
| The same when chosen | `Slab` with `Chosen` | Warm, a thin gold line, heavier at the two cut corners, a soft light around it |
| A button | `Press`, `Priced` | Brushed blue-green metal with bronze corners |
| The button that goes on | `Press` with `bMain` | Gold with dark letters. At most one on a page, for what most people came to do |
| A key | `KeyBox` | A light grey cap with `White` letters, `Glint` only while it waits to be pressed. Every action that has a key shows it |
| Tabs of a page | `NavTab` | The open one has a red brushstroke and a gold diamond below |
| A heading | `Section`, `Head` | Gold Jost capitals with a diamond and a thin line below |
| Text | `Say`, `Tell` | Open Sans, at least 11, and 13 or more where it matters |
| A stat, habit or co-leader skill | `StatTile` on sheets, `Symbol` with `StatColour` on gear | Keep the silhouette and tint consistent across creation, recruitment and training. Habits use a separate palette from gear. |
| A spell, call or order | `Tile`, or `Gem` in a diamond | Its painting. A plain drawing only below 24 |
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
- A bar or a name over a fight lies on a `Slant`: dark, and cut at the lower right like every other plate.
- Buttons for calls and orders show their painting, as everywhere else. Their edge is quiet until they are wanted, then it is gold and glows. Colours of their own they have none, the painting has enough.

## New pictures

The four 4 × 4 transparent sheets in `Interface/Art/` cover stats, traits, commands and tides. `IconArt` in `Pictures.cpp` maps each cell to its ability. Other abilities use their silhouettes from `Interface/symbols.txt`. The school colour comes from the paintings made by `unreal/Tools/paint_spells.py`. All use the equipment brush texture. Items are made in `unreal/Tools/items/`. Whatever comes from somewhere else has to be free to pass on and stands in `CREDITS.md`.

## Everything that is not a screen

The figures are Epic's Paragon heroes, and everything else has to look as if it came from the same hands: real materials with wear at the edges and dirt in the corners, muted colours, metal and leather and stone. Fantasy things, made with modern tools.

- **One accent.** Old gold (`Brass`) is the colour of the guild, in the lounge as on the screens. Cold light belongs to the map on the war table. Neon belongs nowhere.
- **Shapes** repeat those of the interface: eight corners, cut edges, a thin gold line let into something dark. Nothing round and soft, no plain boxes.
- **Screens in the lounge** show what the real page shows: the party, their mood and level, the three quests and the shop shelf. `Hall.cpp` repaints the glass when guild data changes. `unreal/Tools/hub/screens.py` supplies the fallback pictures for the level.
- **The guild falcon** is a Blender relief. Run `blender -b --factory-startup -P unreal/Tools/hub/crest.py` to rebuild `unreal/Interface/Hall/falcon.mesh` and the editable `captures/Falcon.blend`. The hall mounts it over the hearth with its existing metal materials.
- **The loot chest** uses the same metals. Run `blender -b --factory-startup -P unreal/Tools/hub/chest.py` to rebuild `unreal/Interface/Hall/strongbox.mesh` and `captures/Strongbox.blend`. The seam lights up while loot is waiting.
- **Hall furniture** is built with `blender -b --factory-startup -P unreal/Tools/hub/furniture.py`. This writes the compass table, counter, lectern and fireside furniture to `unreal/Interface/Hall/` and saves the editable scene in `captures/HallFurniture.blend`. The room keeps its glass, map, upholstery and light sources. Material indices in `metalwork.py` and `Hall.cpp` must stay in the same order.
- **The war table** shows the platform, paving courses and portal from `make_arena.py`. Keep the dimensions in `ArenaChart.cpp` in sync. The banks and pillars are simplified landmarks. The old map is a fallback if the projection materials are missing. Use `-HallOldMap` to benchmark it against the projection.
- **The hall** has an unlit hearth. Its fixed camera uses the room cubemap and shadowless lamps. The room runs at up to 30 FPS, menus at 60 and both at 15 after two quiet seconds. After loading, the camera captures a still of the room and refreshes it when the guild displays or viewport size change. Hover labels and the glow on the miniature portal are drawn over it. An opaque menu skips the 3D room. Combat uses the player's frame limit. Shadows follow Graphics by default. Performance caps Unreal’s shadow group at Medium and Off uses Low, which disables dynamic shadows. Both reduce fog on High and Best.
- **Items and quests** use transparent paintings in `Interface/Gear` and `Interface/Quests`. Quest backgrounds identify the objective type. `Pictures.cpp` applies the portrait brush texture to the background and the item itself, preserving sharp edges and tinting the background by rarity. Older JPEGs in `Interface/Items` use a smooth grey studio wall. See `unreal/Tools/items/README.md`.
- **Spells** have the colour of their school (`AFightDirector::ColourOf`), and paintings of them the same one. An effect is bright where it hits and for as long as it hits, and thin on its way.
- **Areas on the ground** have the pattern that says what to do (`Ground.cpp`). What nobody has to react to leaves no mark.
- **Nothing may look made by a script**: no even rows of the same thing, no flat colour without a surface, no default material. What is not good enough is left out.
- Only free things, and only what may be passed on or fetched by everybody. They stand in `CREDITS.md`.


### Guild fight logs

Guild → Fight logs lists the 12 most recent player fights with per-raider totals and ability breakdowns. The current fight keeps its detailed timeline until the player leaves. Older saves start with an empty archive. Hover the co-leader above the party to see live call counts, strengths, latest call times and voice strain.

### Victory loot

Click a party row to pin its equipment above the drops. Click the row again or Unpin to return to the reward summary. Equip selected and drag-and-drop both award an item. Undo below a drop reverses only that award. Undo last reverses one award, including after Auto-assign.

### Arena rendering

The combat camera uses the sky cubemap on the lake with screen-space reflections, dynamic global illumination and screen-space ambient occlusion off. On load, the director trims distant scenery, small instanced plants and background shadows. Height fog and boss phase lighting remain active. Keep gameplay actors and ground warnings out of the scenery pass.
