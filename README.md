# Raid Fight

You are the raid leader. Five to forty raiders fight a boss on their own judgement, and you select them and give orders while it happens.
Start it with `lounge.cmd`: the guild's room seen from above, where L, R, M, Q, B and G (or a click) open loot that is still to hand out, roster, merchant, quests, the war table that leads into a fight, and the page of your guild and its rival. A new guild first offers to make a raider of your own; the crown on the bench of the roster does the same later.

The scripts open the packed game in `unreal/Packed` if there is one: it is in the lounge after two seconds. `pack.cmd` makes it (about 26 minutes), and is only needed again when levels, materials or models change. `update.cmd` brings a change of the code, the rules or the interface into it in about two minutes. Without a packed game the scripts start the project in the engine, which takes longer. Both use the same guild and settings in `unreal/Saved`.
Start a fight directly with `fight.cmd`, or `fight.cmd ysolde 10` for another boss and size. That needs Unreal 5.9 and the free packs named in `unreal/Tools/make_arena.py`.
`practice.cmd` opens the training yard: one hero against dummies that never hit back, spell by spell or in the normal rotation, and a table of what every class does. `balance.cmd` prints the same numbers, `balance.cmd ranger` those of one class with each talent.

## Controls

| Input | Does |
|---|---|
| Click, drag a box, F1 to F5, Shift and 1 to 5 for one raider, Ctrl and 1 to 5 for a group | Select a raider, several, or all / tanks / healers / melee / ranged. Hold Shift to add. With nobody selected, orders go to the whole raid |
| Right-click | Move there, or attack that enemy |
| Click on an enemy | That is your target, until it falls |
| W E F R A S | Defensive, dispel (whoever is under the mouse, or whoever needs it most), focus target, taunt, spread, stack. After stack, click the spot or a raider. Right click or Escape cancels |
| X C V B D | Go left, go right, get in, get out, get behind the boss. For whoever is selected |
| T, M | Whoever holds the boss turns him away, or drags him to where you click next |
| G, H | Hold your ground whatever happens, back to your spots |
| 6 7 8 9 0 | All in (more damage, ignore the floor), play safe, heal up, calm down, hype |
| In the lounge: arrow keys, right click | The next raider on the roster or boss on the war table. Right click sends a raider to the party or the bench |
| War table: Last line-up | Brings back whoever you last took to this boss, if others are chosen now |
| War table: supplies with a price | Buys what you packed for the last fight once more |
| After a win: N | On to the next boss, without going home first |
| Before the pull: right click, Usual spots | Everybody keeps the place you gave them, and goes there again the next time you meet this boss. Usual spots forgets it |
| Rage meter | Every call and order heats it up, big ones more, and it cools when you are quiet. A perfectly timed call costs half, a useless one double. Hot: slower raiders, and some ignore you. Full: you are silent for 5 seconds |
| Click a special on the right | That raider uses it as soon as possible. With somebody else selected, protective ones go to them |
| J, K | Everybody uses their special now; everybody saves it for your call, or stops saving |
| U, or click a fallen raider | Bring them back. Two per fight with 20 raiders, and one returns after 150 seconds |
| 1 to 4 when the game slows down | Decide for the raid. You have 10 seconds |
| 1 2 3 4 5 | Call out: dodge, brace, kick, adds, gather. Kick (also Q) warns them before a cast, and during it sends somebody to interrupt. The hill on each timer shows when a call works best for your raid |
| Z | Bloodlust: 20% haste for everybody, once per fight. Before the pull it is only set, and goes off with the first blow |
| O, Move anything | Takes the fight screen apart: drag every part where you want it. Right click puts one back, Reset all of them |
| O, Keys | Give every button another key. Alt and drag swaps two buttons |
| Abandon, twice | Gives up and goes back to the lounge. After the pull that counts as a wipe |
| Space | Pause. Orders and calls still work |
| Wheel, right-drag, arrow keys, Home | Zoom, turn the camera, move it, put it back |
| O, Buttons | Step by step (a few new ones with every stage), the basics, or all of them |
| O, Autopilot, then L | For testing: a script gives the orders. In the game that is what a co-leader is for |
| Enter | Before the fight: pull, after a countdown of 3. Place your raiders first if you like. After the fight: go again. Backspace goes back to the lounge |

## The code

[AGENTS.md](AGENTS.md) explains how the project is put together, how to build and test it, and how to add a boss, a class or an item.

The figures are Epic's free Paragon characters, the furniture is from polyhaven.com, fonts and symbols are free ones, see [CREDITS.md](CREDITS.md). Items are modelled and painted by the scripts in `unreal/Tools`.
