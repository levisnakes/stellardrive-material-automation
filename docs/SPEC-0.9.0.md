Material Automation 0.9.0 — The Industrial Revolution.

This is the final major content update before our intended 1.0.0 public release.

I want you to treat this as a complete game design and implementation specification. We are expanding Material Automation into a comprehensive industrial automation mod for StellarDrive.

You are responsible for implementing the machinery, resources, research, progression, models, interfaces, recipes, balancing, multiplayer support, testing, documentation, and release packaging.

Read the existing project and investigate the actual StellarDrive game assemblies before implementation.

Preserve the existing mod's functionality.

Do not simply implement disconnected machines. Everything in this update should contribute toward a cohesive survival progression system.

All numerical values below are initial gameplay balance targets. You may adjust them when actual game mechanics require it. Document significant changes and explain why.

All custom fluids, processing relationships and production quantities are abstract video game mechanics.

============================================================
SECTION 1 — OVERALL DESIGN PHILOSOPHY
============================================================

The main inspiration for this mod is the experience of playing Minecraft Create, Factorio, and other industrial automation games.

The player should constantly encounter engineering problems that can be solved through increasingly sophisticated automation.

The core gameplay loop should be:

1. Encounter a resource or production limitation.
2. Research machinery that helps solve it.
3. Gather materials to construct that machinery.
4. Integrate it into an existing factory.
5. Increase production capacity.
6. Encounter a new bottleneck.
7. Expand or redesign the factory.

Avoid adding machines that serve no meaningful purpose.

Avoid making every advanced machine a simple numerical upgrade.

Players should gradually progress from having a small harvesting vehicle to operating a massive industrial spacecraft with dedicated production lines, fluid storage, electrical systems, and automated manufacturing.

Important design principles:

- Automation should reward engineering.
- Larger factories should provide meaningful advantages.
- Every resource should have a continuing purpose.
- Existing technology should remain useful.
- Advanced engines should require advanced industry.
- Players should have reasons to visit other planets.
- Players should have reasons to build permanent factories.
- Players should have reasons to construct specialized ships.
- Progression should be noticeable through gameplay.
- Avoid artificial waiting and unnecessary grinding.
- Avoid excessively complicated interfaces.
- Preserve the visual identity of StellarDrive.

============================================================
SECTION 2 — VERIFIED GAME CONTEXT
============================================================

Previous investigations and playtesting established the following.

Verify these against the installed game before implementation.

VANILLA:

Wood Thruster:
- 3,000 thrust.
- Consumes wood.

Chemical Thruster:
- 7,800 thrust.
- Requires ethanol and oxygen.
- Has two interchangeable fluid input sockets.

Ethanol Distiller:
- Consumes wood.
- Requires 400 W.
- Produces ethanol.

Gas Intake:
- Collects atmospheric oxygen.
- Requires exposure to the atmosphere.
- Does not operate inside a sealed compartment.
- Does not collect oxygen in space.

Hydrogen:
- Appears in the game's item definitions as ID 106.
- Currently has no implemented gameplay use.

Electrolyzer:
- Exists in unfinished vanilla code.
- Currently consumes ice and 2,000 W to produce oxygen.
- Has only one fluid output.
- Cannot normally be constructed in the demo.

DEMO UNLOCK ALL:

- Introduces coal.
- Coal can replace wood in certain machines.
- Coal produces twice the ethanol of wood.
- Provides access to additional planetary resources.

EXISTING MATERIAL AUTOMATION CONTENT:

- Ship Drill
- Ship Saw
- Item Pipes
- Pipe Junction
- Auto-Feeder
- Sorter
- Laser Turret
- Trash Chute
- Stock Monitor
- Kiln
- Smelter
- Fuel Press
- Blast Thruster
- Charcoal
- Steel
- Star Fuel
- Laser Core
- Star Core

Preserve and integrate all of these.

During survival playtesting, I obtained chemical thrusters before researching charcoal.

This is an important progression observation.

Do not design the mod around the assumption that players will use charcoal propulsion before chemical propulsion.

Instead, make charcoal and steel essential industrial resources for improving chemical technology.

============================================================
SECTION 3 — PLANETARY PROGRESSION
============================================================

Use the existing planetary resource distribution.

OTRERA B — STARTING PLANET

Available:
- Normal starting resources.
- Trees.
- Atmospheric oxygen.
- Coal in the asteroid ring when supported.

Intended industrial purpose:
- Wood harvesting.
- Ethanol production.
- Atmospheric oxygen collection.
- Charcoal manufacturing.
- Basic steel production.
- Early automated manufacturing.

OTRERA A

Available:
- Aluminum.
- Coal.

Intended industrial purpose:
- Aluminum processing.
- Industrial coal supply.
- Lightweight alloy manufacturing.

OTRERA C

Available:
- Copper.
- Iron.

Intended industrial purpose:
- Large-scale mining.
- Steel production.
- Electrical components.
- Heavy manufacturing.

OTRERA C I

Available:
- Coal.
- Glass in craters.

Intended industrial purpose:
- Glass processing.
- Advanced industrial components.
- Coal extraction.

OTRERA D

Available:
- Ice and glass on the surface.
- Aluminum on mountain peaks.

Intended industrial purpose:
- Ice extraction.
- Hydrogen production.
- Oxygen production.
- Advanced propulsion manufacturing.
- Interplanetary refueling.

Do not add artificial ice sources to the starting planet.

The first successful expedition to Otrera d should be a major milestone.

Do not make entering Otrera d require hydrogen propulsion.

The player must be able to reach it using existing chemical propulsion or the new Industrial Chemical Thruster.

Avoid hardcoded planetary restrictions where resource availability naturally provides progression.

============================================================
SECTION 4 — INTENDED SURVIVAL PLAYTHROUGH
============================================================

STAGE 1 — MECHANIZATION
Approximate target: First 30 minutes.

The player starts on Otrera b.

They construct a basic vehicle and manually collect resources.

They discover the Automation build tab.

They construct:
- Ship Saw.
- Ship Drill.
- Storage chest.
- Item pipes.

They experience their first automated harvesting system.

Example:

Ship Saw -> Chest -> Wood Thruster

Their first major achievement should be a harvesting vehicle that can replenish its own fuel.

Do not make the introductory automation prohibitively expensive.

STAGE 2 — CHEMICAL PROPULSION
Approximate target: 30 minutes to 2 hours.

The player unlocks vanilla chemical propulsion.

