# Material Automation for StellarDrive

Mines, moves, sorts and processes materials using the game's own power and signal cables.
Needs [SDModKit](https://github.com/Krunk-theduck/SDModKit) 1.3.3 or newer and MelonLoader. **Everyone in a multiplayer game needs the mod.** If the host does not have it, its parts stay locked.

> **Early version.** The Laser Turret has been seen working on a multiplayer server. Most other parts have only been checked outside the game, so use a new world or a copy of your world.
> Before you remove the mod, take apart everything you built with it and use up its items. A world that still has them may break.

## Install
Put `MaterialAutomation.dll` and `SDModKit.dll` in the game's `Mods` folder.

## Getting started
Item pipes work like the game's own cables: connect one pipe socket to another. Everything here is in the **Automation** tab of the build menu.

1. **Get materials.** Put a Ship Drill or Ship Saw on the wall at the front of your ship. Run a pipe from it to a chest, then fly the ship up to rocks or trees. More chests can follow in a line, from one to the next.
2. **Keep your thrusters running.** Continue the pipe from the chest to your Wood-Powered Thrusters and generators. The saw refills them with wood from the chests. After you research Item Pipes, an Auto-Feeder does this without a saw and lets you choose the fuel.
3. **Make better fuel.** Research Charcoal and put a Kiln on the same line. It always leaves 20 wood in the chests, so it only starts when you have more than that. The charcoal goes back to the chests, and thrusters use it once their wood runs out.
4. **Mine with a laser.** Research Laser Mining and put a Laser Turret where it has a clear view. It needs a power cable and a pipe to a chest.
5. **Go for the strongest engine.** The Smelter turns iron and charcoal into steel, which the Blast Thruster is built from (20 steel and 10 copper). The Fuel Press makes Star Fuel, which gives it the most push. Both machines need power and share your charcoal, so one Kiln may not keep up.

**Something not working?** Open the machine. The status line at the top says what it is waiting for.

**Run a machine only when you are low:** connect a Stock Monitor's signal to the machine's signal socket and pick the material the machine makes. Raise the machine's own "Stop when there are" to at least the Monitor's "Signal off at".

**Sort your materials:** connect the full chests to the Sorter's IN, the chests for the materials you pick to MATCH, and the rest to REST.

## Parts

| Part | Unlock | What it does |
|---|---|---|
| Ship Drill | From the start | Attaches to a wall at the front of a ship and points straight out. Breaks rocks within 3 m and in its path, fills machines on its pipes, then chests. Skips Stellar Shards. Works on planets and asteroids. Stops when full. |
| Ship Saw | From the start | Attaches to a wall at the front of a ship and points straight out. Cuts trees within 2.75 m and in its path, fills wood-burning machines on its pipes, then chests. Stops when full. |
| Pipe Junction | Item Pipes | Joins up to four pipes. |
| Auto-Feeder | Item Pipes | Keeps fuel and ice in machines, taken from chests on the same pipes. Pick which fuels thrusters and generators get. The best one available is used first. |
| Sorter | Item Pipes | IN to MATCH for the materials you pick, REST for everything else. |
| Laser Turret | Laser Mining | Attaches to any surface. Aims at rocks within 50 m that it can see and burns each one away in about a third of a second. Needs up to 3000 W and slows down with less. A laser core makes it reach further. Pick which materials it shoots. It skips trees and Stellar Shards unless you pick them. |
| Trash Chute | Item Pipes | Destroys what you have too much of in the chests on its pipes. You pick the materials and how many of each to keep. It does nothing until you pick something. You see some of the items fall in, just for show. |
| Stock Monitor | Stock Control | Signal is 1 when a material runs low and 0 once it is full again. |
| Kiln | Charcoal | 2 wood make 1 charcoal in 4 s. Needs no power. Leaves 20 wood in the chests unless you change it. |
| Fuel Press | Star Fuel | 4 charcoal and 1 Stellar Shard make 4 Star Fuel in 12 s. Needs 800 W. |
| Smelter | Steelmaking | 2 iron and 1 charcoal make 1 steel in 6 s. Needs 2000 W. Also makes laser cores once you have researched them. |
| Blast Thruster | Blast Propulsion | Attaches to any surface. Built from steel. Burns only charcoal or Star Fuel. |

Every part attaches to any surface: floors, walls, slopes and ceilings.

## Laser cores

Put a core in the Laser Turret's inventory. It stays there, and only the best core counts.

| Core | Range | Power | Beam | Made in the Smelter from |
|---|---|---|---|---|
| None | 50 m | 3000 W | Orange | |
| Laser Core | 75 m | 4000 W | Blue | 10 steel, 10 glass, 5 copper |
| Star Core | 100 m | 5000 W | White | 1 Laser Core, 5 steel, 5 Stellar Shards |

Research Laser Core or Star Core, then open the Smelter and pick what it should make. It keeps one in stock and makes the next when you take it, unless you change that. On a fast ship the game loads rocks a little late, so the turret may reach less far ahead of you.

## Fuels

| Fuel | Wood-Powered Thruster | Blast Thruster | Wood-Fired Generator |
|---|---|---|---|
| Wood | 3000 thrust, 20 s each | Does not burn | 4000 W, 10 s each |
| Charcoal | 4500 thrust, 40 s each | 9000 thrust, 20 s each | 6000 W, 20 s each |
| Star Fuel | 6000 thrust, 60 s each | 12000 thrust, 30 s each | 8000 W, 30 s each |

A machine finishes the piece it is burning before it starts another fuel. A slot holds one kind of fuel, so the old fuel has to run out before a feeder adds a better one.
Processing machines take ingredients from the chests, saws and other machines on their pipes and send what they make to the chests. They stop at 40 unless you change it, or while a connected signal is 0.

Chests, generators, wood thrusters, distillers and electrolyzers each get two pipe sockets.
You can daisy-chain: connect one machine or chest to the next and the whole line is reached, nearest first. Use a Pipe Junction to branch. A Sorter ends the line. Each of its three sides reaches the whole line connected to that side.
The Ship Saw and Ship Drill also refill machines from the chests on their line, so machines stay stocked when there is nothing to cut. If the line has an Auto-Feeder, that does the refilling instead.
If the Laser Turret's signal socket is connected, it only runs while the signal is not 0.

## Build
    python tools/make_pack.py
    dotnet build MaterialAutomation.csproj -c Release
    dotnet run --project tests -- <full path to MaterialAutomation.dll>

## License
MIT. See [LICENSE](LICENSE).
