# Raid Fight

You are the raid leader. Five to forty raiders fight a boss on their own judgement, and you select them and give orders while it happens.
Start it with `play.cmd`.

## Controls

| Input | Does |
|---|---|
| Click, drag a box, 1 to 9, F1 to F5 | Select a raider, several, or all / tanks / healers / melee / ranged. Hold Shift to add |
| Right-click | Move there, or attack that enemy |
| Q W E R | Interrupt, defensive, focus target, taunt |
| A S D | Spread, stack at the mouse, burst |
| Space | Pause. Orders still work |
| Wheel, middle-drag | Zoom, turn the camera |
| Enter, Esc after a fight | Pull again, back to raid setup |

## How it is built

- `sim/` is the whole fight: 20 steps a second, no engine code, and the same seed with the same orders always gives the same fight.
- `game/` shows it. It reads the state of a `Fight` and its `Events`, and the only thing it ever sends back is an `Order`.
- `tests/` checks the simulation. `dotnet test tests`

No bought or downloaded art, apart from the free CC0 Quaternius files in `game/art`, of which only the Knight's body movements are used.
Models, armour, spells, arenas, sounds and music are made by code.

| To add | Edit |
|---|---|
| A boss | `sim/Encounters.cs`. Abilities are combinations of pieces (`Zone`, `HitRaid`, `HitTarget`, `Summon`, `Repel`, `MendBoss`). A new kind of mechanic is a new `Piece` |
| Its body | `game/scripts/RiggedEnemyView.cs` (`BossLooks`) for a humanoid, or a class of its own like `GolemView` |
| An arena | An `ArenaTheme` in `game/scripts/Arena.cs`, chosen by the boss's theme id |
| A class, spell or talent | `sim/Classes.cs`, then its armour and weapon in `game/scripts/Looks.cs` |
| How a school of magic looks and sounds | `game/scripts/SpellFx.cs`, `game/scripts/Synth.cs` |
| What raiders say | `sim/Callouts.cs` |

## Useful switches

Run the Godot console exe with `--path game --` followed by any of these:

- `boss=ysolde size=20 seed=3` starts that fight. `auto` lets a stand-in leader give the orders.
- `bench` prints frame times after 13 seconds and quits. `bench=vsync` measures what a player sees.
- `handtest` plays with a simulated mouse and keyboard and checks that every control works.
- `shot=boss boss=gravemaw`, `shot=raid`, `shot=portrait class=reaver moves=1` show the models.
- `sounds=folder` writes every sound to a .wav file.