They construct:
- Ethanol Distiller.
- Gas Intake.
- Chemical Thruster.
- Fluid tanks.
- Generator.

They connect the Ship Saw and storage to their ethanol production.

The player can now automatically manufacture fuel.

Their problems become:
- Slow ethanol production.
- Slow oxygen collection.
- Limited fluid storage.
- Running out of oxygen in space.
- Rising electrical demand.

These problems create demand for industrial technology.

STAGE 3 — INDUSTRIALIZATION
Approximate target: 2 to 4 hours.

The player researches:
- Charcoal.
- Steelmaking.
- Mechanical Manufacturing.

They build:
- Kilns.
- Smelters.
- Mechanical Presses.
- Wire Mills.
- Assemblers.

They begin producing:
- Steel plates.
- Copper wire.
- Mechanical components.
- Electric motors.
- Industrial frames.

Their factory now has multiple interdependent production lines.

The player should begin using:
- Sorters.
- Stock Monitors.
- Pipe Junctions.
- Dedicated storage.
- Signal automation.

STAGE 4 — INDUSTRIAL CHEMISTRY
Approximate target: 4 to 6 hours.

The player uses manufactured components to construct:
- Industrial Ethanol Distillers.
- Industrial Gas Intakes.
- Industrial Fluid Tanks.
- Industrial Chemical Thrusters.
- Industrial Generators.

Their ship becomes significantly faster and more capable.

They gain the ability to transport substantially more materials.

They should begin preparing for interplanetary travel.

STAGE 5 — ADVANCED MANUFACTURING
Approximate target: 6 to 9 hours.

The player expands their operation.

They construct:
- Alloy Foundry.
- Industrial Assemblers.
- Circuit manufacturing lines.
- Factory Control Terminal.

They automate production of:
- Lightweight Alloy.
- Reinforced Glass.
- Circuit Boards.
- Processing Units.
- Advanced Industrial Frames.

The player prepares to establish operations on Otrera d.

STAGE 6 — THE HYDROGEN AGE
Approximate target: 9 to 12 hours.

The player reaches Otrera d.

They establish:
- Automated ice mining.
- Ice storage.
- Electrolyzers.
- Hydrogen storage.
- Oxygen storage.
- Hydrogen propulsion.

Their main engineering challenge becomes sustaining a large industrial electrical demand.

The player can now replenish oxygen away from atmospheric planets using stored ice.

STAGE 7 — INDUSTRIAL ENDGAME
Approximate target: 12+ hours.

The player builds:
- Industrial Electrolyzers.
- Large industrial storage systems.
- Dedicated refueling facilities.
- Advanced generators.
- Multiple Hydrogen Thrusters.
- Centralized factory monitoring.
- Automated manufacturing lines.

Their final achievement is a self-sufficient industrial mothership capable of processing gathered resources into the components and fuels necessary to sustain its operation.

These times are design targets, not mandatory timers.

============================================================
SECTION 5 — NEW MANUFACTURED MATERIALS
============================================================

Introduce the following new inventory items.

Use stable, namespaced identifiers.

Inspect existing registrations and reserve IDs safely to avoid conflicts.

Every item must have:
- A recognizable custom icon.
- A readable name.
- A short description.
- Appropriate stack size.
- Full item pipe compatibility.
- Sorter compatibility.
- Stock Monitor compatibility.
- Multiplayer synchronization.
- Save compatibility.

------------------------------------------------------------
STEEL PLATE
------------------------------------------------------------

Manufactured by:
Mechanical Press.

Recipe:
1 Steel -> 2 Steel Plates.

Processing time:
3 seconds.

Purpose:
- Industrial machinery.
- Industrial tanks.
- Engine construction.
- Industrial frames.

------------------------------------------------------------
COPPER WIRE
------------------------------------------------------------

Manufactured by:
Wire Mill.

Recipe:
1 Copper -> 4 Copper Wire.

Processing time:
3 seconds.

Purpose:
- Electric motors.
- Circuit boards.
- Generators.
- Electrical machinery.

------------------------------------------------------------
MECHANICAL COMPONENT
------------------------------------------------------------

Manufactured by:
Assembler.

Recipe:
2 Steel Plates.
1 Copper.

Output:
2 Mechanical Components.

Processing time:
5 seconds.

Purpose:
- Mechanical machinery.
- Industrial frames.
- Pumps.
- Distillers.
- Engine components.

------------------------------------------------------------
ELECTRIC MOTOR
------------------------------------------------------------

Manufactured by:
Assembler.

Recipe:
4 Copper Wire.
2 Steel Plates.
1 Mechanical Component.

Output:
1 Electric Motor.

Processing time:
8 seconds.

Purpose:
- Industrial machinery.
- Pumps.
- Compressors.
- Advanced generators.

------------------------------------------------------------
INDUSTRIAL FRAME
------------------------------------------------------------

Manufactured by:
Assembler.

Recipe:
6 Steel Plates.
2 Mechanical Components.

Output:
1 Industrial Frame.

Processing time:
10 seconds.

Purpose:
- Foundation of industrial machinery.
- Industrial chemical engines.
- Industrial storage.
- Heavy manufacturing.

------------------------------------------------------------
REINFORCED GLASS
------------------------------------------------------------

Manufactured by:
Alloy Foundry.

Recipe:
4 Glass.
1 Steel Plate.

Output:
2 Reinforced Glass.

Processing time:
6 seconds.

Purpose:
- Advanced fluid tanks.
- Electrolyzers.
- Factory terminals.
- Advanced machinery.

------------------------------------------------------------
LIGHTWEIGHT ALLOY
------------------------------------------------------------

Manufactured by:
Alloy Foundry.

Recipe:
3 Aluminum.
1 Steel.

Output:
2 Lightweight Alloy.

Processing time:
8 seconds.

Purpose:
- Hydrogen Thrusters.
- Advanced machinery.
- Advanced Industrial Frames.
- Lightweight storage equipment.

------------------------------------------------------------
CIRCUIT BOARD
------------------------------------------------------------

Manufactured by:
Assembler.

Recipe:
4 Copper Wire.
1 Glass.
1 Aluminum.

Output:
1 Circuit Board.

Processing time:
6 seconds.

Purpose:
- Factory Control Terminal.
- Advanced fluid automation.
- Processing Units.
- Advanced machinery.

------------------------------------------------------------
PROCESSING UNIT
------------------------------------------------------------

Manufactured by:
Assembler.

Recipe:
2 Circuit Boards.
4 Copper Wire.
1 Reinforced Glass.

