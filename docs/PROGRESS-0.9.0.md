# Progress on 0.9.0

The full request is in [SPEC-0.9.0.md](SPEC-0.9.0.md). "Checked" means by the test program or by looking at a drawing of the model. **Nothing here has been seen in the game yet.**

| Phase | Built | Checked outside the game | Seen in the game |
|---|---|---|---|
| 1 Investigation, backups (branch `backup-0.8.1` and a bundle beside this folder) | yes | yes | |
| 2 Ten materials, Press, Wire Mill, Assembler, Foundry, industrial Smelter, Kiln and Assembler | yes | yes | no |
| 3 Generator, silo, Priority Splitter | yes | yes | no |
| 4 Distiller, Gas Intake, two tanks, monitor, valve, meter | yes | yes | no |
| 5 Hydrogen, two electrolyzers, two engines | yes | yes | no |
| 6 Factory Control Terminal: numbers, window, remote settings, graphs | yes | the numbers, not the window | no |
| 7 Fluid Dock | yes | the sums, not the docking | no |
| 8 Research tree, balance report | yes | yes | no |
| 9 Models, moving parts, lights, sounds, icons | yes | the models, not the movement | no |
| 10 Tests, documents, package | yes | yes | |

## Next
1. Play through [PLAYTEST.md](PLAYTEST.md) and fix what it finds.
2. Released as a pre-release on GitHub on 2026-12-30, on the owner's word, before any playtest.

## Decisions and facts worth keeping
- Items 27115 to 27124, parts 27112 to 27134 and research 27109 to 27125 are new. They are saved in worlds, so never change or reuse them.
- Players must be on the same version: the check number is 9 (0.8.1 was 8).
- A silo's slots hold 200, but the game puts at most one stack in a slot. So putting items in the game's way is switched off for silos, and taking down a full one is refused.
- Pipes hold almost nothing, so machines have a small tank inside and let fluid out evenly.
- The engines are the game's own chemical thruster parts with their own sums. `EngineFuel` does the game's part for its own thrusters on the same ship.
- The terminal follows item and fluid pipes. Machines on its power cable are listed, but their pipes are not followed.
- The kit only gives menus to parts that keep items. Tanks, engines and the terminal open the mod's own window (`Panel.cs`).
- Three research lines cross. There was no layout without any crossing.

## Commands
    python tools/make_pack.py
    dotnet build MaterialAutomation.csproj -c Release -p:OutputPath=out/
    dotnet run --project tests -- <full path to out/MaterialAutomation.dll>
    python tools/make_media.py
