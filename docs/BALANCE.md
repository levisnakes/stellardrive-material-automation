# Balance

This file is written by the test program from the recipes in the mod, so it always matches the game.

## How many machines feed one

| Question | Answer |
|---|---|
| Kilns for one Smelter making steel | 0.67 |
| Smelters for one Mechanical Press | 2 |
| Mechanical Presses for one Assembler making motors, with its components | 0.56 |
| Wire Mills for one Assembler making motors | 0.38 |
| Wire Mills for one Assembler making circuit boards | 0.5 |
| Industrial Distillers for one Industrial Chemical Thruster at full thrust | 0.12 (one feeds 8) |
| Electrolyzers for one Hydrogen Thruster at full thrust | 1 |
| Hydrogen Thrusters one Industrial Electrolyzer feeds | 4 |
| A full Industrial Fluid Tank (500) of ethanol at full thrust, one Industrial Chemical Thruster | 104.17 minutes |
| A full Industrial Fluid Tank (500) of hydrogen at full thrust, one Hydrogen Thruster | 41.67 minutes |
| Ice for one hour at full thrust with one Hydrogen Thruster | 360 |
| Ice for one hour with four Hydrogen Thrusters | 1440 |
| Power for four Electrolyzers and a terminal | 8.25 kW, 0.41 Industrial Generators on charcoal, 3.3 charcoal per minute |
| Power for one Industrial Electrolyzer | 7 kW, 2.8 charcoal per minute |

## Engines

| Engine | Thrust | Fuel per second | Thrust per unit of fuel |
|---|---|---|---|
| The game's chemical thruster | 7,800 | 0.05 Ethanol + 0.05 Oxygen | 78,000 |
| Industrial Chemical Thruster | 15,000 | 0.08 Ethanol + 0.08 Oxygen | 93,750 |
| Hydrogen Thruster | 25,000 | 0.2 Hydrogen + 0.1 Oxygen | 83,333 |

## What everything costs from raw material

Work is machine time on the small machines, added up. Several machines share it.

| Thing | Raw material | Machine work | Energy |
|---|---|---|---|
| 1 Steel | 2 Iron, 2 Wood | 10 s | 12 kJ |
| 1 Steel Plate | 1 Iron, 1 Wood | 7 s | 8 kJ |
| 1 Copper Wire | 0.25 Copper | 1 s | 1 kJ |
| 1 Mechanical Component | 1 Iron, 1 Wood, 0.5 Copper | 9 s | 11 kJ |
| 1 Electric Motor | 3 Iron, 3 Wood, 1.5 Copper | 33 s | 41 kJ |
| 1 Industrial Frame | 8 Iron, 8 Wood, 1 Copper | 67 s | 83 kJ |
| 1 Reinforced Glass | 2 Glass, 0.5 Iron, 0.5 Wood | 6 s | 13 kJ |
| 1 Lightweight Alloy | 1.5 Aluminum, 1 Iron, 1 Wood | 9 s | 18 kJ |
| 1 Circuit Board | 1 Copper, 1 Glass, 1 Aluminum | 9 s | 11 kJ |
| 1 Processing Unit | 4 Glass, 3 Copper, 2 Aluminum, 0.5 Iron, 0.5 Wood | 39 s | 56 kJ |
| 1 Advanced Industrial Frame | 18 Iron, 18 Wood, 6 Aluminum, 4 Copper | 184 s | 258 kJ |
| Mechanical Press | 16 Iron, 12 Wood, 2 Copper | 1 min | 72 kJ |
| Wire Mill | 10 Iron, 8 Wood, 4 Copper | 1 min | 48 kJ |
| Assembler | 20 Iron, 20 Wood, 7 Copper | 2 min | 128 kJ |
| Alloy Foundry | 26 Iron, 26 Wood, 6 Glass, 5 Copper | 4 min | 276 kJ |
| Industrial Assembler | 45 Iron, 45 Wood, 16 Aluminum, 15 Copper, 8 Glass | 8 min | 666 kJ |
| Industrial Smelter | 30 Iron, 30 Wood, 5 Copper, 4 Glass | 4 min | 306 kJ |
| Industrial Kiln | 20 Iron, 16 Wood, 1 Copper | 2 min | 143 kJ |
| Industrial Generator | 33 Iron, 33 Wood, 10 Copper | 5 min | 354 kJ |
| Industrial Storage Silo | 22 Iron, 22 Wood, 3 Copper | 3 min | 203 kJ |
| Priority Splitter | 6 Iron, 6 Wood, 2 Copper, 1 Glass, 1 Aluminum | 1 min | 64 kJ |
| Industrial Ethanol Distiller | 20 Iron, 20 Wood, 4 Copper, 4 Glass | 3 min | 209 kJ |
| Industrial Gas Intake | 18 Iron, 18 Wood, 5 Copper | 3 min | 196 kJ |
| Industrial Fluid Tank | 16 Iron, 16 Wood, 4 Glass, 1 Copper | 2 min | 143 kJ |
| Advanced Fluid Tank | 28 Iron, 28 Wood, 16 Glass, 14 Aluminum, 5 Copper | 5 min | 441 kJ |
| Fluid Stock Monitor | 2 Iron, 2 Wood, 2 Copper, 1 Glass, 1 Aluminum | 0 min | 28 kJ |
| Fluid Valve | 3 Iron, 3 Wood, 1 Copper | 0 min | 27 kJ |
| Flow Meter | 3 Glass, 2 Iron, 2 Wood, 1 Copper, 1 Aluminum | 0 min | 26 kJ |
| Electrolyzer | 24 Iron, 24 Wood, 10 Glass, 9 Copper, 2 Aluminum | 4 min | 325 kJ |
| Industrial Electrolyzer | 62 Iron, 62 Wood, 32 Aluminum, 32 Glass, 26 Copper | 13 min | 1149 kJ |
| Industrial Chemical Thruster | 35 Iron, 35 Wood, 11 Copper, 2 Glass, 2 Aluminum | 5 min | 390 kJ |
| Hydrogen Thruster | 65 Iron, 65 Wood, 38 Aluminum, 28 Glass, 26 Copper | 13 min | 1196 kJ |
| Factory Control Terminal | 16 Glass, 13 Copper, 10 Iron, 10 Wood, 8 Aluminum | 3 min | 270 kJ |
| Industrial Fluid Dock | 37 Iron, 37 Wood, 14 Copper, 8 Glass, 4 Aluminum | 7 min | 500 kJ |
| All 0.9 research together | 653 Iron, 613 Wood, 298 Glass, 294 Aluminum, 281 Copper | 113 min | 9464 kJ |

## Checks

- No recipe needs its own product, directly or through others, so there is no way to make something from nothing.
- Nothing turns hydrogen, oxygen or ethanol back into power, so there is no free energy.
- All research and every part can be reached from an empty world with things that were already possible to make.
- The old machines stay useful: the industrial ones follow the same recipes four times as fast, but cost frames, motors and processing units.
