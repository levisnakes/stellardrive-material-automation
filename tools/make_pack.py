"""Writes content/pack.json, the list of parts, research and shapes the mod adds."""
import json, pathlib
import models as M
def sock(i, t, pos, facing=None, relayed=False):
    d = dict(id=i, type=t, position=pos)
    if facing: d["facing"] = facing
    if relayed: d["relayed"] = True
    return d
def part(id, asset, label, desc, beh, menu, bounds, meshes, sockets, cost, after, mass=20, state="StorageState", donor="StorageChest", snap="PreciseOnFloor"):
    p = dict(id=id, asset=asset, label=label, description=desc, donor=donor, state=state, menu=menu, buildTab="Automation",
             buildRow=after, mass=mass, snapping=snap, bounds=dict(center=[0, bounds[1]/2, 0], size=bounds),
             visual=dict(clearDonor=True, fitInteraction=True, meshes=meshes), sockets=sockets, cost=cost)
    if beh: p["behaviour"] = beh
    return p
for old in M.OUT.glob("ma_*.obj"): old.unlink()
M.ink()
drill = M.meshes("drill", M.drill)+M.meshes("spin_bit", M.drill_bit, (0,2.09,0), [180,0,0])
saw = M.meshes("saw", M.saw)+M.meshes("spin_saw", M.saw_blade, (0,1.52,0), [90,0,0])
turret = M.meshes("turret", M.turret)+M.meshes("yaw", M.turret_yaw)+M.meshes("aim", M.turret_gun, (0,M.HINGE,0))
def label(text, pos, rot, w=.11): return dict(shape="text", text=text, position=pos, rotation=rot, scale=[w,.04,1], textColor=[.1,.1,.1])
pack = dict(id="stellardrive.materialautomation", name="Material Automation", version="0.6.0",
 attach=[dict(id="ma_pipe_sockets", menu="auto", socket=dict(type="item", face="front"),
     exclude=["MAWoodDrill","MAAutoMiner","MAFeeder","MASorter","MAStockMonitor","MAShipSaw"])],
 parts=[
  part(27100, "MAWoodDrill", "Ship Drill", "Attach to a wall at the front of your ship. The drill points straight out from the wall. Breaks rocks in its path and sends the materials through its pipes.", "ma_drill", "config",
     [.94,.82,.92], drill,
     [sock(0,"item",[.48,.14,0],None,True), sock(1,"item",[-.48,.14,0],None,True)],
     {"110":20,"101":5}, 0, 40, snap="PreciseOnAny"),
  part(27101, "MAAutoMiner", "Laser Turret", "Attach to any surface. Uses power to aim at rocks it can see and burn them away in a moment. Pick which materials it shoots.", "ma_miner", "config",
     [.94,.95,.94], turret,
     [sock(0,"item",[0,.13,-.48]), sock(1,"power",[.48,.13,0]), sock(2,"signal",[-.48,.13,0])],
     {"101":40,"112":30,"102":20}, 0, 80, snap="PreciseOnAny"),
  part(27102, "MAPipeJunction", "Pipe Junction", "Joins up to four item pipes into one.", None, "auto",
     [.27,.18,.27], M.meshes("junction", M.junction),
     [sock(0,"item",[0,.08,.13],None,True), sock(1,"item",[.13,.08,0],None,True), sock(2,"item",[0,.08,-.13],None,True), sock(3,"item",[-.13,.08,0],None,True)],
     {"101":2}, 1, 5, "SignalSplitterState", "SignalSplitter"),
  part(27103, "MAFeeder", "Auto-Feeder", "Keeps wood and ice in the machines on its pipes, taken from the chests on its pipes.", "ma_feeder", "panel",
     [.56,.64,.5], M.meshes("feeder", M.feeder),
     [sock(0,"item",[0,.14,-.28],None,True), sock(1,"item",[0,.14,.28],None,True)],
     {"101":8,"112":4}, 1),
  part(27104, "MASorter", "Sorter", "Takes items from IN. Materials you pick go to MATCH and everything else goes to REST.", "ma_sorter", "panel",
     [.58,.46,.5], M.meshes("sorter", M.sorter) + [label("IN",[0,.434,-.135],[90,0,0]), label("MATCH",[.11,.434,.143],[90,0,0]), label("REST",[-.11,.434,.143],[90,0,0])],
     [sock(0,"item",[0,.14,-.28]), sock(1,"item",[.32,.14,0]), sock(2,"item",[-.32,.14,0])],
     {"101":8,"112":4}, 1),
  part(27105, "MAStockMonitor", "Stock Monitor", "Counts a material in the connected chests. Its signal turns on when you run low and off when you are full.", "ma_monitor", "panel",
     [.58,.66,.5], M.meshes("monitor", M.monitor),
     [sock(0,"item",[0,.14,-.28],None,True), sock(1,"item",[0,.14,.28],None,True), sock(2,"signal",[.32,.14,0])],
     {"101":6,"112":6,"102":2}, 1),
  part(27106, "MAShipSaw", "Ship Saw", "Attach to a wall at the front of your ship. The blade points straight out from the wall. Cuts trees in its path and sends the wood through its pipes.", "ma_saw", "config",
     [.94,.62,.66], saw,
     [sock(0,"item",[.48,.30,-.15],None,True), sock(1,"item",[-.48,.30,-.15],None,True)],
     {"110":15,"101":10}, 0, 30, snap="PreciseOnAny")],
 research=[
  dict(id=27100, name="Item Pipes", position=[2,0], requires=[17], parts=["MAPipeJunction","MAFeeder","MASorter"], cost={"101":20,"112":10}),
  dict(id=27101, name="Laser Mining", position=[2,2], requires=[2], parts=["MAAutoMiner"], cost={"101":40,"112":20,"102":10}),
  dict(id=27102, name="Stock Control", position=[3,0], requires=[27100], parts=["MAStockMonitor"], cost={"101":15,"112":15})])
out = pathlib.Path(__file__).resolve().parent.parent/"content/pack.json"
out.write_text(json.dumps(pack, indent=1)); print("parts", len(pack["parts"]))
