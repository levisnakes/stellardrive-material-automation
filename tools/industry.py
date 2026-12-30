# Version 0.9: The Industrial Revolution. Run from make_pack.py, which has the helpers used here.
STEEL, PLATE, WIRE, COMP, MOTOR, FRAME, RGLASS, ALLOY, CIRCUIT, UNIT, ADVFRAME = (str(n) for n in [27112]+list(range(27115, 27125)))
IRON, GLASS, SHARD, ALU, ICE, WOOD, COPPER = "101", "102", "103", "104", "109", "110", "112"
ITEMS = [item(27115, "Steel Plate", M.steel_plate, 50), item(27116, "Copper Wire", M.copper_wire, 100), item(27117, "Mechanical Component", M.mechanical_component, 50),
 item(27118, "Electric Motor", M.electric_motor, 20), item(27119, "Industrial Frame", M.industrial_frame, 10), item(27120, "Reinforced Glass", M.reinforced_glass, 50),
 item(27121, "Lightweight Alloy", M.lightweight_alloy, 50), item(27122, "Circuit Board", M.circuit_board, 50), item(27123, "Processing Unit", M.processing_unit, 20), item(27124, "Advanced Industrial Frame", M.advanced_frame, 10)]
def level(width, y, height, z, x=0, make=None): return scaled(M.meshes("level", make or M.level, (x,y,z)), height)
def spinning(name, make, pos, rot=None): return M.meshes("spin_"+name, make, pos, rot)
def fluids(first, x, z, y=.16, both=True):
    return [sock(first+i, "fluid", [s*x,y,z], None, both) for i, s in enumerate((1,-1))]
