# Howl for Maul: the Blender remake

A new client for Howl for Maul. Every model is sculpted by Blender scripts, the game runs on Godot 4.7 (.NET), and the rules are the remake's own copy of the original simulation. The Unity project outside this folder is untouched.

## Play

[Download a build](https://github.com/AdamGardelov/howl-for-maul/releases), or export one (see Commands) and run `Builds/linux/HowlForMaul.x86_64` or `Builds/windows/HowlForMaul.exe`. Keep the data folder beside it.
From a clone on Linux, `./play.sh` in the root folder fetches what is missing, builds the game and starts it.
Network play: one player hosts, and the match shows up in the others' list. The list asks the computers that Tailscale says are online, and calls out on the local network (TCP and UDP port 47777). An address can also be typed. There are no relay codes.

## Maps

| Map | What sets it apart |
| --- | --- |
| Ironfold | Four forest roads, eight orders of seven towers, lumber and champions |
| Rimewatch | Three frozen roads, four orders of five towers |
| Sunscar | Three canyons into one basin, four orders of six towers. Towers on the rock ledges reach 1.25 tiles further and never block the road |
| Saltmere | Two long beaches round a tidal bay, four orders of six towers. On five announced waves the tide goes out and walkers take the short way over the sandbar and no other road. It can be built on at any time, but a wall right across it gets smashed |
| Gloamroot | Two roads into one ring round a giant old tree, four orders of six towers. Creeps pass the tree's west side twice. Towers touching the glowing flowers fire a quarter faster |
| Kingsmaw | Two drawbridges into a castle and round its moat, four orders of six towers. Each crocodile bites a passing creep for half its life, or a small piece of a giant, then rests 8 seconds |

Every map also has its own order of waves, one creature that lives nowhere else, and its own boss tricks:

| Map | The nature of its host | Its own creature | The bosses' tricks, waves 5, 10, 15 and 20 |
| --- | --- | --- | --- |
| Ironfold | Mixed. Two-way towers do 35% to flyers | War Drummers hurry everything near them along | Charges, hatches young, carries a shield, howls towers silent |
| Rimewatch | Thick fur: slows take 35% of their hold. Few flyers | Cold Bearers halve the pace of towers near them | Shield, charge, young, breaks into three giants |
| Sunscar | Walkers go 60% faster, and slows hold twice as well | Dune Moles dig past your guns | Young, charge, rises after its first death, digs |
| Saltmere | Shells take 3 (wave 1) to 10 (wave 20) direct hits to crack, half as many on swarms and twice as many on giants. Blasts and chains do 20% past their target | Wreck Hermits hide in their shells when half dead | Charge, shield, young, washes slows away and shields its company |
| Gloamroot | Flyers from wave 3 to 20. Two-way towers do 20% to them | Gloam Shades are only seen up close | Young, howl, charge, rises after its first death |
| Kingsmaw | Plate takes 3 (wave 1) to 30 (wave 20) off every hit | Powder Rats blow up where they die and silence towers | Shield, young, charge, bites towers silent and heals from it |

## Controls

| Input | What it does |
| --- | --- |
| 1 to 7, then click or drag | Pick a tower, then place one or a whole wall. Slanted drags make diagonals |
| Right click | Walk there, on the ground or on the minimap |
| Space | Go to the builder. Hold to follow |
| Q and E | Turn the camera. Backspace faces north |
| W A S D, wheel, middle button | Move, zoom and drag the camera. End shows the whole map |
| U, X, Z | Upgrade, sell, undo. At level 2, U takes a tower's first path and Shift + U the second |
| 1, 2, 3 | Keep one of the three gifts after a boss. Esc puts them aside while you look at the maze |
| R | Play again, on the last screen |
| B | Mirror building, when you play alone: what you build on one side also goes up on the other. Choosing a tower chooses its twin, so upgrades and sales reach both |
| F | Change what the selected towers shoot first |
| L or Enter | Launch the wave. With friends, Enter opens chat |
| P, - and = | Pause, change speed |
| T, Tab | Show the creeps' road, show damage by tower |
| G or Alt + click | Mark a spot for everyone |
| H, F11 | Hide the HUD, switch fullscreen |

Options holds window mode, graphics quality, vertical sync, HUD size, edge scrolling, weather and volume. Controls in the main menu changes any key.

New here? "Learn to build" teaches the maze in one relaxed match.

## Folders

| Folder | What it holds |
| --- | --- |
| `game` | Godot project. Open `game/project.godot` with Godot 4.7.2 .NET |
| `sim` | The rules: combat, mazes, waves, balance (`sim/Waves/RemakeRules.cs`) |
| `checks` | Rule tests and the balance bots |
| `art` | Blender 4.5 scripts that make every model, texture and sound |
| `package` | Licence texts and the script that packs the downloads |
| `blender` | Rigged, animated scenes to open and edit in Blender |

## Rules that differ from the original

- Every turn in a maze adds drag, up to 55%. Walkers never fall below 30% pace. Flyers ignore it.
- Towers that hit both ground and air do half damage to flyers, or less where the map says so. Dedicated anti-air fires faster.
- A boss walks one road on waves 5, 10, 15 and 20, each with a trick of its own. A boss at the gate costs 10 lives.
- Bogwives mend walkers near them, Broodsacks burst into young, and some creeps cannot be slowed or shrug off half of blasts and chains.
- Level 3 is a choice of two paths, set by what the tower does. Single shots: Twin Shot or Long Eye. Blasts: Giantbreaker or Firestorm. Slows: Iron Grip or No Mercy. Chains: Long Fork or Thunderhead. Anti-air: Flock or Skybreaker. Walls: War Banner or Lookout, which strengthen the towers touching them. A red pennant marks the first path and a blue shield the second.
- After each boss every player is offered three of 18 gifts and keeps one for the match (`sim/Combat/Boon.cs`). Alone, the next wave waits until you have chosen.
- Towers can aim at the first, strongest, weakest or nearest creep, or at flyers.
- After wave 20 the match can go on without end. Finish with 20 lives for silver and with none lost for gold.
- Solo matches are saved between waves. Leaving mid-wave starts that wave again.
- Friends share one purse of gold and one gate, and can send each other gold. Creeps have 8% less health against three builders and 15% less against four, since the gold is split so thin.
- The builder finishes nearby plans before crossing the map.
- Every map is the same left and right. A test keeps it so, since mirror building depends on it.
- Weather changes only how the match looks and sounds. Options can hold one kind instead of letting it change.
- The gate breaks in stages as lives are lost, and the land around it dies. Winning heals the land. Bosses crack the arch they come through. This too is only looks and sound.
- Each tower button glows in the colour of its job and carries its symbol: ember splash, blue anti-air, frost slows, violet chains, earth wall, gold champion. Green, ochre, plum, blood red and navy hit one creep at a time, light to heavy.
- The scout (V, or Options) says what your defence lacks before each wave, how many of which tower would fix it and on which road. Click a tip to pick that tower and go there. Its judgement is fitted to simulated matches: `--advice iron|winter|sun|salt|gloam|keep` in checks.
- "Ease detail in big fights" in Options lowers edge smoothing, then resolution, when a fight runs slowly.
- Where the roads through the left and right half of a map are equally long (within 1%), creeps from one entrance take turns. If one is shorter, they all take it.
- Bogwives can mend a creep by one full life at most, and creeps wedged together in a gap squeeze past each other.
- The pause menu states the special rule of the map with its exact numbers.
- Prices, creep health and difficulty are retuned per element.
- A tower's level shows: gold edges at level 2, lit corners and a glowing band at level 3. Its shots grow with it.
- One tactic should not win everywhere. `--habits` in checks plays each map's winning mix of towers on all the others.

## Commands

```bash
cd checks && dotnet run -c Release                      # all rule tests
cd checks && dotnet run -c Release -- --balance iron    # a bot plays every element and difficulty
cd checks && dotnet run -c Release -- --refine iron 8   # fit health and damage to what those matches let through
cd checks && dotnet run -c Release -- --power iron      # what each gift, path and extra player is worth
cd art && blender -b -P cast/horde.py -- ogre           # rebuild one model into the game
blender -b -P art/scenes.py -- all                      # refresh the files in blender/
cd game && godot --headless --export-release Linux      # or Windows
package/package.sh v0.2.0-playtest.6                    # pack both builds for download
```

The `.blend` files are made from the game's models. Changes made in them do not flow back into the game: edit the scripts in `art` for that.

Credits and licences: `../THIRD-PARTY-NOTICES.md`.
