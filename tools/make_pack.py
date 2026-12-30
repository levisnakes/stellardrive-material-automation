"""Writes content/pack.json, the list of parts, research and shapes the mod adds."""
import json, pathlib
WOOD, STEEL, DARK, ORANGE = [.45,.29,.16], [.55,.57,.60], [.16,.17,.19], [.92,.48,.12]
GREEN, BLUE, YELLOW = [.25,.70,.35], [.22,.50,.85], [.90,.75,.20]
def m(shape, pos, scale, color, rot=None):
    d = dict(shape=shape, position=pos, scale=scale, color=color)
    if rot: d["rotation"] = rot
    return d
def auger(pos, scale, color): return dict(resource="ma_auger.obj", position=pos, scale=scale, color=color)
def sock(i, t, pos, facing=None, relayed=False):
    d = dict(id=i, type=t, position=pos)
    if facing: d["facing"] = facing
    if relayed: d["relayed"] = True
    return d
def part(id, asset, label, desc, beh, menu, bounds, meshes, sockets, cost, after, mass=20, state="StorageState", donor="StorageChest"):
    p = dict(id=id, asset=asset, label=label, description=desc, donor=donor, state=state, menu=menu, buildTab="Automation",
             buildRow=after, mass=mass, snapping="PreciseOnFloor", bounds=dict(center=[0, bounds[1]/2, 0], size=bounds),
             visual=dict(clearDonor=True, fitInteraction=True, meshes=meshes), sockets=sockets, cost=cost)
    if beh: p["behaviour"] = beh
    return p
def frame(w, h, color, t=.1):
    k = w/2 - t/2
    return [m("cube", [x, h/2, z], [t, h, t], color) for x in (-k, k) for z in (-k, k)]
drill = [m("cube",[0,.22,-.1],[.7,.44,.6],WOOD), m("cube",[0,.55,-.02],[.56,.56,.64],STEEL), m("cube",[0,.86,-.02],[.4,.08,.44],DARK),
    m("cube",[0,.55,.34],[.44,.44,.1],DARK), dict(resource="ma_auger.obj",position=[0,.55,1.95],rotation=[-90,0,0],scale=[1.3,1,1.3],color=STEEL)]
miner = frame(1.2, 1.5, STEEL, .12) + [m("cube", [0,.06,0], [1.24,.12,1.24], DARK), m("cube", [0,1.5,0], [1.24,.16,1.24], ORANGE),
    m("cube", [0,1.75,0], [.7,.36,.7], STEEL), m("cylinder", [0,1.98,0], [.4,.06,.4], ORANGE),
    m("sphere", [0,2.1,0], [.26,.26,.26], BLUE), auger([0,.1,0], [1.15,.85,1.15], ORANGE)]
saw = [m("cube",[0,.22,-.1],[.7,.44,.6],WOOD), m("cube",[0,.5,-.1],[.5,.2,.4],STEEL), m("cylinder",[0,.66,-.1],[.2,.12,.2],DARK),
    m("cube",[.16,.45,.65],[.1,.1,1.3],DARK), m("cube",[-.16,.45,.65],[.1,.1,1.3],DARK), m("cylinder",[0,.52,1.35],[.18,.1,.18],DARK),
    m("cube",[0,.45,1.22],[.42,.08,.16],DARK), dict(resource="ma_sawblade.obj",position=[0,.55,1.35],scale=[1,1,1],color=[.75,.77,.8])]