S = 1/8  # keeps sockets clear of the wall behind them
PARTS = [
 # ---- manufacturing ----
 part(27112, "MAMechanicalPress", "Mechanical Press", "Presses steel into Steel Plates. Pipe it to a chest with steel and give it 1,000 W. The plates go back into the chests.", "ma_mechpress", "config",
  [.96,1.40,.80], M.meshes("mechpress", M.mech_press)+M.meshes("ram_mech", M.mech_press_ram)+lamp(.34,.20,.37), works(.48,.41), {STEEL:6,IRON:4,COPPER:2}, "Manufacturing", 90),
 part(27113, "MAWireMill", "Wire Mill", "Draws copper into Copper Wire. Pipe it to a chest with copper and give it 800 W.", "ma_wiremill", "config",
  [.92,.86,.82], M.meshes("wiremill", M.wire_mill)+spinning("roller", M.roller, (0,.42,.12), [0,0,90])+spinning("roller", M.roller, (0,.62,.12), [0,0,-90])+spinning("spool", M.spool, (0,.555,-.24), [0,0,90])+lamp(.34,.20,.38), works(.46,.42), {STEEL:4,COPPER:4,IRON:2}, "Manufacturing", 70),
 part(27114, "MAAssembler", "Assembler", "Builds components, motors, frames and electronics. Pick what to build in its menu. Pipe it to chests with the parts and give it 1,500 W.", "ma_assembler", "config",
  [.98,1.22,.88], M.meshes("assembler", M.assembler)+M.meshes("arm_a", M.arm, (-.10,1.03,.02))+lamp(.38,.27,.40), works(.49,.44), {STEEL:8,COPPER:6,PLATE:4,WIRE:4}, "Manufacturing", 110),
 part(27115, "MAAlloyFoundry", "Alloy Foundry", "Melts glass and steel into Reinforced Glass, or aluminum and steel into Lightweight Alloy. Pick which in its menu. Needs 3,000 W.", "ma_foundry", "config",
  [.98,1.34,.94], M.meshes("foundry", M.foundry)+M.meshes("fire_foundry", M.foundry_fire)+lamp(0,.27,.50), works(.49,.44), {FRAME:2,PLATE:4,MOTOR:2,GLASS:6}, "Manufacturing", 180),
 part(27116, "MAIndustrialAssembler", "Industrial Assembler", "Builds everything the Assembler can, four times as fast. Pick what to build in its menu. Needs 5,000 W.", "ma_indassembler", "config",
  [1.46,1.40,1.04], M.meshes("indassembler", M.ind_assembler)+M.meshes("arm_a", M.arm, (-.34,1.15,.04))+M.meshes("arm_b", M.arm, (.34,1.15,.04))+lamp(.62,.26,.48), works(.73,.52), {FRAME:3,ALLOY:8,MOTOR:4,UNIT:2}, "Manufacturing", 320),
 # ---- processing ----
 part(27117, "MAIndustrialSmelter", "Industrial Smelter", "Makes everything the Smelter can, four times as fast. Pipe it to chests with iron and charcoal and give it 6,000 W.", "ma_indsmelter", "config",
  [1.46,1.30,1.04], M.meshes("indsmelter", M.ind_smelter)+M.meshes("fire_indsmelter", M.ind_smelter_fire)+lamp(.62,.24,.48), works(.73,.52), {FRAME:2,PLATE:8,MOTOR:2,GLASS:4}, "Processing", 340),
 part(27118, "MAIndustrialKiln", "Industrial Kiln", "Bakes wood into charcoal in three ovens, four times as fast as a Kiln. Needs 500 W for its fans.", "ma_indkiln", "config",
  [1.46,1.34,1.0], M.meshes("indkiln", M.ind_kiln)+M.meshes("fire_indkiln", M.ind_kiln_fire)+lamp(.62,.115,.47), works(.73,.50), {FRAME:1,PLATE:8,IRON:4}, "Processing", 260),
 # ---- power ----
 part(27119, "MAIndustrialGenerator", "Industrial Generator", "Burns fuel from its pipes for a lot of power: 12 kW from wood, 20 kW from charcoal, 35 kW from Star Fuel. Only burns what the cables use. Pick the fuels in its menu.", "ma_generator", "config",
  [1.16,1.42,1.08], M.meshes("generator", M.generator)+spinning("rotor", M.rotor, (0,.62,.31), [90,0,0])+lamp(.44,.13,.51), works(.58,.54), {FRAME:2,MOTOR:3,WIRE:12,PLATE:8}, "Power", 300),
 # ---- logistics ----
 part(27120, "MAStorageSilo", "Industrial Storage Silo", "Keeps 2,000 of one material. Takes the first kind that arrives, or pick one in its menu. Machines and chests on its pipes use it like a chest. Empty it before you take it down.", "ma_silo", "panel",
  [.98,1.76,.94], M.meshes("silo", M.silo)+level(.11,.46,.88,.448,0,M.silo_level)+[screen("ma_silo",[0,1.602,.276],[.42,.11],61.7,[1,.78,.45],14)]+lamp(.30,.06,.45), [sock(0,"item",[.48,.16,0],None,True), sock(1,"item",[-.48,.16,0],None,True)], {FRAME:1,PLATE:10,COMP:4}, "Logistics", 140),
 part(27121, "MAPrioritySplitter", "Priority Splitter", "Takes items from IN and shares them between PRIMARY and SECONDARY. Fill PRIMARY first, take turns, or keep a reserve in PRIMARY and send on the rest.", "ma_splitter", "panel",
  [.64,.48,.54], M.meshes("splitter", M.splitter)+[label("IN",[0,.434,-.150],[90,0,0]), label("1",[.12,.434,.135],[90,0,0]), label("2",[-.12,.434,.135],[90,0,0])]+lamp(.0,.21,.236),
  [sock(0,"item",[0,.14,-.28]), sock(1,"item",[.32,.14,0]), sock(2,"item",[-.32,.14,0])], {PLATE:4,COMP:2,CIRCUIT:1}, "Logistics", 15),
 # ---- fluids ----
 part(27122, "MAIndustrialDistiller", "Industrial Ethanol Distiller", "Turns wood into ethanol, four times as fast as the small distiller. Pipe it to a chest with wood, connect a fluid pipe at the front, and give it 1,400 W.", "ma_distiller", "config",
  [1.26,1.54,.92], M.meshes("distiller", M.distiller)+lamp(.46,.21,.42), works(.63,.46)+fluids(4,.20,.46), {FRAME:1,MOTOR:2,PLATE:6,GLASS:4}, "Fluids", 180),
 part(27123, "MAIndustrialIntake", "Industrial Gas Intake", "Collects oxygen from the air of a planet, five times as fast as the small intake. Point its grille outdoors, connect a fluid pipe and give it 1,000 W.", "ma_intake", "panel",
  [.98,.44,.98], M.meshes("intake", M.intake)+spinning("fan", M.fan, (0,.24,0))+lamp(.30,.24,.46), [sock(0,"fluid",[0,.14,-.49]), sock(1,"power",[.49,.14,0]), sock(2,"signal",[-.49,.14,0])], {FRAME:1,MOTOR:2,PLATE:4,WIRE:4}, "Fluids", 90),
 part(27124, "MAIndustrialTank", "Industrial Fluid Tank", "Stores 500 of one fluid, five times a small tank. Fluid pipes connect on all four sides.", "ma_tank", "none",
  [.96,1.32,.96], M.meshes("tank", M.ind_tank)+level(.10,.29,.735,.438)+lamp(.24,.06,.45), [sock(0,"fluid",[.48,.18,0],None,True), sock(1,"fluid",[-.48,.18,0],None,True), sock(2,"signal",[.31,.18,-.37]), sock(3,"fluid",[0,.18,.48],None,True), sock(4,"fluid",[0,.18,-.48],None,True)],
  {FRAME:1,PLATE:8,GLASS:4}, "Fluids", 60, "FluidTankState", "FluidTank"),
 part(27125, "MAAdvancedTank", "Advanced Fluid Tank", "Stores 1,500 of one fluid and weighs little for its size. Its signal can switch a machine when the tank runs low or fills up.", "ma_advtank", "none",
  [1.28,1.64,1.28], M.meshes("advtank", M.adv_tank)+level(.10,.36,.93,.598)+lamp(.28,.06,.61), [sock(0,"fluid",[.64,.18,0],None,True), sock(1,"fluid",[-.64,.18,0],None,True), sock(2,"signal",[.42,.18,-.51]), sock(3,"fluid",[0,.18,.64],None,True), sock(4,"fluid",[0,.18,-.64],None,True)],
  {FRAME:2,ALLOY:8,RGLASS:6,UNIT:1}, "Fluids", 90, "FluidTankState", "FluidTank"),
 # ---- monitoring ----
 part(27126, "MAFluidMonitor", "Fluid Stock Monitor", "Watches the fluid in its pipes and tanks. Its signal turns on when you run low and off when you are full. Counts in percent or in amounts.", "ma_fluidmonitor", "panel",
  [.60,.72,.56], M.meshes("fluidmonitor", M.fluid_monitor)+lamp(.15,.25,.22), [sock(0,"fluid",[0,.14,-.28],None,True), sock(1,"fluid",[0,.14,.28],None,True), sock(2,"signal",[.32,.14,0])], {PLATE:2,CIRCUIT:1,WIRE:2}, "Monitoring", 15),
 part(27127, "MAFluidValve", "Fluid Valve", "Opens and closes a fluid pipe. Let a signal open it, let a signal close it, or set it by hand. The wheel and the light show which.", "ma_valve", "panel",
  [.44,.46,.58], M.meshes("valve", M.valve)+M.meshes("turn_wheel", M.wheel, (0,.40,0))+lamp(-.13,.18,.0,True), [sock(0,"fluid",[0,.15,-.29]), sock(1,"fluid",[0,.15,.29]), sock(2,"signal",[.23,.12,0])], {PLATE:2,COMP:1,WIRE:2}, "Fluids", 10),
 part(27128, "MAFlowMeter", "Flow Meter", "Sits in a fluid pipe and shows how much flows through, how much is stored, and how long it will last.", "ma_flowmeter", "panel",
  [.40,.52,.58], M.meshes("flowmeter", M.flow_meter)+M.meshes("spin_meter", M.meter_wheel, (0,.373,.019), [30,0,0])+lamp(-.13,.075,.0,True), [sock(0,"fluid",[0,.15,-.29]), sock(1,"fluid",[0,.15,.29])], {PLATE:2,CIRCUIT:1,GLASS:2}, "Monitoring", 10),
 # ---- hydrogen ----
 part(27129, "MAElectrolyzer", "Electrolyzer", "Splits ice into hydrogen and oxygen. Hydrogen comes out on the purple side, oxygen on the cyan side. One runs one Hydrogen Thruster. Needs 2,000 W.", "ma_electrolyzer", "config",
  [1.16,1.36,.88], M.meshes("electrolyzer", M.electrolyzer)+M.meshes("cell_a", M.cells, (0,0,.222))+lamp(0,.21,.40), works(.58,.44)+[sock(4,"fluid",[-.24,.16,.44]), sock(5,"fluid",[.24,.16,.44])], {FRAME:2,MOTOR:2,RGLASS:4,WIRE:8,CIRCUIT:2}, "Fluids", 200),
 part(27130, "MAIndustrialElectrolyzer", "Industrial Electrolyzer", "Splits ice into hydrogen and oxygen in four chambers, four times as fast. One runs four Hydrogen Thrusters. Needs 7,000 W.", "ma_indelectrolyzer", "config",
  [1.68,1.36,1.14], M.meshes("indelectrolyzer", M.ind_electrolyzer)+[m for i, x in enumerate((-.54,-.18,.18,.54)) for m in M.meshes("cell_b", M.long_cells, (x,0,.137))]+lamp(0,.22,.53), works(.84,.57)+[sock(4,"fluid",[-.40,.16,.57]), sock(5,"fluid",[.40,.16,.57])], {ADVFRAME:2,MOTOR:4,UNIT:4,RGLASS:8,ALLOY:8}, "Fluids", 420),
 # ---- propulsion ----
 part(27131, "MAIndustrialThruster", "Industrial Chemical Thruster", "Burns ethanol and oxygen, one pipe for each. Almost twice the push of the small chemical thruster. A signal from 0 to 1 sets the throttle, without one it runs at full.", "ma_chemthruster", "none",
  [1.14,1.32,1.14], M.meshes("indthruster", M.ind_thruster)+lamp(.40,.05,.54), [sock(0,"fluid",[.57,.13,0]), sock(1,"fluid",[-.57,.13,0]), sock(2,"signal",[0,.13,-.57])], {FRAME:2,MOTOR:3,PLATE:10,WIRE:8,CIRCUIT:2}, "Propulsion", 260, "ChemicalThrusterState", "ChemicalThruster"),
 part(27132, "MAHydrogenThruster", "Hydrogen Thruster", "The strongest thruster. Burns hydrogen and oxygen, one pipe for each. A signal from 0 to 1 sets the throttle, without one it runs at full.", "ma_hydthruster", "none",
  [1.14,1.62,1.14], M.meshes("hydthruster", M.hyd_thruster)+lamp(.28,.045,.475), [sock(0,"fluid",[.57,.13,0]), sock(1,"fluid",[-.57,.13,0]), sock(2,"signal",[0,.13,-.57])], {ADVFRAME:2,MOTOR:4,UNIT:4,ALLOY:12,RGLASS:6}, "Propulsion", 300, "ChemicalThrusterState", "ChemicalThruster"),
 # ---- terminal and dock ----
 part(27133, "MAControlTerminal", "Factory Control Terminal", "Shows everything on its pipes and cables: stocks, fluids, machines, warnings and graphs. Connect an item pipe, fluid pipes and power (250 W).", "ma_terminal", "none",
  [1.18,1.38,.66], M.meshes("terminal", M.terminal)+[screen("ma_terminal",[0,1.032,-.108],[.92,.56],20,[.45,.95,1],22)]+lamp(.33,.53,.107), [sock(0,"item",[0,.16,-.34]), sock(1,"fluid",[.24,.16,-.34]), sock(2,"fluid",[-.24,.16,-.34]), sock(3,"power",[.40,.16,-.34])], {FRAME:1,UNIT:2,CIRCUIT:4,RGLASS:2,WIRE:8}, "Monitoring", 60),
 part(27134, "MAFluidDock", "Industrial Fluid Dock", "Passes fluid between two ships joined by Docking Doors. Both ships need one on the same line, one that sends and one that receives.", "ma_dock", "panel",
  [.96,.32,.78], M.meshes("dock", M.dock)+lamp(0,.16,.24,True), [sock(0,"fluid",[.48,.14,0],None,True), sock(1,"fluid",[-.48,.14,0],None,True), sock(2,"signal",[0,.14,-.39])], {FRAME:2,MOTOR:4,UNIT:2,PLATE:8}, "Fluids", 80),
]
NEW = [p["asset"] for p in PARTS]
def body(asset): return next(p for p in PARTS if p["asset"] == asset)
for asset in ("MAIndustrialThruster", "MAHydrogenThruster"): body(asset)["visual"]["clearDonor"] = False
# Nodes that only unlock recipes show the machine that follows them, because the research screen lists parts only.
def tech(id, name, at, needs, parts, **cost): return dict(id=id, name=name, position=list(at), requires=needs, parts=parts, cost={globals()[k]: v for k, v in cost.items()})
RESEARCH = [
 tech(27109, "Mechanical Manufacturing", (6,4), [27105], ["MAMechanicalPress","MAWireMill","MAAssembler"], STEEL=20, IRON=40, COPPER=40),
 tech(27110, "Industrial Power", (7,2), [27109], ["MAIndustrialGenerator"], PLATE=20, WIRE=30, MOTOR=2),
 tech(27111, "Industrial Storage", (7,5), [27109], ["MAStorageSilo"], PLATE=20, COMP=8),
 tech(27112, "Industrial Fluid Handling", (7,6), [27109], ["MAIndustrialDistiller","MAIndustrialIntake","MAIndustrialTank"], PLATE=20, GLASS=20, MOTOR=2),
 tech(27113, "Electronics", (7,3), [27109], ["MAAssembler"], WIRE=40, GLASS=20, ALU=10),
 tech(27114, "Advanced Materials", (9,3), [27109], ["MAAlloyFoundry"], PLATE=30, ALU=30, FRAME=2),
 tech(27115, "Fluid Automation", (8,5), [27113,27112], ["MAFluidMonitor","MAFluidValve","MAFlowMeter"], PLATE=15, CIRCUIT=4),
 tech(27116, "Advanced Logistics", (8,0), [27113,27102], ["MAPrioritySplitter"], COMP=10, CIRCUIT=4),
 tech(27117, "Industrial Chemical Propulsion", (10,5), [27113,27112], ["MAIndustrialThruster"], PLATE=40, MOTOR=4, CIRCUIT=4),
 tech(27118, "Advanced Electronics", (10,2), [27113,27114], ["MAAssembler"], CIRCUIT=10, RGLASS=10, ALLOY=10),
 tech(27119, "Factory Management", (11,3), [27118], ["MAControlTerminal"], UNIT=4, CIRCUIT=10),
 tech(27120, "Mass Production", (11,1), [27118,27110], ["MAIndustrialKiln","MAIndustrialSmelter","MAIndustrialAssembler"], FRAME=5, MOTOR=8, UNIT=4),
 tech(27121, "Advanced Fluid Storage", (11,4), [27114,27118], ["MAAdvancedTank"], ALLOY=20, RGLASS=20, UNIT=2),
 tech(27122, "Electrolysis", (12,6), [27114,27112], ["MAElectrolyzer"], RGLASS=20, WIRE=40, CIRCUIT=6),
 tech(27123, "Hydrogen Propulsion", (13,2), [27122,27118], ["MAHydrogenThruster"], ADVFRAME=2, ALLOY=30, UNIT=6),
 tech(27124, "Industrial Electrolysis", (14,1), [27123,27120], ["MAIndustrialElectrolyzer"], ADVFRAME=4, MOTOR=10, UNIT=8),
 tech(27125, "Industrial Docking", (12,4), [27119,27121], ["MAFluidDock"], FRAME=6, ALLOY=20, UNIT=6)]
kiln += lamp(0,.445,.44)
press += lamp(.28,.17,.31)
smelter += lamp(.30,.17,.35)
