# Guide for whoever works on the code

Read this first, whether you are a person or a language model. What the game is and how it is played is in [README.md](README.md).
Before you draw or model anything that is seen, read [docs/interface.md](docs/interface.md): every part of the interface follows it, and its last part is about the rest of the game.

## The idea in one minute

The player leads a raid and does not play a hero. Raiders fight a boss on their own judgement, with good and bad habits, and the player gives orders and calls.
Between fights there is a guild: raiders, gear, levels, quests, a shop, a rival guild.

The story: twenty heroes beat every monster in the land and did not come back from the last ride. There is one more, with twenty seats. Until then the recruits train on copies of the bosses the twenty beat, and an AI, the Machine, leads the rival guild and wants the seats too. What is behind it, and how it ends, is at the top of `sim/Guild/Story.cs`. New texts have to fit that.

All rules are C# without any engine code. Unreal 5.9 only shows what the rules say and passes orders back.

```
sim/  (C#, all rules)  ->  bridge/  (the same as C functions)  ->  unreal/  (C++, screen, sound, input)
```

## Where things are

| Folder | What is in it |
|---|---|
| `sim/Fight/` | One fight. `Fight.cs` holds the state and the step, `Raiders.cs` how raiders think, `Paths.cs` their way around rocks and fire, `Combat.cs` damage and healing, `Hazards.cs` danger on the ground, `Orders.cs`, `Calls.cs` and `Commands.cs` what the player says, `Encounter.cs` the pieces a boss is made of, `Log.cs` every hit, heal and cast, line by line |
| `sim/Bosses/` | One file per boss. `Stages.cs` is the order in which they are met, `Encounters.cs` the lists made from it, `BossMoves.cs` moves that several bosses share |
| `sim/Classes/` | One file per class. `Classes.cs` is the list, `Spells.cs`, `Talents.cs` and `Skills.cs` the pieces |
| `sim/Guild/` | What lasts between fights. `Guild.cs` people and saving, `Results.cs` what a fight leaves behind, `Town.cs` levels, quests and shop, `Items.cs` loot, `Prices.cs` every number of the economy, `World.cs` the pool of raiders and the rival, `Manager.cs` how the rival plays, `Machine.cs` what its leader says, `Story.cs` the story that is told in the news |
| `bridge/` | The C functions, `rf_...`, and the headers Unreal reads: `RaidRules.h` (fight), `GuildRules.h` (guild), `PracticeRules.h` (training yard) |
| `tests/` | xunit tests. They also check that the numbers in `bridge/` and `unreal/` match those in `sim/` |
| `tools/` | Scripts for building, `balance/`, which prints what every class does against dummies, and `playtest/`, which plays fights and guilds by the thousand |
| `unreal/Source/Raid/` | The game in C++. `Rules.cpp` loads the rules, `LoungeGame.cpp`, `GuildScreens.cpp`, `GuildPage.cpp` and `ManagerPage.cpp` are the guild's room, `Intro.cpp` what a new guild sees first, `RaidGame.cpp` starts a fight, `FightDirector.cpp` shows it, `Looks.cpp` and `BossLooks.cpp` say who looks like what, `RaidCommander.cpp` is the player's input, `FightHud.cpp` the fight screen, `FightLog.cpp` which ability did how much and the page after a fight, `PaintedHud.cpp` what every screen is drawn with |
| `unreal/Source/RaidLoading/` | The loading screen |
| `unreal/Interface/` | Fonts, pictures of items and spells, music (`Music/combat.ogg` plays during a fight), `symbols.txt` with the drawn symbols. Plain files, read while the game runs |
| `unreal/Content/Raid/` | Levels and materials. Made by the scripts in `unreal/Tools/`, so change the script and not the file |
| `unreal/Tools/` | Python scripts that build levels, materials, symbols and pictures. Each says at the top how to run it |

## Build, test, run

| To | Do |
|---|---|
| Check the rules, on any system with .NET 8 | `dotnet test tests -c Release` (about a minute) |
| Run some of the tests | `dotnet test tests -c Release --filter FiveBossTests` |
| See what the classes do | `tools\balance.cmd`, or `tools\balance.cmd ranger` for one with its talents |
| Play whole guilds and thousands of fights by script | `dotnet run --project tools/playtest -c Release -- careers`, or `factors`, `classes`, `talents`, `reflexes`, `leaders`, `heroic`. Each takes about a minute |
| Put changed rules into Unreal | `tools\rules.cmd` |
| Put changed code, rules or interface into the packed game (2 minutes) | Commit, then `tools\update.cmd`, after `tools\rules.cmd` if the rules changed |
| Pack everything (26 minutes, only when levels, materials, models or the plugins in `RaidFight.uproject` change. Without it the packed game does not start after a change of plugins) | `tools\pack.cmd` |
| Make the zip for friends, who need nothing else to play | `tools\friends.cmd`, right after `tools\pack.cmd`. It ends up in `unreal/PackedFriends` |
| Play | `play.cmd`. It opens the packed game and says so if that is missing or older than the last commit |
| Try a raid boss without playing up to it | `test.cmd`, or `test.cmd hedda` (`new` behind it starts over). A guild of its own that is as strong as the boss is made for, or one with 20 raiders. The player's guild and settings stay as they are. After changes to classes, items or bosses make the guilds again: `dotnet run --project tools/playtest -c Release -- testguild` |