Output:
1 Processing Unit.

Processing time:
12 seconds.

Purpose:
- Advanced industrial automation.
- Industrial Electrolyzers.
- Hydrogen Thrusters.
- Factory monitoring equipment.

------------------------------------------------------------
ADVANCED INDUSTRIAL FRAME
------------------------------------------------------------

Manufactured by:
Assembler.

Recipe:
1 Industrial Frame.
4 Lightweight Alloy.
2 Electric Motors.

Output:
1 Advanced Industrial Frame.

Processing time:
15 seconds.

Purpose:
- Endgame machinery.
- Industrial Electrolyzers.
- Hydrogen Thrusters.
- Advanced generators.

============================================================
SECTION 6 — MECHANICAL MANUFACTURING MACHINES
============================================================

All processing machinery must support the existing Material Automation item network.

Machines should pull their ingredients automatically.

Machines should automatically export finished products.

Each machine should include:
- Ingredient inventory.
- Output inventory.
- Progress bar.
- Production status.
- Power status.
- Signal input.
- Item pipe connectivity.
- Configurable maximum production quantity.
- Missing ingredient indicators.
- Recipe selection when applicable.

Avoid requiring manual item transfer after a production line has been automated.

------------------------------------------------------------
6.1 MECHANICAL PRESS
------------------------------------------------------------

Purpose:
Manufacture steel plates.

Construction cost:
6 Steel.
4 Iron.
2 Copper.

Power:
1,000 W.

Recipe:
Steel -> Steel Plates.

Visual design:
A compact industrial hydraulic-style press with an animated upper pressing head, heavy metal base, and visible work surface.

Animation:
The pressing head lowers during production and rises when the cycle completes.

Do not animate when unpowered or idle.

Unlock:
Mechanical Manufacturing.

------------------------------------------------------------
6.2 WIRE MILL
------------------------------------------------------------

Purpose:
Manufacture copper wire.

Construction cost:
4 Steel.
4 Copper.
2 Iron.

Power:
800 W.

Visual design:
Two rotating rollers with a copper-colored spool.

Animation:
Rollers rotate during production.

Unlock:
Mechanical Manufacturing.

------------------------------------------------------------
6.3 ASSEMBLER
------------------------------------------------------------

Purpose:
Automatically manufacture intermediate components.

Construction cost:
8 Steel.
6 Copper.
4 Steel Plates.
4 Copper Wire.

Power:
1,500 W.

Recipes:
- Mechanical Components.
- Electric Motors.
- Industrial Frames.
- Circuit Boards.
- Processing Units.
- Advanced Industrial Frames.

Advanced recipes remain locked until their corresponding research is completed.

The Assembler must be constructible without requiring an item produced by another Assembler.

Visual design:
Enclosed industrial workbench with mechanical tools, an internal work surface, and small illuminated status indicators.

Interface:
- Recipe list.
- Search or category filtering if necessary.
- Required ingredients.
- Current ingredient quantities.
- Output item preview.
- Progress.
- Production target.
- Current status.

Allow players to construct multiple Assemblers and dedicate each to a specific component.

Avoid a single Assembler automatically switching through the entire manufacturing chain.

Players should design dedicated production lines.

------------------------------------------------------------
6.4 ALLOY FOUNDRY
------------------------------------------------------------

Purpose:
Manufacture advanced materials.

Construction cost:
2 Industrial Frames.
4 Steel Plates.
2 Electric Motors.
6 Glass.

Power:
3,000 W.

Recipes:
- Reinforced Glass.
- Lightweight Alloy.

Visual design:
A heavy enclosed furnace with a glowing interior, industrial supports, and heat-resistant panels.

Animation:
Interior glows during operation.

Unlock:
Advanced Materials.

------------------------------------------------------------
6.5 INDUSTRIAL ASSEMBLER
------------------------------------------------------------

Purpose:
High-throughput manufacturing.

Construction cost:
3 Industrial Frames.
8 Lightweight Alloy.
4 Electric Motors.
2 Processing Units.

Power:
5,000 W.

Performance:
Four times basic Assembler production speed.

Supports every unlocked standard Assembler recipe.

Additional features:
- Larger internal inventory.
- Improved input buffers.
- Higher output capacity.
- Configurable production limits.
- Accurate rate display.

Visual design:
Larger enclosed production machine with multiple moving tools.

Unlock:
Mass Production.

------------------------------------------------------------
6.6 INDUSTRIAL SMELTER
------------------------------------------------------------

Purpose:
Large-scale steel and advanced material production.

Construction cost:
2 Industrial Frames.
8 Steel Plates.
2 Electric Motors.
4 Glass.

Power:
6,000 W.

Performance:
Four times standard Smelter throughput.

Preserve every existing Smelter recipe, including laser cores where appropriate.

Do not produce locked research recipes.

Unlock:
Mass Production.

------------------------------------------------------------
6.7 INDUSTRIAL KILN
------------------------------------------------------------

Purpose:
Large-scale charcoal production.

Construction cost:
1 Industrial Frame.
8 Steel Plates.
4 Iron.

Power:
500 W for automated machinery.

Performance:
Four times standard Kiln throughput.

Preserve the existing wood reserve system.

Allow configurable minimum wood reserves.

Visual design:
Large industrial furnace with several internal glowing chambers.

Unlock:
Mass Production.

============================================================
SECTION 7 — INDUSTRIAL POWER GENERATION
============================================================

The new machinery will create a considerably larger electrical demand.

Players should not need to place dozens of identical starter generators to operate a moderate factory.

------------------------------------------------------------
7.1 INDUSTRIAL GENERATOR
------------------------------------------------------------

Construction cost:
2 Industrial Frames.
3 Electric Motors.
12 Copper Wire.
8 Steel Plates.

Fuel compatibility:
- Wood.
- Charcoal.
- Coal when available.
- Star Fuel where supported.

Initial gameplay output targets:

Wood:
12,000 W.

Charcoal:
20,000 W.

Coal:
20,000 W.

Star Fuel:
35,000 W.

Balance fuel consumption against the existing generator.

The machine should provide greater generation density and a modest efficiency improvement.

Support:
- Existing Auto-Feeders.
- Item pipes.
- Configurable fuel preferences.
- Automatic operation where supported.
- Fuel reserve display.
- Electrical output display.

Visual design:
A large industrial generator with rotating machinery, metal casing, and animated operation.

Unlock:
Industrial Power.