def box(color, h=.4): return [m("cube", [0,h/2,0], [.7,h,.7], STEEL), m("cube", [0,h+.02,0], [.74,.05,.74], DARK), m("cube", [0,h+.06,0], [.4,.05,.4], color)]
def label(text, pos, rot): return dict(shape="text", text=text, position=pos, rotation=rot, scale=[.1,.1,.1], textColor=[1,1,1])
pack = dict(id="stellardrive.materialautomation", name="Material Automation", version="0.3.0",
 attach=[dict(id="ma_pipe_sockets", menu="auto", socket=dict(type="item", face="front"),
     exclude=["MAWoodDrill","MAAutoMiner","MAFeeder","MASorter","MAStockMonitor","MAShipSaw"])],
 parts=[
  part(27100, "MAWoodDrill", "Ship Drill", "Place on the floor at the front of your ship with the drill facing out. Breaks rocks in its path and sends the materials through its pipes.", "ma_drill", "config",
     [.8,.9,.8], drill, [sock(0,"item",[.45,.25,-.1],None,True), sock(1,"item",[-.45,.25,-.1],None,True)], {"110":20,"101":5}, 0, 40),
  part(27101, "MAAutoMiner", "Auto Miner", "Uses power to break the rocks around your ship. Pick which materials it mines.", "ma_miner", "config",
     [1.2,2.0,1.2], miner, [sock(0,"item",[0,.5,-.66]), sock(1,"power",[.66,.5,0]), sock(2,"signal",[-.66,.5,0])], {"101":40,"112":20,"102":10}, 0, 80),
  part(27102, "MAPipeJunction", "Pipe Junction", "Joins up to four item pipes into one.", None, "auto",
     [.5,.4,.5], [m("cube",[0,.18,0],[.4,.36,.4],STEEL), m("cube",[0,.38,0],[.3,.05,.3],ORANGE)],
     [sock(0,"item",[0,.18,.25],None,True), sock(1,"item",[.25,.18,0],None,True), sock(2,"item",[0,.18,-.25],None,True), sock(3,"item",[-.25,.18,0],None,True)],
     {"101":2}, 1, 5, "SignalSplitterState", "SignalSplitter"),
  part(27103, "MAFeeder", "Auto-Feeder", "Keeps wood and ice in the machines on its pipes, taken from the chests on its pipes.", "ma_feeder", "panel",
     [.7,.5,.7], box(GREEN), [sock(0,"item",[0,.2,-.4],None,True), sock(1,"item",[0,.2,.4],None,True)], {"101":8,"112":4}, 1),
  part(27104, "MASorter", "Sorter", "Takes items from IN. Materials you pick go to MATCH and everything else goes to REST.", "ma_sorter", "panel",
     [.7,.5,.7], box(BLUE) + [label("IN",[0,.42,-.3],[90,180,0]), label("MATCH",[.28,.48,0],[90,90,0]), label("REST",[-.28,.48,0],[90,270,0])],
     [sock(0,"item",[0,.2,-.4]), sock(1,"item",[.4,.2,0]), sock(2,"item",[-.4,.2,0])], {"101":8,"112":4}, 1),
  part(27105, "MAStockMonitor", "Stock Monitor", "Counts a material in the connected chests. Its signal turns on when you run low and off when you are full.", "ma_monitor", "panel",
     [.7,.5,.7], box(YELLOW), [sock(0,"item",[0,.2,-.4],None,True), sock(1,"item",[0,.2,.4],None,True), sock(2,"signal",[.4,.2,0])], {"101":6,"112":6,"102":2}, 1),
  part(27106, "MAShipSaw", "Ship Saw", "Place on the floor at the front of your ship with the blade facing out. Cuts trees in its path and sends the wood through its pipes.", "ma_saw", "config",
     [.8,.75,.8], saw, [sock(0,"item",[.45,.25,-.1],None,True), sock(1,"item",[-.45,.25,-.1],None,True)], {"110":15,"101":10}, 0, 30)],
 research=[
  dict(id=27100, name="Item Pipes", position=[3,5], requires=[17], parts=["MAPipeJunction","MAFeeder","MASorter"], cost={"101":20,"112":10}),
  dict(id=27101, name="Auto Mining", position=[3,6], requires=[2], parts=["MAAutoMiner"], cost={"101":40,"112":20,"102":10}),
  dict(id=27102, name="Stock Control", position=[4,5], requires=[1,27100], parts=["MAStockMonitor"], cost={"101":15,"112":15})])
out = pathlib.Path(__file__).resolve().parent.parent/"content/pack.json"
out.write_text(json.dumps(pack, indent=1)); print("parts", len(pack["parts"]))