## What is not in the repository

`sim/`, `bridge/`, `tests/`, `tools/balance/` and `tools/playtest/` are complete: with .NET 8 all rules can be read, changed and tested on any system. To build and see the game takes a Windows PC with Unreal 5.9 (the scripts expect it in `D:\UE_5.9`), .NET 8, the Visual Studio C++ tools, and these, which git ignores:

| Under `unreal/` | What it is | Where it comes from |
|---|---|---|
| `Content/Paragon*` | The figures, their animations and effects, and pieces of the levels | Epic's free "Paragon" packs on Fab: one for each hero named in `Looks.cpp`, "Minions", and "Agora and Monolith Environment" (`ParagonProps`). Then run `Tools/fix_swarm.py` once, for the insects of "Morigesh" |
| `Content/Free_Magic`, `Free_Spells` | Effects around figures and on the ground: auras, rock spikes, sparkles | Free packs on Fab with these names. `SpellArt.cpp` names the ones in use, and they take the colour of the spell |
| `Content/NiagaraExamples` | The fire and the logs in the lounge | Epic's free "Niagara Examples" on Fab. `LoungeGame.cpp` lights them while the game runs. Without them the flames of the level burn |
| `Content/SampleMap`, `Lighting`, `KiteDemo` | The level the arena is made from, its sky, rocks and water | Epic's free content too. `SampleMap` comes with the environment pack |
| `Content/Raid/Arena.umap` | The arena | `Tools/make_arena.py` builds it from `SampleMap` |
| `Content/PolyHaven` | Furniture and surfaces of the lounge (CC0) | From the main folder: `python unreal/Tools/get_furniture.py fetch/polyhaven`, then `Tools/thin_furniture.py` in Blender, then `Tools/import_furniture.py` in the editor |
| `ThirdParty/RaidRules` | The rules as a library, `RaidRules.dll` | `tools\rules.cmd` |
| `Packed` | The finished game | `tools\pack.cmd` |
| `Saved` | The player's guilds and settings: `Guild.json` is their first game, `Guild 2.json` the next. Never delete it | The game writes it |

Epic's content may be used in an Unreal game but not passed on as files. This repository is public, so nothing of it may be committed, and no level that contains it.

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
   `Briefing` is one line for each ability: who it hits, how, when, and what it leaves behind, in numbers where they help. It never says what to call or order, the player draws that conclusion. Tags such as Cast or Heal come from the ability itself (`Preview.cs`).
2. Abilities are made of pieces: `Zone`, `HitRaid`, `HitTarget`, `Summon`, `Repel`, `MendBoss` and more in `Encounter.cs`. A new kind of mechanic is a new `Piece`.
   One of the `Phases` has `Turns`: from there on the fight is different for good, without a pause. Best is something that changes the place, see `sim/Bosses/Turns.cs`: ground that is lost (`CloseIn`), something that strikes again and again (`Weather`), or a mechanic that is no longer the same.
3. Put it into a stage in `sim/Bosses/Stages.cs`. All lists follow from that.
4. Give the boss, and everybody who comes along, a row in `unreal/Source/Raid/Private/BossLooks.cpp`: figure, size, colour, helpers. Only for an exception: a row in `BossTurn`, for other light once the fight turns. The change of mechanic is what makes a stage. The war table takes its list from the rules.
5. Pictures: `boss/<id>` in `unreal/Tools/make_symbols.py`, the items in `unreal/Tools/items/bosses/<id>.py`, see the README there.
6. If a spell of theirs should look special, `Moves.cpp` has the movement and `SpellArt.cpp` the light and what flies (`unreal/Tools/spells/missiles.py` models those things in Blender). Without that it gets what its school of magic looks like.
7. `dotnet test tests -c Release`. `LooksTests` says which parts are missing, `StageTests` whether the boss is beatable at its stage and not before.

## How to add a class