Do not allow energy generation without fuel.

Do not allow self-sustaining infinite energy loops.

============================================================
SECTION 8 — FLUID INFRASTRUCTURE
============================================================

Use StellarDrive's existing fluid network.

Do not create an entirely separate fluid system unless the existing API makes integration genuinely impossible.

Custom fluids must work with appropriate pipes, storage, save systems, and multiplayer synchronization.

------------------------------------------------------------
8.1 INDUSTRIAL ETHANOL DISTILLER
------------------------------------------------------------

Construction cost:
1 Industrial Frame.
2 Electric Motors.
6 Steel Plates.
4 Glass.

Power:
1,400 W.

Performance:
Four times the vanilla Ethanol Distiller throughput.

Inputs:
- Wood.
- Coal where supported.

Outputs:
- Ethanol.

Preserve vanilla input yields unless a documented balance change is necessary.

Features:
- Automatic item pipe input.
- Existing Auto-Feeder compatibility.
- Signal control.
- Production limit configuration.
- Fluid output status.
- Estimated production per minute.

Visual design:
Industrial processing machine with cylindrical tanks, visible connecting pipes, and a small inspection panel.

Unlock:
Industrial Fluid Handling.

------------------------------------------------------------
8.2 INDUSTRIAL GAS INTAKE
------------------------------------------------------------

Construction cost:
1 Industrial Frame.
2 Electric Motors.
4 Steel Plates.
4 Copper Wire.

Power:
1,000 W.

Performance:
Five times vanilla oxygen collection rate.

Requirements:
- Must obey vanilla atmospheric checks.
- Must require valid external exposure.
- Must not generate oxygen in space.
- Must not generate oxygen inside sealed compartments.

Visual design:
A large intake grille with animated internal fan blades.

Status messages:
- Collecting oxygen.
- No atmosphere.
- Intake obstructed.
- Insufficient power.
- Storage full.
- Disabled by signal.

Unlock:
Industrial Fluid Handling.

------------------------------------------------------------
8.3 INDUSTRIAL FLUID TANK
------------------------------------------------------------

Construction cost:
1 Industrial Frame.
8 Steel Plates.
4 Glass.

Capacity:
Five times vanilla fluid tank capacity.

Fluid sockets:
Four where physically and technically supported.

Features:
- Stores one compatible fluid at a time.
- Display actual stored quantity.
- Display maximum capacity.
- Display percentage.
- Visual fluid-level indicator.
- Custom fluid support.
- Prevent incompatible fluid mixing.
- Preserve contents across save/reload.

Visual design:
A large cylindrical industrial tank with metal reinforcing bands and visible fill-level indicators.

Unlock:
Industrial Fluid Handling.

------------------------------------------------------------
8.4 ADVANCED FLUID TANK
------------------------------------------------------------

Construction cost:
2 Industrial Frames.
8 Lightweight Alloy.
6 Reinforced Glass.
1 Processing Unit.

Capacity:
Fifteen times vanilla fluid tank capacity as an initial target.

Features:
- Multiple fluid sockets.
- Improved storage-to-mass ratio.
- Integrated signal output for storage thresholds.
- Accurate remaining capacity display.

This should be expensive enough that Industrial Fluid Tanks remain useful.

Unlock:
Advanced Fluid Storage.

------------------------------------------------------------
8.5 FLUID STOCK MONITOR
------------------------------------------------------------

Construction cost:
2 Steel Plates.
1 Circuit Board.
2 Copper Wire.

Power:
Minimal or none, consistent with the existing Stock Monitor.

Function:
Monitor stored fluid on the connected fluid network.

Configuration:
- Selected fluid.
- Signal ON below threshold.
- Signal OFF above threshold.
- Quantity or percentage mode.

Example:
Turn an Electrolyzer on when oxygen falls below 30%.
Turn it off when oxygen reaches 90%.

Use hysteresis.

Show the current network quantity and signal state.

Unlock:
Fluid Automation.

------------------------------------------------------------
8.6 FLUID VALVE
------------------------------------------------------------

Construction cost:
2 Steel Plates.
1 Mechanical Component.
2 Copper Wire.

Function:
Open or close a fluid connection through a signal.

Modes:
- Normally open.
- Normally closed.
- Manual control.

Requirements:
- No fluid duplication.
- No fluid loss.
- No transfer through a closed valve.
- Accurate multiplayer state.
- Clear visual indication.

Unlock:
Fluid Automation.

------------------------------------------------------------
8.7 FLOW METER
------------------------------------------------------------

Construction cost:
2 Steel Plates.
1 Circuit Board.
2 Glass.

Function:
Display accurate fluid telemetry.

Show:
- Current fluid.
- Transfer rate.
- Average transfer rate.
- Connected storage where measurable.
- Estimated time until empty.

Do not display fake flow statistics.

If actual transfer events cannot be measured, report measured inventory change and label it as net change.

Unlock:
Fluid Automation.

============================================================
SECTION 9 — HYDROGEN INDUSTRY
============================================================

This is the centerpiece of the update.

Investigate the unused vanilla hydrogen definition.

Reuse it only if it supports correct fluid behavior, storage, synchronization, and persistence.

Otherwise register a safe custom hydrogen fluid without breaking vanilla IDs.

------------------------------------------------------------
9.1 ELECTROLYZER
------------------------------------------------------------

Construction cost:
2 Industrial Frames.
2 Electric Motors.
4 Reinforced Glass.
8 Copper Wire.
2 Circuit Boards.

Power:
2,000 W.

Input:
Ice.

Outputs:
Hydrogen.
Oxygen.

Initial abstract game recipe:
1 Ice -> 2 Hydrogen units and 1 Oxygen unit.

Initial cycle:
1 second at full power.

Adjust these abstract units to match the game's fluid implementation and intended gameplay balance.

Features:
- Ice inventory.
- Automatic ice input through item pipes.
- Existing Auto-Feeder support.
- Two separate fluid output sockets.
- Dedicated hydrogen output.
- Dedicated oxygen output.
- Signal input.
- Power input.
- Visible progress.
- Independent fluid output indicators.

Default behavior:
If either output has no remaining capacity, pause production.

Optional behavior:
Allow the player to explicitly enable discarding an unwanted output through a clearly labeled configuration option.

Never silently delete resources.

Allow players to use this machine solely for oxygen production when deliberately configured.

Visual design:
Two distinct production columns connected to a central machinery housing.

Use different visual indicators for each output.

Unlock:
Electrolysis.

