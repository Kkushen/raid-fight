# Guide for whoever works on the code

Read this first, whether you are a person or a language model. What the game is and how it is played is in [README.md](README.md).
Before you draw anything on a screen, read [docs/interface.md](docs/interface.md): every part of the interface follows it.

## The idea in one minute

The player leads a raid and does not play a hero. Raiders fight a boss on their own judgement, with good and bad habits, and the player gives orders and calls.
Between fights there is a guild: raiders, gear, levels, quests, a shop, a rival guild.

All rules are C# without any engine code. Unreal 5.9 only shows what the rules say and passes orders back.

```
sim/  (C#, all rules)  ->  bridge/  (the same as C functions)  ->  unreal/  (C++, screen, sound, input)
```

## Where things are

| Folder | What is in it |
|---|---|
| `sim/Fight/` | One fight. `Fight.cs` holds the state and the step, `Raiders.cs` how raiders think, `Paths.cs` their way around rocks and fire, `Combat.cs` damage and healing, `Hazards.cs` danger on the ground, `Orders.cs`, `Calls.cs` and `Commands.cs` what the player says, `Encounter.cs` the pieces a boss is made of |
| `sim/Bosses/` | One file per boss. `Stages.cs` is the order in which they are met, `Encounters.cs` the lists made from it, `BossMoves.cs` moves that several bosses share |
| `sim/Classes/` | One file per class. `Classes.cs` is the list, `Spells.cs`, `Talents.cs` and `Skills.cs` the pieces |
| `sim/Guild/` | What lasts between fights. `Guild.cs` people and saving, `Results.cs` what a fight leaves behind, `Town.cs` levels, quests and shop, `Items.cs` loot, `Prices.cs` every number of the economy, `World.cs` the pool of raiders and the rival, `Manager.cs` how the rival plays |
| `bridge/` | The C functions, `rf_...`, and the headers Unreal reads: `RaidRules.h` (fight), `GuildRules.h` (guild), `PracticeRules.h` (training yard) |
| `tests/` | xunit tests. They also check that the numbers in `bridge/` and `unreal/` match those in `sim/` |
| `tools/` | Scripts for building, and `balance/`, which prints what every class does against dummies |
| `unreal/Source/Raid/` | The game in C++. `Rules.cpp` loads the rules, `LoungeGame.cpp`, `GuildScreens.cpp` and `GuildPage.cpp` are the guild's room, `RaidGame.cpp` starts a fight, `FightDirector.cpp` shows it, `Looks.cpp` and `BossLooks.cpp` say who looks like what, `RaidCommander.cpp` is the player's input, `FightHud.cpp` the fight screen, `PaintedHud.cpp` what every screen is drawn with |
| `unreal/Source/RaidLoading/` | The loading screen |
| `unreal/Interface/` | Fonts, pictures of items and spells, `symbols.txt` with the drawn symbols. Plain files, read while the game runs |
| `unreal/Content/Raid/` | Levels and materials. Made by the scripts in `unreal/Tools/`, so change the script and not the file |
| `unreal/Tools/` | Python scripts that build levels, materials, symbols and pictures. Each says at the top how to run it |

## Build, test, run

| To | Do |
|---|---|
| Check the rules, on any system with .NET 8 | `dotnet test tests -c Release` (about a minute) |
| Run some of the tests | `dotnet test tests -c Release --filter FiveBossTests` |
| See what the classes do | `tools\balance.cmd`, or `tools\balance.cmd ranger` for one with its talents |
| Put changed rules into Unreal | `tools\rules.cmd` |
| Put changed code, rules or interface into the packed game (2 minutes) | Commit, then `tools\update.cmd`, after `tools\rules.cmd` if the rules changed |
| Pack everything (26 minutes, only when levels, materials, models or the plugins in `RaidFight.uproject` change. Without it the packed game does not start after a change of plugins) | `tools\pack.cmd` |
| Play | `play.cmd`. It opens the packed game and says so if that is missing or older than the last commit |

The `.cmd` files need Windows and expect Unreal 5.9 in `D:\UE_5.9`. The figures are Epic's free Paragon packs, which may not be passed on and are not in here. `unreal/Tools/make_arena.py` names them.

## Rules to keep