1. Write `sim/Classes/<Name>.cs`: the kit in order of preference, six rows of talents, what they wear (`Main`) and how much crit and haste are worth to them (`Taste`, `LootTests` measures it).
2. Add it to `All` in `Classes.cs`, at the end.
3. In `unreal/Source/Raid/Private`: hero and outfits in `Looks.cpp`, the movement for each spell in `Moves.cpp`, the light of each spell in `SpellArt.cpp`, its colour in `ClassColour` in `PaintedHud.cpp`.
4. Pictures: a symbol for the class and for each spell in `unreal/Tools/make_symbols.py`, painted spells with `unreal/Tools/paint_spells.py`.
5. `dotnet test tests -c Release`. `LooksTests` says which parts are missing, `TalentTests` checks that every spell and talent does something, `ClassTests` is the place for what is special about this one. `tools\balance.cmd` compares it with the others.

## How to add an item

Items are rolled, not written one by one. A boss's `Drops` holds the names: five weapons (shield, two-hander, blades, bow, staff), three upper and three lower pieces (plate, leather, cloth), two rings, two trinkets. Trinkets are epic, and the merchant never sells those.
`sim/Guild/Items.cs` decides level, stats and how many drop. For the picture add the name to `unreal/Tools/items/names.py` and model it in Blender, see the README there. Without a picture the game draws a symbol.

## Where to change other things

| What | Where |
|---|---|
| Prices, rewards, experience | `sim/Guild/Prices.cs`. `dotnet test tests --filter AnEveningOfFights --logger "console;verbosity=detailed"` plays 40 fights and prints level, gear and gold |
| Quests, traits, co-leaders | `Quests.cs`, `Traits.cs`, `Leaders.cs` in `sim/Guild/`. The picture of a quest comes from `unreal/Tools/quests/make.py` |
| The player's own level and talents | `sim/Guild/ManagerTalents.cs`, shown by `ManagerPage.cpp`. Nothing is ever unlearned, so an id that is gone gives its points back when loading. `dotnet run --project tools/playtest -c Release -- manager` says what the fight branch is worth |
| The raider the player makes | `sim/Guild/Own.cs` |
| The three halls, how many raiders fit in, how big a raid is | `sim/Guild/Halls.cs` |
| The lounge | `unreal/Tools/hub/hub.py` is the room in Blender, `looks.py` its materials and lights, `screens.py` the pictures on its screens. Then `hub/import_hub.py` and `make_lounge.py` in the editor. Each says at the top how to run it, and the packed game needs `tools\pack.cmd` |
| How habits turn into seconds | `sim/Fight/Habits.cs` |
| The story: the twenty's report, the last ride, the end | `sim/Guild/Story.cs`. What a boss once did is `Story` in its own file |
| How big the packed game is | `unreal/Config/DefaultDeviceProfiles.ini` ends textures at 2048, `unreal/Tools/share_textures.py` finds textures that several of Epic's packs bring along. Run it again after adding a pack |
| What raiders say | `sim/Fight/Callouts.cs` |
| Areas on the ground: what each kind means, its name and pattern | `unreal/Source/Raid/Private/Ground.cpp`, painted by `unreal/Tools/make_zone.py`. One pattern for each answer a raider can give, and nothing else may put a ring on the ground: what raiders do shows only if somebody can stand in it. Its picture is `unreal/Interface/Ground/<id>.jpg`, 512 wide, taken with `-LookGround=<id>` |

## Looking at the game from the command line

`play.cmd /Game/Raid/Arena` followed by any of these. `HandPlayer.h`, `MeasuredGame.h`, `RaidGame.h`, `LookGame.h` and `PracticeGame.h` explain them.

- `-FightBoss=ashka -FightSize=5 -FightSeed=7` starts that fight, `-FightDifficulty=1` on heroic, `-FightAt=20` twenty seconds in, `-FightTurn=2` two seconds before its second stage, `-FightLead` with a script that gives the orders.
- `-FightShot=file.png -FightWait=4` takes a picture after four seconds, `-FightFilm=8 -FightEvery=0.2` takes eight.
- `-FightBench=20` measures frame times for twenty seconds, `-RaidClock` every wait.
- `-FightTry="3:F1;4:To@960/500;4.1:LeftMouseButton"` presses keys at those seconds.
- `-FightMoves` counts figures that turn too fast or slide, and writes it into the log as `MOVES` when the fight ends.
- With `/Game/Raid/Arena?game=/Script/Raid.LookGame`: `-LookSpells=fireball,soul_bolt` shows what spells throw, `-LookFx=/Game/...` effects, `-LookRuns=Fey/Plain` a hero running in every direction, `-LookGround=heal_ground` one kind of area on the ground with nobody in it, each with `-LookShot=file.png`.
- `play.cmd /Game/Raid/Lounge -ShowEnding` opens the page with the end of the story, however far the guild is.
- `-windowed -ResX=1920 -ResY=1080` for a window of that size. Without it the game fills the screen the way the settings say.
- `-Guild=file` uses another save, so that the player's own stays as it is.