The Electrolyzer must be constructible before the player possesses hydrogen.

------------------------------------------------------------
9.2 INDUSTRIAL ELECTROLYZER
------------------------------------------------------------

Construction cost:
2 Advanced Industrial Frames.
4 Electric Motors.
4 Processing Units.
8 Reinforced Glass.
8 Lightweight Alloy.

Power:
7,000 W.

Performance:
Four times standard Electrolyzer throughput.

Features:
- Increased internal inventory.
- Larger output buffers.
- Independent output monitoring.
- Improved power efficiency.
- Configurable stock targets.
- Signal automation.
- Accurate production statistics.

Visual design:
A large industrial processing machine with multiple parallel chambers and visible operation indicators.

Unlock:
Industrial Electrolysis.

This should be a late-game machine intended for large refueling facilities and industrial motherships.

============================================================
SECTION 10 — PROPULSION PROGRESSION
============================================================

Retain existing vanilla and Material Automation thrusters.

The initial progression should be:

Wood Thruster:
3,000 thrust.

Charcoal-powered Wood Thruster:
4,500 thrust.

Chemical Thruster:
7,800 thrust.

Charcoal-powered Blast Thruster:
9,000 thrust.

Industrial Chemical Thruster:
15,000 thrust.

Hydrogen Thruster:
25,000 thrust.

Verify existing Star Fuel performance and ensure it has a meaningful advantage or specialization.

Each propulsion method should have a reason to exist.

Wood:
Cheap starting propulsion.

Charcoal:
Simple automated solid propulsion.

Chemical:
Accessible high-performance early propulsion.

Blast:
Reliable heavy solid-fuel propulsion.

Industrial Chemical:
Interplanetary cargo and exploration.

Hydrogen:
Advanced industrial spacecraft.

------------------------------------------------------------
10.1 INDUSTRIAL CHEMICAL THRUSTER
------------------------------------------------------------

Construction cost:
2 Industrial Frames.
3 Electric Motors.
10 Steel Plates.
8 Copper Wire.
2 Circuit Boards.

Thrust:
15,000.

Fuel:
Vanilla ethanol and oxygen.

Performance target:
Approximately twice vanilla chemical thrust with a meaningful improvement in thrust per unit of fuel.

Initial fuel consumption target:
Approximately 1.6 times the vanilla Chemical Thruster at equivalent full throttle.

Adjust after inspecting vanilla consumption.

Requirements:
- Two interchangeable fluid sockets.
- Compatible with existing ethanol and oxygen.
- Full standard ship controls.
- Correct throttle scaling.
- Correct reverse and directional control where applicable.
- Proper attachment and rotation.
- Multiplayer synchronization.
- No thrust without sufficient fuel.

Visual design:
- Larger industrial engine housing.
- Reinforced exterior.
- Detailed nozzle.
- Distinct blue-orange exhaust.
- Visible throttle-dependent effects.
- Clear distinction from the vanilla engine.

Unlock:
Industrial Chemical Propulsion.

Players must be able to construct this before reaching Otrera d.

------------------------------------------------------------
10.2 HYDROGEN THRUSTER
------------------------------------------------------------

Construction cost:
2 Advanced Industrial Frames.
4 Electric Motors.
4 Processing Units.
12 Lightweight Alloy.
6 Reinforced Glass.

Thrust:
25,000.

Fuel:
Hydrogen and oxygen.

Gameplay balance target:
One standard Electrolyzer should support approximately one Hydrogen Thruster at sustained full output under ideal conditions.

One Industrial Electrolyzer should support approximately four.

Treat this as an abstract resource-balancing target.

Requirements:
- Two interchangeable fluid sockets.
- Both required fluids must be available.
- No operation with ethanol.
- No operation using a single fluid.
- Smooth throttle-dependent consumption.
- Standard ship controls.
- Proper multiplayer synchronization.
- Accurate remaining fuel information.
- Correct engine sound behavior.

Visual design:
- Distinct advanced engine geometry.
- Clean metallic construction.
- Pale cyan accents.
- Long, narrow blue-white exhaust.
- Throttle-responsive exhaust intensity.
- Visually recognizable from a distance.

Unlock:
Hydrogen Propulsion.

This is the ultimate propulsion technology for version 0.9.0.

Do not add a higher propulsion tier during this update.

============================================================
SECTION 11 — INDUSTRIAL ITEM STORAGE
============================================================

------------------------------------------------------------
11.1 INDUSTRIAL STORAGE SILO
------------------------------------------------------------

Construction cost:
1 Industrial Frame.
10 Steel Plates.
4 Mechanical Components.

Purpose:
Store large quantities of one selected material.

Initial capacity target:
2,000 individual items.

Features:
- Item pipe connections.
- Configurable item filter.
- Automatic input and output.
- Visible stored item icon.
- Stored quantity display.
- Fullness indicator.
- Stock Monitor compatibility.
- Sorter compatibility.
- Factory Terminal compatibility.

Avoid implementing this as thousands of individual inventory slots.

Investigate efficient aggregate storage supported by the game.

Ensure the stored resources cannot be duplicated by removing or destroying the machine.

Unlock:
Industrial Storage.

------------------------------------------------------------
11.2 PRIORITY SPLITTER
------------------------------------------------------------

Construction cost:
4 Steel Plates.
2 Mechanical Components.
1 Circuit Board.

Purpose:
Prioritize material distribution.

Sockets:
- Input.
- Primary output.
- Secondary output.

Modes:
- Fill primary first.
- Alternate evenly.
- Overflow to secondary.
- Configurable reserve quantity.

Example:
Supply wood to ethanol production first and send remaining wood to charcoal production.

Another example:
Keep 100 charcoal available for generators before supplying the Smelter.

Support configurable material filtering where practical.

Unlock:
Advanced Logistics.

============================================================
SECTION 12 — FACTORY CONTROL TERMINAL
============================================================

This is one of the flagship features of the release.

Create a physical Factory Control Terminal that the player can place inside a cockpit, factory control room, or industrial base.

Construction cost:
1 Industrial Frame.
2 Processing Units.
4 Circuit Boards.
2 Reinforced Glass.
8 Copper Wire.

Power:
250 W.

Unlock:
Factory Management.

Visual design:
- Physical computer console.
- Angled display surface.
- Metal housing.
- Dark display.
- Subtle illuminated controls.
- Native StellarDrive visual style.

The player should interact with it using the normal machine interaction method.

The interface should be larger than a standard machine menu.

