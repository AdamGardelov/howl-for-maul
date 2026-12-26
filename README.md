![Howl for Maul title screen](Remake/Shots/title.jpg)

# Howl for Maul

A maze-building tower defense in the spirit of the Warcraft III mauls. Build winding walls of towers, slow the Howl down in them, and keep it from breaking through the gate.

**[Download for Linux or Windows](https://github.com/AdamGardelov/howl-for-maul/releases)**. Nothing else to install: extract the archive and start the game. On Linux, `./install.sh` in the archive also puts it in your app menu. `START-HERE.txt` has the details.

- Six maps, each with its own creatures, waves and bosses to learn
- 24 orders with 172 towers between them
- Three levels to every tower, and the third is a choice of two paths: twin shots or a longer reach, a wider blast or one heavy blow
- Beat a boss and keep one of three gifts for the rest of the match. There are 18, so no two runs play alike
- Twenty waves with four bosses, three difficulties, and an endless mode after that
- Every turn in your maze slows walkers down. Flyers ignore it, so plan for them
- Play alone, or with friends over a network
- Changing weather, and a gate and countryside that fall apart as you lose lives

## Maps

| | |
| --- | --- |
| ![Ironfold](Remake/Shots/ironfold.jpg) **Ironfold.** Four forest roads and eight orders. Clear wave 14 to earn lumber for champions. | ![Rimewatch](Remake/Shots/rimewatch.jpg) **Rimewatch.** Three frozen roads and tight spaces. Clear wave 9 to earn lumber, and other orders join you. |
| ![Sunscar](Remake/Shots/sunscar.jpg) **Sunscar.** Three canyons into one basin. Towers on the rock ledges reach further. | ![Saltmere](Remake/Shots/saltmere.jpg) **Saltmere.** Two beaches round a bay. On some waves the tide goes out, and the creeps cut straight across. |
| ![Gloamroot](Remake/Shots/gloamroot.jpg) **Gloamroot.** Two roads round a giant old tree. Towers beside glowing flowers fire faster. | ![Kingsmaw](Remake/Shots/kingsmaw.jpg) **Kingsmaw.** Two drawbridges into a castle. The crocodiles in its moat bite whatever walks past. |
| ![Choosing a map](Remake/Shots/maps.jpg) Pick one of six battlefields. | ![Choosing an order](Remake/Shots/choose-order.jpg) Then one of its orders, each with its own towers. |

## Building

Drag to place a whole wall, straight or slanted. The arrows show the road creeps will take before you pay for anything, and every wall tells you how many seconds it won. When you play alone, press **B** to build on both sides of the map at once:

![Mirror building: a wall planned on both sides of Gloamroot](Remake/Shots/mirror.jpg)

Every tower has three levels, and the third is a choice you make for good:

![A dragon tower's two upgrade paths: Twin Shot or Long Eye](Remake/Shots/paths.jpg)

Each map's host has its own nature. Kingsmaw's plate armour turns light shots away, so upgrade and hit hard. Saltmere's shells take several hits to crack, so bring many quick guns. Slows barely hold on Rimewatch and hold extra well on Sunscar. Each map also has a creature found nowhere else: drummers that hurry the rest along, moles that dig past your guns, shades your towers only see up close.

If you are new, "Learn to build" in the main menu teaches the maze, and the scout tells you what your defence lacks before each wave.

## Bosses

A boss leads every fifth wave. Beat it and you keep one of three gifts for the rest of the match:

![Three gifts to choose from after a boss](Remake/Shots/gifts.jpg)

| | |
| --- | --- |
| ![Mother Skein in a rainstorm](Remake/Shots/storm-boss.jpg) | ![The Pack Mother in a blizzard](Remake/Shots/blizzard-boss.jpg) |
| ![The final boss on Gloamroot](Remake/Shots/final-boss.jpg) | ![The gate breaking after leaks](Remake/Shots/gate-breaking.jpg) |

## Play together

Everyone needs the same version. One player hosts from "Play with friends", and the match shows up in the others' list by itself when you are on the same network or the same [Tailscale](https://tailscale.com) network. You can also type the host's address (TCP port 47777).

## State of the game

This is a playtest. Linux is where it is made and tested. The Windows build has not been run yet, and neither has a match between two separate computers. [Reports are welcome](https://github.com/AdamGardelov/howl-for-maul/issues).

## Source

The game lives in [`Remake`](Remake/README.md): controls, rules, folders and build commands are described there. Models, textures and sound effects are made by Blender and Python scripts, and the game runs on Godot 4.7 (.NET).

The other folders hold the earlier Unity version, released up to Playtest 4. See [the Unity version](Docs/UNITY-VERSION.md).

## Credits

Music: "Snowfall", "Signal to Noise", "Into The Wilds", "Shadows and Dust", "The Great Sea", "Incantation", "Legionnaire" and "Juggernaut" by [Scott Buckley](https://www.scottbuckley.com.au), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Fonts and other notices are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Everything else is original. Not affiliated with Blizzard Entertainment.
