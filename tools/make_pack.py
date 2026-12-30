"""Writes content/pack.json, the list of parts, research and shapes the mod adds."""
import json, pathlib
import models as M
def sock(i, t, pos, facing=None, relayed=False):
    d = dict(id=i, type=t, position=pos)
    if facing: d["facing"] = facing
    if relayed: d["relayed"] = True
    return d
# Where a part is in the build menu: a tab, and a row in it for every category.
PLACES = {"Harvesting":("Automation",0), "Logistics":("Automation",1), "Monitoring":("Automation",2), "Processing":("Factory",0), "Manufacturing":("Factory",1), "Power":("Factory",2), "Fluids":("Fluids",0), "Propulsion":("Fluids",1)}
def part(id, asset, label, desc, beh, menu, bounds, meshes, sockets, cost, after, mass=20, state="StorageState", donor="StorageChest", snap="PreciseOnAny"):
    tab, row = PLACES[after]
    p = dict(id=id, asset=asset, label=label, description=desc, donor=donor, state=state, menu=menu, buildTab=tab,
             buildRow=row, mass=mass, snapping=snap, bounds=dict(center=[0, bounds[1]/2, 0], size=bounds),
             visual=dict(clearDonor=True, fitInteraction=True, meshes=meshes), sockets=sockets, cost=cost)
    if beh: p["behaviour"] = beh
    return p
for old in M.OUT.glob("ma_*.obj"): old.unlink()
M.ink()
drill = M.meshes("drill", M.drill)+M.meshes("spin_bit", M.drill_bit, (0,2.09,0), [180,0,0])
saw = M.meshes("saw", M.saw)+M.meshes("spin_saw", M.saw_blade, (0,1.52,0), [90,0,0])
turret = M.meshes("turret", M.turret)+M.meshes("yaw", M.turret_yaw)+M.meshes("aim", M.turret_gun, (0,M.HINGE,0))
def label(text, pos, rot, w=.11): return dict(shape="text", text=text, position=pos, rotation=rot, scale=[w,.04,1], textColor=[.1,.1,.1])
def item(id, name, make, stack=20): return dict(id=id, name=name, mass=1, maxStack=stack, model=dict(meshes=M.meshes(name.lower().replace(" ", "_"), make)))
def works(x, z, power=True):
    """Item pipes left and right, then power and signal at the back."""
    return [sock(0,"item",[x,.16,0],None,True), sock(1,"item",[-x,.16,0],None,True), sock(2,"power",[.16,.16,-z]) if power else None, sock(3 if power else 2,"signal",[-.16,.16,-z])]
def lamp(x, y, z, up=False):
    """The status light. Its glass is coloured by the game."""
    return M.meshes("lampseat", M.lamp_ring, (x,y,z), None if up else [90,0,0])+M.meshes("lamp", M.lamp, (x,y,z), None if up else [90,0,0])
def scaled(meshes, y):
    for m in meshes: m["scale"] = [1,y,1]
    return meshes
def screen(channel, pos, size, tilt=0, colour=[.45,.95,1], columns=16):
    """A dark panel with writing that the mod fills in. It faces +Z, leaning back by tilt degrees."""
    return dict(screen=channel, position=pos, rotation=[tilt,180,0], scale=[*size,1], color=[.05,.07,.09], textColor=colour, columns=columns)
kiln = M.meshes("kiln", M.kiln)+M.meshes("fire_kiln", M.kiln_fire)
press = M.meshes("press", M.press)+M.meshes("ram_press", M.press_ram)
smelter = M.meshes("smelter", M.smelter)+M.meshes("fire_smelter", M.smelter_fire)
blast = part(27110, "MABlastThruster", "Blast Thruster", "Attach to any surface. Up to four times the push of a Wood-Powered Thruster. Burns only charcoal or Star Fuel.", None, "auto",
     [.94,1.15,.94], M.meshes("blast", M.blast),
     [sock(0,"signal",[.48,.12,.12]), sock(1,"signal",[-.48,.12,.12]), sock(2,"item",[.48,.12,-.12],None,True), sock(3,"item",[-.48,.12,-.12],None,True)],
     {"27112":20,"112":10}, "Propulsion", 120, "WoodThrusterState", "WoodThruster")
