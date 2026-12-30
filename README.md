# Material Automation for StellarDrive

Mines, moves, sorts and restocks materials using the game's own power and signal cables.
Needs [SDModKit](https://github.com/Krunk-theduck/SDModKit) 1.3.3 or newer and MelonLoader. **Everyone in a multiplayer game needs the mod.** If the host does not have it, its parts stay locked.

> **Early version.** The item logic is tested outside the game, but the parts have not been tested in the game yet. Use a new world or a copy of your world.
> Removing the mod later may break a world that uses its parts.

## Install
Put `MaterialAutomation.dll` and `SDModKit.dll` in the game's `Mods` folder.

## Parts

| Part | Unlock | What it does |
|---|---|---|
| Ship Drill | From the start | Attaches to a wall at the front of a ship and points straight out. Breaks rocks within 3 m and in its path, fills machines on its pipes, then chests. Skips Stellar Shards. Stops when full. |
| Ship Saw | From the start | Attaches to a wall at the front of a ship and points straight out. Cuts trees within 2.75 m and in its path, fills wood-burning machines on its pipes, then chests. Stops when full. |
| Pipe Junction | Item Pipes | Joins up to four pipes. |
| Auto-Feeder | Item Pipes | Keeps wood and ice in machines, taken from chests on the same pipes. |
| Sorter | Item Pipes | IN to MATCH for the materials you pick, REST for everything else. |
| Auto Miner | Auto Mining | Breaks whole rocks within 30 m, one every 6 s at full power. Uses 1500 W. Skips Stellar Shards unless you pick them. |
| Stock Monitor | Stock Control | Signal is 1 when a material runs low and 0 once it is full again. |

Chests, generators, wood thrusters, distillers and electrolyzers each get two pipe sockets.
You can daisy-chain: connect one machine or chest to the next and the whole line is reached, nearest first. Use a Pipe Junction to branch. A Sorter ends the line and only uses chests connected directly to it.
The Ship Saw and Ship Drill also refill machines from the chests on their line, so machines stay stocked when there is nothing to cut.
If the Auto Miner's signal socket is connected, it only runs while the signal is not 0.

## Build
    python tools/make_pack.py
    dotnet build MaterialAutomation.csproj -c Release
    dotnet run --project tests -- <full path to MaterialAutomation.dll>

## License
MIT. See [LICENSE](LICENSE).
