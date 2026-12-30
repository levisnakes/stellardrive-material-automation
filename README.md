# Material Automation for StellarDrive

Mines, moves, sorts and processes materials using the game's own power and signal cables.
Needs [SDModKit](https://github.com/Krunk-theduck/SDModKit) 1.3.3 or newer and MelonLoader. **Everyone in a multiplayer game needs the mod.** If the host does not have it, its parts stay locked.

> **Early version.** The item logic is tested outside the game, but the parts have not been tested in the game yet. Use a new world or a copy of your world.
> Removing the mod later may break a world that uses its parts.

## Install
Put `MaterialAutomation.dll` and `SDModKit.dll` in the game's `Mods` folder.

## Parts

| Part | Unlock | What it does |
|---|---|---|
| Ship Drill | From the start | Attaches to a wall at the front of a ship and points straight out. Breaks rocks within 3 m and in its path, fills machines on its pipes, then chests. Skips Stellar Shards. Works on planets, not on asteroids. Stops when full. |
| Ship Saw | From the start | Attaches to a wall at the front of a ship and points straight out. Cuts trees within 2.75 m and in its path, fills wood-burning machines on its pipes, then chests. Stops when full. |
| Pipe Junction | Item Pipes | Joins up to four pipes. |
| Auto-Feeder | Item Pipes | Keeps fuel and ice in machines, taken from chests on the same pipes. Pick which fuels thrusters and generators get. The best one available is used first. |
| Sorter | Item Pipes | IN to MATCH for the materials you pick, REST for everything else. |
| Laser Turret | Laser Mining | Attaches to any surface. Aims at rocks within 35 m that it can see and burns each one away in about a third of a second. Needs up to 3000 W and slows down with less. Pick which materials it shoots. It skips trees and Stellar Shards unless you pick them. |
| Stock Monitor | Stock Control | Signal is 1 when a material runs low and 0 once it is full again. |
| Kiln | Charcoal | 2 wood make 1 charcoal in 4 s. Needs no power. Leaves 20 wood in the chests unless you change it. |
| Fuel Press | Star Fuel | 4 charcoal and 1 Stellar Shard make 4 Star Fuel in 12 s. Needs 800 W. |
| Smelter | Steelmaking | 2 iron and 1 charcoal make 1 steel in 6 s. Needs 2000 W. |
| Blast Thruster | Blast Propulsion | Attaches to any surface. Built from steel. Burns only charcoal or Star Fuel. |

Every part attaches to any surface: floors, walls, slopes and ceilings.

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