blast["visual"]["clearDonor"] = False
exec((pathlib.Path(__file__).parent/"industry.py").read_text(encoding="utf-8"))
pack = dict(id="stellardrive.materialautomation", name="Material Automation", version="0.9.0",
 attach=[dict(id="ma_pipe_sockets", menu="auto", socket=dict(type="item", face="front"),
     exclude=["MAWoodDrill","MAAutoMiner","MAFeeder","MASorter","MAStockMonitor","MATrashChute","MAShipSaw","MAKiln","MAFuelPress","MASmelter","MABlastThruster"]+NEW)],
 items=[item(27110, "Charcoal", M.charcoal), item(27111, "Star Fuel", M.star_fuel), item(27112, "Steel", M.steel), item(27113, "Laser Core", M.laser_core), item(27114, "Star Core", M.star_core)]+ITEMS,
 parts=[
  part(27100, "MAWoodDrill", "Ship Drill", "Attach to a wall at the front of your ship. The drill points straight out from the wall. Breaks rocks in its path and sends the materials through its pipes.", "ma_drill", "config",
     [.94,.82,.92], drill,
     [sock(0,"item",[.48,.14,0],None,True), sock(1,"item",[-.48,.14,0],None,True)],
     {"110":20,"101":5}, "Harvesting", 40),
  part(27101, "MAAutoMiner", "Laser Turret", "Attach to any surface. Uses power to aim at rocks it can see and burn them away in a moment. Pick which materials it shoots. Reaches 50 m. Put a Laser Core or Star Core in it to reach further.", "ma_miner", "config",
     [.94,.95,.94], turret,
     [sock(0,"item",[0,.13,-.48]), sock(1,"power",[.48,.13,0]), sock(2,"signal",[-.48,.13,0])],
     {"101":40,"112":30,"102":20}, "Harvesting", 80),
  part(27102, "MAPipeJunction", "Pipe Junction", "Attach to any surface. Joins up to four item pipes into one.", None, "auto",
     [.27,.18,.27], M.meshes("junction", M.junction),
     [sock(0,"item",[0,.08,.13],None,True), sock(1,"item",[.13,.08,0],None,True), sock(2,"item",[0,.08,-.13],None,True), sock(3,"item",[-.13,.08,0],None,True)],
     {"101":2}, "Logistics", 5, "SignalSplitterState", "SignalSplitter"),
  part(27103, "MAFeeder", "Auto-Feeder", "Keeps fuel and ice in the machines on its pipes, taken from the chests on its pipes. Pick which fuels to use.", "ma_feeder", "panel",
     [.56,.64,.5], M.meshes("feeder", M.feeder),
     [sock(0,"item",[0,.14,-.28],None,True), sock(1,"item",[0,.14,.28],None,True)],
     {"101":8,"112":4}, "Logistics"),
  part(27104, "MASorter", "Sorter", "Takes items from IN. Materials you pick go to MATCH and everything else goes to REST.", "ma_sorter", "panel",
     [.58,.46,.5], M.meshes("sorter", M.sorter) + [label("IN",[0,.434,-.135],[90,0,0]), label("MATCH",[.11,.434,.143],[90,0,0]), label("REST",[-.11,.434,.143],[90,0,0])],
     [sock(0,"item",[0,.14,-.28]), sock(1,"item",[.32,.14,0]), sock(2,"item",[-.32,.14,0])],
     {"101":8,"112":4}, "Logistics"),
  part(27105, "MAStockMonitor", "Stock Monitor", "Counts a material in the connected chests. Its signal turns on when you run low and off when you are full.", "ma_monitor", "panel",
     [.58,.66,.5], M.meshes("monitor", M.monitor),
     [sock(0,"item",[0,.14,-.28],None,True), sock(1,"item",[0,.14,.28],None,True), sock(2,"signal",[.32,.14,0])],
     {"101":6,"112":6,"102":2}, "Monitoring"),
  part(27106, "MAShipSaw", "Ship Saw", "Attach to a wall at the front of your ship. The blade points straight out from the wall. Cuts trees in its path and sends the wood through its pipes.", "ma_saw", "config",
     [.94,.62,.66], saw,
     [sock(0,"item",[.48,.30,-.15],None,True), sock(1,"item",[-.48,.30,-.15],None,True)],
     {"110":15,"101":10}, "Harvesting", 30),
  part(27107, "MAKiln", "Kiln", "Bakes wood into charcoal, a better fuel for thrusters and generators. Needs no power.", "ma_kiln", "config",
     [.94,1.07,.90], kiln, [s for s in works(.48,.46,False) if s], {"101":15,"102":5}, "Processing", 60),
  part(27108, "MAFuelPress", "Fuel Press", "Uses power to press charcoal and a Stellar Shard into Star Fuel, the strongest fuel.", "ma_press", "config",
     [.86,1.27,.70], press, works(.44,.36), {"101":20,"112":15,"102":5}, "Processing", 80),
  part(27109, "MASmelter", "Smelter", "Uses power to smelt iron and charcoal into steel. Also makes laser cores once they are researched.", "ma_smelter", "config",
     [.94,1.0,.80], smelter, works(.48,.41), {"101":30,"112":15}, "Processing", 100),
  part(27111, "MATrashChute", "Trash Chute", "Destroys what you have too much of in the chests on its pipes. Pick the materials and how many to keep. They are gone for good.", "ma_trash", "panel",
     [.56,1.0,.5], M.meshes("trash", M.trash_chute),
     [sock(0,"item",[0,.14,-.28],None,True), sock(1,"item",[0,.14,.28],None,True)],
     {"101":8}, "Logistics"),
  blast]+PARTS,
 research=[
  dict(id=27100, name="Item Pipes", position=[2,0], requires=[17], parts=["MAPipeJunction","MAFeeder","MASorter","MATrashChute"], cost={"101":20,"112":10}),
  dict(id=27101, name="Laser Mining", position=[2,2], requires=[2], parts=["MAAutoMiner"], cost={"101":40,"112":20,"102":10}),
  dict(id=27102, name="Stock Control", position=[4,0], requires=[27100], parts=["MAStockMonitor"], cost={"101":15,"112":15}),
  dict(id=27103, name="Charcoal", position=[4,1], requires=[27100], parts=["MAKiln"], cost={"110":40,"101":15}),
  dict(id=27104, name="Star Fuel", position=[5,1], requires=[27103], parts=["MAFuelPress"], cost={"101":25,"112":20,"103":2}),
  dict(id=27105, name="Steelmaking", position=[5,2], requires=[27103], parts=["MASmelter"], cost={"101":60,"112":20}),
  dict(id=27106, name="Blast Propulsion", position=[6,3], requires=[27105], parts=["MABlastThruster"], cost={"101":60,"112":40,"102":20}),
  # The research screen lists parts only, so these show the machine that makes the core.
  dict(id=27107, name="Laser Core", position=[6,2], requires=[27105], parts=["MASmelter"], cost={"101":40,"112":30,"102":30}),
  dict(id=27108, name="Star Core", position=[7,1], requires=[27107], parts=["MASmelter"], cost={"101":60,"112":40,"103":5})]+RESEARCH)
out = pathlib.Path(__file__).resolve().parent.parent/"content/pack.json"
out.write_text(json.dumps(pack, indent=1)); print("parts", len(pack["parts"]))