------------------------------------------------------------
TAB 1 — OVERVIEW
------------------------------------------------------------

Display summary cards:

- Connected machines.
- Active machines.
- Idle machines.
- Blocked machines.
- Item storage utilization.
- Fluid storage utilization.
- Available power.
- Current power demand.

Display active warnings:

Examples:
- 3 machines waiting for steel.
- Hydrogen storage full.
- Oxygen supply below 20%.
- Electrical demand exceeds supply.
- Charcoal consumption exceeds production.
- Ice inventory empty.

Allow selecting a warning to inspect the affected machine where possible.

------------------------------------------------------------
TAB 2 — MATERIALS
------------------------------------------------------------

Display a sortable table.

Columns:
- Item icon.
- Item name.
- Stored quantity.
- Production per minute.
- Consumption per minute.
- Net change.
- Estimated depletion time.

Example:

Wood       1,240   +120   -80   +40
Charcoal     350    +30   -45   -15
Steel        142    +20   -10   +10

Include:
- Search bar.
- Sort options.
- Low-stock indicators.
- Optional configurable warning thresholds.

------------------------------------------------------------
TAB 3 — FLUIDS
------------------------------------------------------------

Display:
- Ethanol.
- Oxygen.
- Hydrogen.
- Other compatible fluids.

Each fluid should show:
- Text label.
- Stored quantity.
- Maximum capacity.
- Fill percentage.
- Production rate.
- Consumption rate.
- Estimated depletion time.
- Horizontal fill bar.

Use consistent fluid colors.

------------------------------------------------------------
TAB 4 — MACHINES
------------------------------------------------------------

Display each connected machine.

Show:
- Machine type.
- Current recipe.
- Operating status.
- Production rate.
- Power demand.
- Missing ingredients.
- Output blockage.

Allow filtering:
- All.
- Running.
- Idle.
- Blocked.
- Unpowered.

If technically feasible, allow authorized players to open the existing machine configuration interface remotely.

------------------------------------------------------------
TAB 5 — PRODUCTION STATISTICS
------------------------------------------------------------

Display actual recorded production history.

Time ranges:
- Last minute.
- Last five minutes.
- Last fifteen minutes.

Allow selecting materials or fluids.

Show a line graph for:
- Production.
- Consumption.
- Storage quantities.

Use bounded history buffers.

Do not retain unlimited data.

Do not generate fake graph values.

------------------------------------------------------------
TERMINAL IMPLEMENTATION REQUIREMENTS
------------------------------------------------------------

Respect actual item and fluid network boundaries.

Investigate how best to connect the terminal to the networks.

Do not accidentally merge separated networks.

Do not count the same inventory twice when a pipe network contains loops.

Do not include unrelated ships or inaccessible storage.

Avoid continuously scanning every part every frame.

Cache topology and invalidate caches when connections change.

Refresh visible statistics at a sensible interval.

The terminal must remain usable on large factories.

============================================================
SECTION 13 — INDUSTRIAL FLUID DOCK
============================================================

Investigate the feasibility of creating a physical fluid docking system for separate ships.

This is a highly desirable feature but must not compromise stability.

Construction cost:
2 Industrial Frames.
4 Electric Motors.
2 Processing Units.
8 Steel Plates.

Purpose:
Allow refueling between ships and industrial bases.

Example:
A player returns from mining, docks their ship at a planetary refinery, and automatically fills ethanol and oxygen tanks.

Features:
- Physical connection requirement.
- Configurable import/export.
- Fluid whitelist.
- Minimum reserve.
- Maximum destination fill percentage.
- Transfer rate display.
- Automatic disconnect protection.
- Visible connected status.

Prevent:
- Duplication.
- Unauthorized transfer.
- Interacting with unrelated nearby ships.
- Transfer after disconnect.
- Transfer from unloaded ships.

Do not implement arbitrary wireless inventory transfer as a substitute.

If the game does not support dependable physical docking detection, defer this feature and document what is missing.

============================================================
SECTION 14 — RESEARCH TREE
============================================================

Integrate the new content into the existing research system.

Do not simply unlock everything with Steelmaking.

Create meaningful separate research nodes.

Use actual StellarDrive research mechanics and appropriately scaled research costs.

PROPOSED TREE:

BASIC AUTOMATION
Existing starter harvesting machinery.

ITEM PIPES
Existing automation network.

CHARCOAL
Requires Item Pipes.
Unlocks Kiln and Charcoal.

STEELMAKING
Requires Charcoal.
Unlocks Smelter and Steel.

MECHANICAL MANUFACTURING
Requires Steelmaking.
Unlocks:
- Mechanical Press.
- Wire Mill.
- Assembler.
- Steel Plates.
- Copper Wire.
- Mechanical Components.
- Electric Motors.
- Industrial Frames.

INDUSTRIAL POWER
Requires Mechanical Manufacturing.
Unlocks Industrial Generator.

INDUSTRIAL STORAGE
Requires Mechanical Manufacturing.
Unlocks Industrial Storage Silo.

INDUSTRIAL FLUID HANDLING
Requires Mechanical Manufacturing.
Unlocks:
- Industrial Ethanol Distiller.
- Industrial Gas Intake.
- Industrial Fluid Tank.

ELECTRONICS
Requires Mechanical Manufacturing.
Unlocks Circuit Boards.

FLUID AUTOMATION
Requires Electronics and Industrial Fluid Handling.
Unlocks:
- Fluid Stock Monitor.
- Fluid Valve.
- Flow Meter.

ADVANCED LOGISTICS
Requires Electronics and existing Stock Control.
Unlocks Priority Splitter.

INDUSTRIAL CHEMICAL PROPULSION
Requires Electronics and Industrial Fluid Handling.
Unlocks Industrial Chemical Thruster.

ADVANCED MATERIALS
Requires Mechanical Manufacturing.
Unlocks:
- Alloy Foundry.
- Reinforced Glass.
- Lightweight Alloy.

ADVANCED ELECTRONICS
Requires Electronics and Advanced Materials.
Unlocks:
- Processing Units.
- Advanced Industrial Frames.

FACTORY MANAGEMENT
Requires Advanced Electronics.
Unlocks Factory Control Terminal.

MASS PRODUCTION
Requires Advanced Electronics and Industrial Power.
Unlocks:
- Industrial Kiln.
- Industrial Smelter.
- Industrial Assembler.

ADVANCED FLUID STORAGE
Requires Advanced Materials and Advanced Electronics.
Unlocks Advanced Fluid Tank.

