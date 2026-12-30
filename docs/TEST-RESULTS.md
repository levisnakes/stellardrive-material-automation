# Test results for 0.9.0

Run on 30 December 2026 against the built mod and the installed game's files. **None of these ran inside the game.** Factories and speed are simulated on the mod's own rules. Not covered: movement, flames, sounds, windows, multiplayer and docking.

300 passed, 0 failed.

```
pass  adds across stacks
pass  a full box refuses
pass  remove empties slots
pass  a rock that only partly fits is left standing
pass  20,000 random moves never create or lose items
pass  moves never exceed the request or a stack
pass  monitor turns on when low and off when full
pass  low above high still turns off
pass  turret angles: ahead, right, left, up
pass  turret will not fire down through its own base
pass  turret turns the short way round
pass  turret always gets on target, in 0.76 s at worst
pass  wood burns exactly as in the game: 20 s each, full thrust
pass  charcoal: 4500 thrust for 40 s, Star Fuel: 6000 for 60 s
pass  Blast Thruster: 9000 for 20 s, 12000 for 30 s, no wood
pass  half throttle gives half the thrust for twice as long
pass  changing fuel finishes the old piece first
pass  no throttle uses no fuel
pass  2,000 random mixes never gain or lose fuel
pass  coal from another mod still burns like wood
pass  feeder gives the best fuel there is
pass  feeder waits for the old fuel to run out before changing
pass  feeder keeps to the player's choice and never puts wood in a Blast Thruster
pass  recipes use exactly their ingredients and stop when short
pass  a full machine keeps its ingredients
pass  a daisy chain is followed to the end, each part once
pass  the line stops at a part that does not pass items on
pass  a chain of 200 machines is followed in order
pass  drill reaches a rock beside it, not one far below
pass  saw reaches a tree beside the blade, not one 3 m away
pass  saw flies over trees below it
pass  saw looks ahead when moving, never behind
pass  saw catches a tree at 1 to 60 m/s before reaching it
pass  every game call exists in the installed game
pass  netstandard is in the game folder
pass  signal hooks match
pass  signal step layout matches
pass  power hook matches
pass  fuel by hand hook matches
pass  thruster and generator hooks match
pass  wood burns at the speed the mod expects
pass  Blast Thruster body hook matches
pass  host check hooks match
pass  model files and texture are packed in
pass  drill, saw and turret have moving pieces
pass  drill spiral winds the right way for its spin
pass  every model's faces point outwards
pass  MAWoodDrill attaches to walls, its back flat on the wall
pass  MAShipSaw attaches to walls, its back flat on the wall
pass  MABlastThruster attaches to walls, its back flat on the wall
pass  socket numbers run 0,1,2
pass  part and research numbers are free
pass  item numbers are free
pass  MAKiln has its cables in the right order
pass  MAFuelPress has its cables in the right order
pass  MASmelter has its cables in the right order
pass  MAMechanicalPress has its cables in the right order
pass  MAWireMill has its cables in the right order
pass  MAAssembler has its cables in the right order
pass  MAAlloyFoundry has its cables in the right order
pass  MAIndustrialAssembler has its cables in the right order
pass  MAIndustrialSmelter has its cables in the right order
pass  MAIndustrialKiln has its cables in the right order
pass  MAIndustrialDistiller has its cables in the right order
pass  MAElectrolyzer has its cables in the right order
pass  MAIndustrialElectrolyzer has its cables in the right order
pass  every machine can be researched, and early things only cost what the game has
pass  research boxes sit in free cells
pass  no research line runs through a box
pass  at most three research lines cross (3)
pass  Ship Drill goes on any surface, flat against it
pass  Laser Turret goes on any surface, flat against it
pass  Pipe Junction goes on any surface, flat against it
pass  Auto-Feeder goes on any surface, flat against it
pass  Sorter goes on any surface, flat against it
pass  Stock Monitor goes on any surface, flat against it
pass  Ship Saw goes on any surface, flat against it
pass  Kiln goes on any surface, flat against it
pass  Fuel Press goes on any surface, flat against it
pass  Smelter goes on any surface, flat against it
pass  Trash Chute goes on any surface, flat against it
pass  Blast Thruster goes on any surface, flat against it
pass  Mechanical Press goes on any surface, flat against it
pass  Wire Mill goes on any surface, flat against it
pass  Assembler goes on any surface, flat against it
pass  Alloy Foundry goes on any surface, flat against it
pass  Industrial Assembler goes on any surface, flat against it
pass  Industrial Smelter goes on any surface, flat against it
pass  Industrial Kiln goes on any surface, flat against it
pass  Industrial Generator goes on any surface, flat against it
pass  Industrial Storage Silo goes on any surface, flat against it
pass  Priority Splitter goes on any surface, flat against it
pass  Industrial Ethanol Distiller goes on any surface, flat against it
pass  Industrial Gas Intake goes on any surface, flat against it
pass  Industrial Fluid Tank goes on any surface, flat against it
pass  Advanced Fluid Tank goes on any surface, flat against it
pass  Fluid Stock Monitor goes on any surface, flat against it
pass  Fluid Valve goes on any surface, flat against it
pass  Flow Meter goes on any surface, flat against it
pass  Electrolyzer goes on any surface, flat against it
pass  Industrial Electrolyzer goes on any surface, flat against it
pass  Industrial Chemical Thruster goes on any surface, flat against it
pass  Hydrogen Thruster goes on any surface, flat against it
pass  Factory Control Terminal goes on any surface, flat against it
pass  Industrial Fluid Dock goes on any surface, flat against it
pass  a part that lists its exact size misses the middle of a tile, one that lists a full tile reaches it
pass  centering hook matches and covers every part
pass  the game still snaps parts the way this was worked out
pass  the Extra tab goes when it holds only the drill and saw
pass  other parts in Extra stay, without the drill and saw
pass  tabs without the mod's parts are not touched
pass  every part is in one of the mod's three tabs
pass  build menu hook matches and runs after the kit's
pass  the kit's two menu drawing methods are found, each exactly once
pass  the kit names each row after its label and its picture grid Icons
      menu with pictures: FluidMonitor
      menu with pictures: FluidDock
      menu with pictures: IndustrialGenerator
      menu with pictures: StorageSilo
      menu with pictures: PrioritySplitter
      menu with pictures: Feeder
      menu with pictures: Sorter
      menu with pictures: StockMonitor
      menu with pictures: TrashChute
      menu with pictures: Processor
pass  every picture row in a panel menu has a label to find it by
pass  the status is sent along with the settings
pass  with no up, as among asteroids, only the distance counts
pass  a rock is handed out once: taking it switches it off, and every machine takes it the same way
pass  asteroid ore is found under its asteroid, where the game puts it
pass  pipe marker fix matches the game
pass  held cable fix matches the game
pass  the game has the sound event:/Ships/DockingMagnet, heard from its place
pass  the game has the sound event:/Tools/MiningLaserSpark, heard from its place
pass  the game has the sound event:/Ships/FuelAdded, heard from its place
pass  the game has the sound event:/Players/JetpackThruster, heard from its place
pass  the game has the sound event:/Tools/RemovePart, heard from its place
pass  the game has the sound event:/Tools/MiningLaser, heard from its place
pass  all 6 sounds were checked
pass  ranges are 50, 75 and 100 m, and the best core counts
pass  the menu, power and beam all follow the core
pass  the Smelter makes steel unless told otherwise, and each thing has its own settings
pass  ingredients for every recipe fit in a machine with room for the result
pass  both cores have their research, in the right order
pass  trash keeps what it is told to keep
pass  left running, trash stops exactly at the limit
pass  trash falls down into the bin and shrinks only below the rim
pass  the bin's rim is where falling items expect it
pass  falling trash is only a picture, and every player is told
pass  the host answers joined players' menus from the start
pass  trash starts with nothing picked
pass  ground loading hook matches the game
pass  the beam colour's name is in the game's files
pass  versions agree and older versions are kept apart
pass  hook OneTabPerPart fits BuildMenu.Start
pass  hook PipeMarker fits SocketHighlightPreview.UpdateVisuals
pass  hook HeldCable fits CablesVisuals.UpdateHeldCableVisuals
pass  hook CenterOnTiles fits ContentBuilder.Configure
pass  hook EngineFuel fits ChemicalThrustersUpdater.TryGetValidFluidGroups
pass  hook EngineFuel fits ChemicalThrustersUpdater.WriteFluidTargetConsumption
pass  hook EngineFuel fits ChemicalThrustersUpdater.Update
pass  hook ThrusterFuel fits WoodThrustersUpdater.Update
pass  hook ThrusterFuel fits WoodThrustersUpdater.Update
pass  hook GeneratorCapacity fits PowerGeneratorUpdaters.WriteProductionCapacity
pass  hook GeneratorFuel fits PowerGeneratorUpdaters.Update
pass  hook GeneratorFuel fits PowerGeneratorUpdaters.Update
pass  hook FlameSize fits ThrusterFlameVFX.SetIntensity
pass  hook ThrusterBody fits ContentBuilder.Configure
pass  hook SayFullSilo fits ShipInteractionService.RemoveFloatingPart
pass  hook SaveInside fits ContentSave.AfterSaveGame
pass  hook PowerRequests fits TrackedShipServer.WritePowerRequests
pass  hook MonitorValue fits SignalConnectionGroupValues.GetSocketSignal
pass  hook MonitorIsInput fits SignalConnectionGroupValues.TryAddSocket
pass  hook MonitorStartsSignals fits SignalConnectionsServerUpdater.BuildOperationsStackCache
pass  hook LockParts fits ResearchClientProxy.IsPartUnlocked
pass  hook LockPipeSockets fits PlayerShipSocketHoverTracker.SetSocket
pass  hook IndustrialPower fits PowerGeneratorUpdaters.WriteProductionCapacity
pass  hook LoadMoreGround fits WorldPhysicsServerUpdater.ConvertTrackedObjectForColliderGen
pass  hooks were really checked (24)
pass  the guard for full silos finds the host's side of taking a part down
pass  big tanks find the game's question about tank size
pass  every machine has its code registered
pass  there is a model for the moving piece ma_yaw_
pass  there is a model for the moving piece ma_aim_
pass  there is a model for the moving piece ma_spin_
pass  there is a model for the moving piece ma_fire_
pass  there is a model for the moving piece ma_trash_dark
pass  there is a model for the moving piece ma_ram_
pass  there is a model for the moving piece ma_arm_
pass  there is a model for the moving piece ma_cell_
pass  there is a model for the moving piece ma_lamp_
pass  there is a model for the moving piece ma_level_
pass  there is a model for the moving piece ma_turn_
      spinning: ma_spin_bit_mid.obj ma_spin_bit_dark.obj ma_spin_saw_light.obj ma_spin_saw_dark.obj ma_spin_roller_mid.obj ma_spin_roller_dark.obj ma_spin_spool_dark.obj ma_spin_spool_copper.obj ma_spin_rotor_mid.obj ma_spin_rotor_dark.obj ma_spin_rotor_yellow.obj ma_spin_fan_mid.obj ma_spin_fan_dark.obj ma_spin_fan_yellow.obj ma_spin_meter_yellow.obj ma_spin_meter_dark.obj
pass  fluid inside machines is saved and loaded exactly, also when it has run out
pass  fuel that is alight is saved and loaded exactly
pass  a machine without fluids writes nothing
pass  stack sizes in the tests are the ones in the game files
pass  Mechanical Press costs only things that can be made, in amounts that fit in pockets
pass  Wire Mill costs only things that can be made, in amounts that fit in pockets
pass  Assembler costs only things that can be made, in amounts that fit in pockets
pass  Alloy Foundry costs only things that can be made, in amounts that fit in pockets
pass  Industrial Assembler costs only things that can be made, in amounts that fit in pockets
pass  Industrial Smelter costs only things that can be made, in amounts that fit in pockets
pass  Industrial Kiln costs only things that can be made, in amounts that fit in pockets
pass  Industrial Generator costs only things that can be made, in amounts that fit in pockets
pass  Industrial Storage Silo costs only things that can be made, in amounts that fit in pockets
pass  Priority Splitter costs only things that can be made, in amounts that fit in pockets
pass  Industrial Ethanol Distiller costs only things that can be made, in amounts that fit in pockets
pass  Industrial Gas Intake costs only things that can be made, in amounts that fit in pockets
pass  Industrial Fluid Tank costs only things that can be made, in amounts that fit in pockets
pass  Advanced Fluid Tank costs only things that can be made, in amounts that fit in pockets
pass  Fluid Stock Monitor costs only things that can be made, in amounts that fit in pockets
pass  Fluid Valve costs only things that can be made, in amounts that fit in pockets
pass  Flow Meter costs only things that can be made, in amounts that fit in pockets
pass  Electrolyzer costs only things that can be made, in amounts that fit in pockets
pass  Industrial Electrolyzer costs only things that can be made, in amounts that fit in pockets
pass  Industrial Chemical Thruster costs only things that can be made, in amounts that fit in pockets
pass  Hydrogen Thruster costs only things that can be made, in amounts that fit in pockets
pass  Factory Control Terminal costs only things that can be made, in amounts that fit in pockets
pass  Industrial Fluid Dock costs only things that can be made, in amounts that fit in pockets
pass  the whole research tree can be reached from an empty world
pass  every part can be built from an empty world
pass  no recipe needs itself, so nothing can be made from nothing
pass  MAKiln makes Charcoal at full speed (15 of 7.5 rounds per half minute) and loses nothing
pass  MAFuelPress makes Star Fuel at full speed (5 of 2.5 rounds per half minute) and loses nothing
pass  MASmelter makes Steel at full speed (10 of 5 rounds per half minute) and loses nothing
pass  MASmelter makes Laser Core at full speed (2.5 of 1.5 rounds per half minute) and loses nothing
pass  MASmelter makes Star Core at full speed (1.5 of 0.8 rounds per half minute) and loses nothing
pass  MAMechanicalPress makes Steel Plate at full speed (20 of 10 rounds per half minute) and loses nothing
pass  MAWireMill makes Copper Wire at full speed (20 of 10 rounds per half minute) and loses nothing
pass  MAAssembler makes Mechanical Component at full speed (12 of 6 rounds per half minute) and loses nothing
pass  MAAssembler makes Electric Motor at full speed (7.5 of 3.8 rounds per half minute) and loses nothing
pass  MAAssembler makes Industrial Frame at full speed (6 of 3 rounds per half minute) and loses nothing
pass  MAAssembler makes Circuit Board at full speed (10 of 5 rounds per half minute) and loses nothing
pass  MAAssembler makes Processing Unit at full speed (5 of 2.5 rounds per half minute) and loses nothing
pass  MAAssembler makes Advanced Industrial Frame at full speed (4 of 2 rounds per half minute) and loses nothing
pass  MAAlloyFoundry makes Reinforced Glass at full speed (10 of 5 rounds per half minute) and loses nothing
pass  MAAlloyFoundry makes Lightweight Alloy at full speed (7.5 of 3.8 rounds per half minute) and loses nothing
pass  MAIndustrialAssembler makes Mechanical Component at full speed (48 of 24 rounds per half minute) and loses nothing
pass  MAIndustrialAssembler makes Electric Motor at full speed (30 of 15 rounds per half minute) and loses nothing
pass  MAIndustrialAssembler makes Industrial Frame at full speed (24 of 12 rounds per half minute) and loses nothing
pass  MAIndustrialAssembler makes Circuit Board at full speed (40 of 20 rounds per half minute) and loses nothing
pass  MAIndustrialAssembler makes Processing Unit at full speed (20 of 10 rounds per half minute) and loses nothing
pass  MAIndustrialAssembler makes Advanced Industrial Frame at full speed (16 of 8 rounds per half minute) and loses nothing
pass  MAIndustrialSmelter makes Steel at full speed (40 of 20 rounds per half minute) and loses nothing
pass  MAIndustrialSmelter makes Laser Core at full speed (12 of 6 rounds per half minute) and loses nothing
pass  MAIndustrialSmelter makes Star Core at full speed (6 of 3 rounds per half minute) and loses nothing
pass  MAIndustrialKiln makes Charcoal at full speed (60 of 30 rounds per half minute) and loses nothing
pass  MAIndustrialDistiller makes fluids from Wood at full speed (48 of 24 rounds per half minute) and loses nothing
pass  MAIndustrialDistiller makes fluids from Coal at full speed (24 of 12 rounds per half minute) and loses nothing
pass  MAElectrolyzer makes fluids from Ice at full speed (6 of 3 rounds per half minute) and loses nothing
pass  MAIndustrialElectrolyzer makes fluids from Ice at full speed (24 of 12 rounds per half minute) and loses nothing
pass  a missing ingredient stops every recipe before anything is used
pass  empty chests are waited out, and work goes on when more arrives
pass  full storage stops a machine without losing anything
pass  production stops at its target, at most one round over
pass  half the power gives half the speed for half the energy
pass  no power makes nothing and uses nothing
pass  MAElectrolyzer pauses when oxygen has nowhere to go, and hydrogen is not lost
pass  MAElectrolyzer goes on by itself once there is room
pass  MAElectrolyzer throws oxygen away only when told to
pass  MAIndustrialElectrolyzer pauses when oxygen has nowhere to go, and hydrogen is not lost
pass  MAIndustrialElectrolyzer goes on by itself once there is room
pass  MAIndustrialElectrolyzer throws oxygen away only when told to
pass  the industrial electrolyzer gives four times the hydrogen for less power each
pass  100,000 random valve steps flow downhill and never past the limit
pass  100,000 random valve steps never overfill or go below zero
pass  an open valve settles at the same level on both sides and keeps every drop
pass  a pipe with nothing in it takes any fluid, two different ones never mix
pass  100,000 random dockings keep the reserve
pass  100,000 random dockings stop at the fill limit
pass  a dock never sends backwards or faster than set
pass  a docked tanker unloads to exactly the limit and no drop is lost
pass  a fluid signal turns on low, off high, and does not flicker between
pass  20,000 random splits never offer more than there is and keep to the reserve
pass  taking turns gives both sides the same
pass  a generator gives exactly the energy of its fuel, however uneven the demand
pass  a generator nobody uses burns nothing
pass  no fuel, no power
pass  better fuel is worth making for power
pass  MAIndustrialThruster takes its two fuels on either pipe, and nothing else
      MAIndustrialThruster: 15000 thrust, 93750 per unit of fuel against the game's 78000
pass  MAIndustrialThruster pushes harder than the game's own
pass  MAHydrogenThruster takes its two fuels on either pipe, and nothing else
      MAHydrogenThruster: 25000 thrust, 83333 per unit of fuel against the game's 78000
pass  MAHydrogenThruster pushes harder than the game's own
pass  one Electrolyzer keeps one Hydrogen Thruster at full thrust, both fluids
pass  history keeps 15 minutes and never grows
pass  time left is only given when something runs out
pass  the books only hold what really happened
pass  every page of the terminal arrives as it was sent
pass  a page of machines stays small (3451 bytes)
pass  the terminal warns: 3 machines waiting for steel
pass  the terminal warns: 1 machine stopped: output full
pass  the terminal warns: Hydrogen storage full
pass  the terminal warns: Oxygen supply below 20%
pass  the terminal warns: Electrical demand exceeds supply
pass  the terminal warns: Charcoal consumption exceeds production
pass  the terminal warns: Ice inventory empty
pass  the terminal warns: Low on iron: 3 of 10
pass  no warning about pipes without a tank or things nobody uses, and a warning leads to its machine
pass  each machine is in one list only
pass  60,000 random moves between silo and chest lose nothing, and a silo holds 2,000
pass  Factory A: one Kiln and one Smelter turn wood and iron into steel and stop at 200 (200)
pass  Factory B: steel and copper become 66 components, 30 motors and 15 frames in 20 minutes, untouched
pass  Factory C: one distiller fills a 500 tank in under 15 minutes (500) and stops by itself
pass  Factory D: four electrolyzers make 472 hydrogen and 236 oxygen in 10 minutes, twice as much hydrogen
pass  Factory E: a whole chain on one network makes 82 advanced frames and 200 processing units in an hour from raw material
pass  10 machines: rules take 0.002 ms of a 20 ms game step (simulated, not measured in the game)
pass  50 machines: rules take 0.009 ms of a 20 ms game step (simulated, not measured in the game)
pass  100 machines: rules take 0.022 ms of a 20 ms game step (simulated, not measured in the game)
pass  250 machines: rules take 0.087 ms of a 20 ms game step (simulated, not measured in the game)
ALL PASS
```