- **The same seed and the same orders give the same fight.** 20 steps a second, and all chance comes from the fight's own random numbers. No clock and no engine in `sim/`.
- **Saves must keep loading.** A guild is saved as JSON (`Guild.Save`). Never change the id of a class, boss, spell, talent or raider. Properties can be added, and what is gone is skipped when loading.
- **Ids are not names.** Some bosses were renamed and kept their id: `ashka` is Grenna, `ordane` Aldith, `morvane` Torrick, `ysolde` Hedda, `gravemaw` Barrow, `voltharax` Skerry. Always look things up by id.
- **Three places have to agree** when the bridge changes: the C# struct in `bridge/`, the C header beside it and `Rules.h`/`Rules.cpp` in Unreal. `BridgeTests` compares them.
- **In a file of a class or boss, put what `Class` or `Boss` uses above it.** C# fills in fields from top to bottom, and anything further down is still empty. Methods can be anywhere.
- Warnings count as errors in `sim/` and `bridge/`.
- Comments are short, in plain English, and say why.

## How to add a boss

1. Write `sim/Bosses/<Name>.cs`. Copy one that is close, such as `Ashka.cs` for five raiders or `Morvane.cs` for a raid. `Boss` has everything: health, abilities, story, briefing, phases, how hard it is for each size (`Tuning`) and what it carries (`Drops`).
2. Abilities are made of pieces: `Zone`, `HitRaid`, `HitTarget`, `Summon`, `Repel`, `MendBoss` and more in `Encounter.cs`. A new kind of mechanic is a new `Piece`.
3. Put it into a stage in `sim/Bosses/Stages.cs`. All lists follow from that.
4. Give the boss, and everybody who comes along, a row in `unreal/Source/Raid/Private/BossLooks.cpp`: figure, size, colour, helpers. The war table takes its list from the rules.
5. Pictures: `boss/<id>` in `unreal/Tools/make_symbols.py`, the items in `unreal/Tools/items/gear.py`.
6. If a spell of theirs should look special, `Moves.cpp` has the movement and `SpellArt.cpp` the light. Without that it gets what its school of magic looks like.
7. `dotnet test tests -c Release`. `LooksTests` says which parts are missing, `StageTests` whether the boss is beatable at its stage and not before.

## How to add a class

1. Write `sim/Classes/<Name>.cs`: the kit in order of preference, six rows of talents, what they wear (`Main`) and how much crit and haste are worth to them (`Taste`, `LootTests` measures it).
2. Add it to `All` in `Classes.cs`, at the end.
3. In `unreal/Source/Raid/Private`: hero and outfits in `Looks.cpp`, the movement for each spell in `Moves.cpp`, the light of each spell in `SpellArt.cpp`, its colour in `ClassColour` in `PaintedHud.cpp`.
4. Pictures: a symbol for the class and for each spell in `unreal/Tools/make_symbols.py`, painted spells with `unreal/Tools/paint_spells.py`.
5. `dotnet test tests -c Release`. `LooksTests` says which parts are missing, `TalentTests` checks that every spell and talent does something, `ClassTests` is the place for what is special about this one. `tools\balance.cmd` compares it with the others.

## How to add an item

Items are rolled, not written one by one. A boss's `Drops` holds the names: five weapons (shield, two-hander, blades, bow, staff), three upper and three lower pieces (plate, leather, cloth), two rings, two trinkets.
`sim/Guild/Items.cs` decides level, stats and how many drop. For the picture add the name to `SETS` in `unreal/Tools/items/gear.py`, see the README there. Without a picture the game draws a symbol.

## Where to change other things

| What | Where |
|---|---|
| Prices, rewards, experience | `sim/Guild/Prices.cs`. `dotnet test tests --filter AnEveningOfFights --logger "console;verbosity=detailed"` plays 40 fights and prints level, gear and gold |
| Quests, traits, co-leaders | `Quests.cs`, `Traits.cs`, `Leaders.cs` in `sim/Guild/` |
| The raider the player makes | `sim/Guild/Own.cs` |
| The three halls, how many raiders fit in, how big a raid is | `sim/Guild/Halls.cs` |
| How habits turn into seconds | `sim/Fight/Habits.cs` |
| What raiders say | `sim/Fight/Callouts.cs` |

## Looking at the game from the command line

`play.cmd /Game/Raid/Arena` followed by any of these. `HandPlayer.h`, `MeasuredGame.h`, `RaidGame.h`, `LookGame.h` and `PracticeGame.h` explain them.

- `-FightBoss=ashka -FightSize=5 -FightSeed=7` starts that fight, `-FightDifficulty=1` on heroic, `-FightAt=20` twenty seconds in, `-FightLead` with a script that gives the orders.
- `-FightShot=file.png -FightWait=4` takes a picture after four seconds, `-FightFilm=8 -FightEvery=0.2` takes eight.
- `-FightBench=20` measures frame times for twenty seconds, `-RaidClock` every wait.
- `-FightTry="3:F1;4:To@960/500;4.1:LeftMouseButton"` presses keys at those seconds.
- `-Guild=file` uses another save, so that the player's own stays as it is.