ELECTROLYSIS
Requires Advanced Materials and Industrial Fluid Handling.
Unlocks:
- Electrolyzer.
- Hydrogen production.

HYDROGEN PROPULSION
Requires Electrolysis and Advanced Electronics.
Unlocks Hydrogen Thruster.

INDUSTRIAL ELECTROLYSIS
Requires Hydrogen Propulsion and Mass Production.
Unlocks Industrial Electrolyzer.

INDUSTRIAL DOCKING
Requires Factory Management and Advanced Fluid Storage.
Unlocks Fluid Dock if implemented.

Preserve existing research paths for:
- Laser Mining.
- Laser Core.
- Star Core.
- Blast Thruster.
- Star Fuel.

Review all dependencies for circular requirements.

============================================================
SECTION 15 — EXAMPLE FACTORIES THAT MUST BE POSSIBLE
============================================================

The following systems are gameplay acceptance criteria.

FACTORY A — AUTOMATIC STEEL PRODUCTION

Ship Saw supplies wood.
Kiln produces charcoal.
Ship Drill supplies iron.
Smelter consumes iron and charcoal.
Finished steel enters storage.
Stock Monitor stops steel production at the configured limit.

FACTORY B — AUTOMATIC ENGINE COMPONENTS

Steel enters Mechanical Press.
Copper enters Wire Mill.
Assembler produces Mechanical Components.
Second Assembler produces Electric Motors.
Third Assembler produces Industrial Frames.

All machines receive their ingredients automatically.

FACTORY C — PLANETARY REFUELING STATION

Ship Saw supplies wood.
Industrial Distiller produces ethanol.
Industrial Gas Intake supplies oxygen.
Industrial Generator powers machinery.
Industrial Fluid Tanks store both fluids.
Fluid Stock Monitors manage production.

FACTORY D — ICE PLANET REFINERY

Laser Turrets mine ice.
Item pipes transport ice into storage.
Electrolyzers receive ice automatically.
Hydrogen and oxygen enter separate tanks.
Hydrogen Thrusters consume both fluids.

FACTORY E — INDUSTRIAL MOTHERSHIP

Multiple industrial production lines.
Centralized item storage.
Centralized fluid storage.
Advanced electrical generation.
Automated manufacturing.
Hydrogen propulsion.
Factory Control Terminal.
Production monitoring.
Automatic production limits.

The player should be able to operate these systems without constantly manually moving materials.

============================================================
SECTION 16 — VISUAL DESIGN AND POLISH
============================================================

Every new machine should look intentional.

Match the existing StellarDrive art style.

Do not create a collection of identical boxes with different colors.

Use recognizable shapes based on machine function.

Examples:

Mechanical Press:
Moving pressing head.

Wire Mill:
Rotating wire spool.

Assembler:
Moving mechanical tools.

Alloy Foundry:
Glowing furnace interior.

Industrial Generator:
Rotating generator assembly.

Industrial Gas Intake:
Spinning intake fan.

Electrolyzer:
Distinct twin processing chambers.

Fluid Tank:
Large cylindrical vessel.

Factory Terminal:
Angled computer display.

Industrial Chemical Thruster:
Reinforced engine housing.

Hydrogen Thruster:
Advanced engine housing with cyan visual accents.

All machines should have appropriate:
- Build icons.
- Selection previews.
- Collision geometry.
- Attachment rules.
- Socket positions.
- Rotation behavior.
- Interaction bounds.
- Tooltips.
- Status feedback.

Add small functional status lights where appropriate:

Green — Running.
Yellow — Waiting for ingredients.
Red — Output blocked.
Blue — Insufficient power.
White — Idle.
Off — Disabled.

Keep effects optimized.

Reuse the existing content generation workflow where appropriate.

Do not introduce unnecessary external dependencies.

============================================================
SECTION 17 — QUALITY OF LIFE
============================================================

Improve existing and new machine interfaces.

Players should always understand why a machine is not working.

Avoid generic messages like "Not working."

Use specific messages:

- Waiting for 2 Steel Plates.
- Missing 4 Copper Wire.
- Output storage full.
- Requires another 800 W.
- Oxygen output blocked.
- No connected item storage.
- Disabled by signal.
- Production target reached.
- No atmosphere detected.
- Waiting for ice.

Display the following where relevant:

- Recipe duration.
- Production per minute.
- Required power.
- Current supplied power.
- Required materials.
- Current materials.
- Production progress.
- Connected storage.
- Configured production target.

Add informative build menu descriptions explaining how to use each machine.

Organize the Automation build menu into categories where the game permits:

- Harvesting.
- Logistics.
- Processing.
- Manufacturing.
- Power.
- Fluids.
- Propulsion.
- Monitoring.

============================================================
SECTION 18 — BALANCING AND ECONOMY
============================================================

Perform a complete balance review.

The preceding numbers are initial targets.

Calculate actual production requirements.

Examples:

How many Kilns are needed to sustain one Smelter?

How many Mechanical Presses are needed to sustain an Electric Motor production line?

How many Wire Mills are needed to sustain a Circuit Board production line?

How many Industrial Distillers are needed to sustain an Industrial Chemical Thruster?

How long does a full Industrial Fluid Tank last at full throttle?

How much ice is consumed during an extended hydrogen-powered expedition?

How many generators are required to sustain an automatic hydrogen refinery?

What are the total raw material costs of:
- One Industrial Chemical Thruster.
- One Electrolyzer.
- One Hydrogen Thruster.
- One Industrial Electrolyzer.
- One Factory Control Terminal.

Create a complete dependency and cost report.

Calculate using the implemented recipes rather than guesses.

Avoid:
- Exponential crafting costs.
- Infinite production loops.
- Free energy loops.
- Unreachable technology.
- Pointless machinery.
- Excessive idle waiting.
- Excessive power requirements.
- Making existing machines immediately obsolete.

A player should experience a noticeable benefit after completing each major research branch.

============================================================
SECTION 19 — MULTIPLAYER, SAVES AND RELIABILITY
============================================================

This must work in multiplayer.

Follow the existing Material Automation architecture.

Requirements:

- Server-authoritative resource processing.
- Server-authoritative fluid consumption.
- Server-authoritative production.
- No client-created resources.
- Correct machine configuration synchronization.
- Correct behavior for joining players.
- Correct machine animation synchronization.
- Correct behavior after reconnecting.
- Correct behavior after server restart.
- Correct handling of mismatched mod versions.
- Correct handling of players without the mod.
- No duplicated inventories.
- No duplicated fluid storage.
- No resource loss during partial transfers.
- No background processing on destroyed machines.
- No stale network references after disconnection.

