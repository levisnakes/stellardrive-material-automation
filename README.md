# Material Automation for StellarDrive

Mines, moves, sorts and processes materials using the game's own power and signal cables.
Needs [SDModKit](https://github.com/Krunk-theduck/SDModKit) 1.3.3 or newer and MelonLoader. **Everyone in a multiplayer game needs the mod.** If the host does not have it, its parts stay locked.

> **Early version.** Version 0.9.0 has only been checked outside the game so far. Use a new world or a copy of your world, and see the [playtest list](docs/PLAYTEST.md) and [known issues](docs/KNOWN_ISSUES.md).
> Before you remove the mod, take apart everything you built with it and use up its items. A world that still has them may break.

## Install
Put `MaterialAutomation.dll` and `SDModKit.dll` in the game's `Mods` folder.

## Getting started
Item pipes work like the game's own cables: connect one pipe socket to another. The build menu has three tabs for this mod: **Automation** (mining, pipes, storage, monitoring), **Factory** (machines and power) and **Fluids** (tanks, hydrogen and engines).

1. **Get materials.** Put a Ship Drill or Ship Saw on the wall at the front of your ship. Run a pipe from it to a chest, then fly the ship up to rocks or trees. More chests can follow in a line, from one to the next.
2. **Keep your thrusters running.** Continue the pipe from the chest to your Wood-Powered Thrusters and generators. The saw refills them with wood from the chests. After you research Item Pipes, an Auto-Feeder does this without a saw and lets you choose the fuel.
3. **Make better fuel.** Research Charcoal and put a Kiln on the same line. It always leaves 20 wood in the chests, so it only starts when you have more than that. The charcoal goes back to the chests, and thrusters use it once their wood runs out.
4. **Mine with a laser.** Research Laser Mining and put a Laser Turret where it has a clear view. It needs a power cable and a pipe to a chest.
5. **Go for the strongest engine.** The Smelter turns iron and charcoal into steel, which the Blast Thruster is built from (20 steel and 10 copper). The Fuel Press makes Star Fuel, which gives it the most push. Both machines need power and share your charcoal, so one Kiln may not keep up.

**Something not working?** Open the machine. The status line at the top says what it is waiting for.

**Run a machine only when you are low:** connect a Stock Monitor's signal to the machine's signal socket and pick the material the machine makes. Raise the machine's own "Stop when there are" to at least the Monitor's "Signal off at".

**Sort your materials:** connect the full chests to the Sorter's IN, the chests for the materials you pick to MATCH, and the rest to REST.

## The Industrial Revolution (0.9.0)

![Machines that make parts](media/assembly.png)

Steel is where industry starts. From there the mod goes on to hydrogen.

### Build an assembly line
1. Research **Mechanical Manufacturing**. Build a Mechanical Press (steel to plates), a Wire Mill (copper to wire) and an Assembler.
2. Put them all on one line with a few chests, and give each one power. They find their own ingredients and put what they make back in the chests.
3. Open the Assembler and pick what it makes. Use one Assembler each for components, motors and frames.
4. Every machine stops at its own target, so nothing fills up. Set the target with "Stop when there are".

Two Mechanical Presses and one Wire Mill keep those three Assemblers busy. [BALANCE.md](docs/BALANCE.md) has more numbers like this.

### Power it
The **Industrial Generator** takes fuel from the chests on its line. It gives 12 kW from wood, 20 kW from charcoal and 35 kW from Star Fuel. It only burns what your machines use.

### Automate ethanol
Ship Saw > chest > **Industrial Ethanol Distiller** > **Industrial Fluid Tank**. For oxygen, put an **Industrial Gas Intake** outdoors, with its own tank. Connect a **Fluid Stock Monitor** to each tank and its signal to the machine, and both stay full by themselves. One distiller feeds eight **Industrial Chemical Thrusters**.

### Make hydrogen
![Fluid machines](media/fluids.png)

1. Fly to a place with ice. The Laser Turret can mine it. The mod does not add ice anywhere.
2. Pipe the ice to a chest and on to an **Electrolyzer**. It needs 2000 W and makes 2 hydrogen and 1 oxygen from each piece.
3. Give each fluid its own tank. When one is full, the machine pauses. You can tell it to throw that fluid away instead.
4. One Electrolyzer keeps one **Hydrogen Thruster** at full thrust.

![Engines](media/engines.png)

### Fuel up at a base
Give the base and the ship a docking door and an **Industrial Fluid Dock**. Set the base's dock to Sends and the ship's to Receives, on the same line. Once the doors lock together, the tanks fill.

### Use the Factory Control Terminal
![Control](media/control.png)

Connect it to your item pipes, your fluid pipes and a power cable (250 W), then interact with it.

- **Overview** shows how many machines run, how full your storage is and your power. Below that are the warnings. Inspect opens the machine a warning is about.
- **Materials** and **Fluids** show what you have, what is made and used per minute, and when it runs out. You can set when each material counts as low.
- **Machines** lists everything on the network. You can filter it and change settings from there.
- **Statistics** draws the last 1, 5 or 15 minutes.

It only sees what is connected to it, and it only counts what really moved.

### Lights
| Light | Meaning |
|---|---|
| Green | Running |
| Yellow | Waiting for ingredients |
| Red | Output blocked |
| Blue | Not enough power |
| White | Idle, or its target is reached |
| Dark | Switched off |

### Problems
| What you see | What to do |
|---|---|
| "No connected item storage" | Pipe the machine to a chest. |
| "Output storage full" | Add a chest or silo, or lower the target. |
| "Requires another ... W" | Add a generator, or put fewer machines on this cable. |
| "... output blocked, storage full" | Add a tank, or let the machine throw that fluid away. |
| "Pipe has ... in it" | That pipe already holds another fluid. Use a separate pipe and tank. |
| "Research ... first" | The recipe has its own research box. |
| A thruster has fuel but does not start | It needs both fluids, one in each socket, and its signal must not be 0. |

More: [all recipes and costs](docs/RECIPES.md), [research](docs/RESEARCH.md), [balance](docs/BALANCE.md), [speed](docs/BENCHMARKS.md), [changes](CHANGELOG.md).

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
| Mechanical Press, Wire Mill, Assembler, Alloy Foundry | Mechanical Manufacturing, Advanced Materials | Make parts from steel, copper, glass and aluminum. |
| Industrial Smelter, Kiln and Assembler | Mass Production | The same recipes, four times as fast. |
| Industrial Generator | Industrial Power | Up to 35 kW from wood, charcoal, coal or Star Fuel. |
| Industrial Storage Silo | Industrial Storage | 2,000 of one material. Has to be empty before you take it down. |
| Priority Splitter | Advanced Logistics | Fills one side first, takes turns, or sends on only what is over a reserve. |
| Industrial Ethanol Distiller | Industrial Fluid Handling | 38 ethanol per minute from wood. Needs 1400 W. |
| Industrial Gas Intake | Industrial Fluid Handling | Oxygen from the air, five times as fast as the small one. Needs 1000 W. |
| Industrial and Advanced Fluid Tank | Industrial Fluid Handling, Advanced Fluid Storage | 500 and 1,500 of one fluid. The advanced one can give a signal when low or full. |
| Fluid Stock Monitor, Fluid Valve, Flow Meter | Fluid Automation | Watch, stop and measure fluids. |
| Electrolyzer, Industrial Electrolyzer | Electrolysis, Industrial Electrolysis | Ice to hydrogen and oxygen. |
| Industrial Chemical Thruster | Industrial Chemical Propulsion | 15,000 thrust from ethanol and oxygen. |
| Hydrogen Thruster | Hydrogen Propulsion | 25,000 thrust from hydrogen and oxygen. |
| Factory Control Terminal | Factory Management | See above. |
| Industrial Fluid Dock | Industrial Docking | Passes fluid between two docked ships. |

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

Run these from the project folder. The last one also writes RECIPES.md, RESEARCH.md, BALANCE.md and BENCHMARKS.md.

## License
MIT. See [LICENSE](LICENSE).