Preserve existing item and part identifiers.

Do not reuse previously assigned identifiers for different content.

Create backups before changes that could affect compatibility.

Do not test destructive operations on my primary survival saves.

============================================================
SECTION 20 — PERFORMANCE REQUIREMENTS
============================================================

Large factories must remain playable.

Optimize:
- Item network traversal.
- Fluid network traversal.
- Production updates.
- Machine animation.
- Terminal statistics.
- Multiplayer messages.
- Storage searches.

Avoid:
- Full ship scans every frame.
- Unbounded production history.
- Repeated network allocations.
- Excessive particle systems.
- Updating distant visual effects unnecessarily.
- Sending identical network data repeatedly.

Create appropriate performance tests for:

- 10 machines.
- 50 machines.
- 100 machines.
- 250 machines.

Measure actual performance where possible.

Distinguish simulated logic benchmarks from real in-game performance.

============================================================
SECTION 21 — TESTING REQUIREMENTS
============================================================

Expand the existing test suite.

Include at minimum:

- Every new recipe.
- Every new construction cost.
- Research reachability.
- Missing ingredients.
- Full storage.
- Empty storage.
- Partial power.
- Disabled signal.
- Incorrect fluid input.
- Missing fluid input.
- Production target reached.
- Hydrogen registration.
- Fluid capacity limits.
- Electrolyzer output blockage.
- Industrial machinery throughput.
- Thruster fuel consumption.
- Inventory conservation.
- Fluid conservation.
- Network loops.
- Multiple connected machines.
- Removed machinery.
- Save serialization.
- Version compatibility.
- Existing functionality regressions.

Include randomized transfer tests.

Run the existing tests before and after changes.

Compile the project using the established build workflow.

Do not report in-game tests as passed unless they have genuinely been performed.

============================================================
SECTION 22 — RELEASE PACKAGING
============================================================

Version:
0.9.0

Update name:
The Industrial Revolution

Prepare:

- MaterialAutomation.dll.
- Required content assets.
- Installable release ZIP.
- Updated README.md.
- CHANGELOG.md.
- RECIPES.md.
- RESEARCH.md.
- BALANCE.md.
- PLAYTEST.md.
- KNOWN_ISSUES.md.
- Test results.
- Development progress checklist.

The documentation should explain:

- How to start using the mod.
- How to automate wood harvesting.
- How to manufacture steel.
- How to construct an assembly line.
- How to automate ethanol.
- How to establish a planetary refinery.
- How to produce hydrogen.
- How to construct hydrogen propulsion.
- How to use the Factory Control Terminal.
- How to troubleshoot common problems.

PLAYTEST.md should contain an actual survival checklist progressing from a fresh save through hydrogen propulsion.

Include separate multiplayer testing instructions.

Do not publish the release.

Do not upload anything publicly.

Do not label this version 1.0.0.

============================================================
SECTION 23 — IMPLEMENTATION ORDER
============================================================

Work in the following phases.

PHASE 1 — INVESTIGATION
- Inspect existing source code.
- Inspect game assemblies.
- Verify APIs.
- Verify fluid behavior.
- Verify hydrogen compatibility.
- Verify research system.
- Establish baseline build and tests.
- Make a backup.

PHASE 2 — MANUFACTURING
- Register new materials.
- Implement Mechanical Press.
- Implement Wire Mill.
- Implement Assembler.
- Implement Alloy Foundry.
- Implement new recipes.
- Test manufacturing chains.

PHASE 3 — INDUSTRIAL INFRASTRUCTURE
- Industrial Generator.
- Industrial Kiln.
- Industrial Smelter.
- Industrial Assembler.
- Industrial Storage Silo.
- Priority Splitter.

PHASE 4 — FLUID INFRASTRUCTURE
- Industrial Distiller.
- Industrial Gas Intake.
- Industrial Fluid Tank.
- Advanced Fluid Tank.
- Fluid automation components.

PHASE 5 — PROPULSION
- Industrial Chemical Thruster.
- Hydrogen registration.
- Electrolyzer.
- Hydrogen Thruster.
- Industrial Electrolyzer.

PHASE 6 — FACTORY MANAGEMENT
- Factory Control Terminal.
- Production statistics.
- Storage monitoring.
- Machine status.
- Fluid monitoring.

PHASE 7 — ADVANCED LOGISTICS
- Investigate Fluid Dock.
- Implement if reliable.

PHASE 8 — PROGRESSION
- Research integration.
- Recipe balancing.
- Raw material cost calculations.
- Progression validation.
- Build menu organization.

PHASE 9 — POLISH
- Machine models.
- Animations.
- Icons.
- Exhaust effects.
- Status indicators.
- Machine interfaces.
- Tooltips.

PHASE 10 — RELEASE
- Regression tests.
- Performance tests.
- Multiplayer checks.
- Documentation.
- Packaging.
- Release candidate.

============================================================
SECTION 24 — FINAL INSTRUCTIONS
============================================================

Maintain a persistent development checklist in the project so progress is preserved across context windows.

Work autonomously through each implementation phase.

Do not stop after producing a design document.

Do not stop after creating empty classes or placeholder registrations.

Do not consider a machine complete until its actual gameplay functionality, registration, configuration, model, recipes, and networking have been implemented where applicable.

After each phase:
- Build the project.
- Run relevant tests.
- Fix regressions.
- Update the checklist.
- Continue to the next phase.

If you encounter a genuine technical limitation, document it and continue with independent work.

Do not silently remove requested functionality.

If you discover that the proposed architecture conflicts with StellarDrive's actual implementation, adapt the implementation while preserving the intended gameplay experience.

Do not spend the entire development cycle on optional features while leaving core progression unfinished.

The most important features are:

1. Automated component manufacturing.
2. Meaningful steel and charcoal progression.
3. Industrial fluid machinery.
4. Industrial Chemical Thruster.
5. Functional hydrogen production.
6. Hydrogen Thruster.
7. Industrial power generation.
8. Factory Control Terminal.
9. Stable multiplayer and save behavior.
10. Complete survival progression.

The final deliverable should be a compiled and installable Material Automation 0.9.0 release candidate ready for me to playtest.

After I complete playtesting, we will address balance, bugs, performance, and remaining polish before releasing 1.0.0.

Begin implementation now.
