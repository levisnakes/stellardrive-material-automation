"""Builds the mod's models and ink texture into content/. One .obj per colour, in the game's own ten-colour palette.
Everything is drawn in game space: X right, Y up, Z forward."""
import math, pathlib
import numpy as np
OUT = pathlib.Path(__file__).resolve().parent.parent/"content"
MID, DARK, LIGHT = [.70,.70,.70], [.30,.30,.30], [.90,.90,.90]
YELLOW, GREEN, BLUE, BROWN, ORANGE = [1,.89,.25], [.40,.80,.51], [.20,.53,.75], [.66,.45,.29], [1,.54,.24]
A = np.array

# ---- closed shapes, each a triangle array (n,3,3) ----
def fix(t):
    """Points every face outwards. Works because each shape is closed."""
    t = A(t, float); t = t[np.linalg.norm(np.cross(t[:,1]-t[:,0], t[:,2]-t[:,0]), axis=1) > 1e-10]
    return t if np.einsum('ij,ij->', t[:,0], np.cross(t[:,1], t[:,2])) > 0 else t[:,::-1]
def loft(rings, closed=False):
    t, n = [], len(rings[0]); pairs = list(zip(rings, rings[1:]))+([(rings[-1], rings[0])] if closed else [])
    for a, b in pairs:
        for i in range(n): j = (i+1) % n; t += [[a[i],b[i],b[j]],[a[i],b[j],a[j]]]
    if not closed:
        for r, s in ((rings[0],1),(rings[-1],-1)):
            c = np.mean(r, 0)
            for i in range(n): p = [c, r[i], r[(i+1)%n]]; t.append(p if s > 0 else p[::-1])
    return fix(t)
def outline(w, d, r, seg=3):
    r = min(r, w/2-1e-3, d/2-1e-3); p = []
    for cx, cz, a in ((w/2-r,d/2-r,0),(-w/2+r,d/2-r,90),(-w/2+r,-d/2+r,180),(w/2-r,-d/2+r,270)):
        for k in range(seg+1): b = math.radians(a+90*k/seg); p.append((cx+r*math.cos(b), cz+r*math.sin(b)))
    return p
def box(c, s, r=.05, bevel=.03, seg=3):
    """A block with rounded upright corners and bevelled top and bottom."""
    y0, y1 = c[1]-s[1]/2, c[1]+s[1]/2; bevel = min(bevel, s[1]/2-1e-3)
    return loft([[(c[0]+x, y, c[2]+z) for x, z in outline(s[0]-2*i, s[2]-2*i, max(r-i,.004), seg)] for y, i in ((y0,bevel),(y0+bevel,0),(y1-bevel,0),(y1,bevel))])
def lathe(prof, n=20, ring=False):
    """Spins (radius, height) pairs around Y. ring=True joins the last pair to the first."""
    return loft([[(max(r,1e-4)*math.cos(2*math.pi*i/n), y, max(r,1e-4)*math.sin(2*math.pi*i/n)) for i in range(n)] for r, y in prof], ring)
def tube(path, r=.028, n=8, loop=False):
    P = A(path, float); m = len(P); rings = []
    d = [P[(i+1)%m]-P[i] for i in range(m if loop else m-1)]; d = [x/np.linalg.norm(x) for x in d]
    ref = A([0,1,0]) if abs(d[0][1]) < .9 else A([1,0,0]); u = np.cross(d[0], ref); u /= np.linalg.norm(u)
    for i in range(m):
        a = d[i-1] if (i or loop) else d[0]; b = d[i % len(d)] if (loop or i < m-1) else d[-1]; t = a+b; t /= np.linalg.norm(t)
        u = u-t*(u@t); u /= np.linalg.norm(u); w = np.cross(t, u); k = 1/max(.5, a@t)
        bend = b-a; bend = bend/np.linalg.norm(bend) if np.linalg.norm(bend) > 1e-6 else None
        ring = []
        for j in range(n):
            q = 2*math.pi*(j+.5)/n; o = r*(math.cos(q)*u+math.sin(q)*w)
            if bend is not None: o = o+bend*(o@bend)*(k-1)
            ring.append(P[i]+o)
        rings.append(ring)
    return loft(rings, loop)
def chamfer(pts, c):
    """Cuts the corners off a loop of points, like the game's pipe frames."""
    P = [A(p, float) for p in pts]; out = []
    for i, p in enumerate(P):
        for q in (P[i-1], P[(i+1)%len(P)]): v = q-p; out.append(p+v/np.linalg.norm(v)*c)
    return out
def flight(length, turns, radius, inner=.05, thick=.045, steps=96):
    """A spiral blade along Y, from the tip at 0. radius(t) shapes it. Wound to match the way Spinner turns."""
    rings = []
    for s in range(steps+1):
        t = s/steps; a = -2*math.pi*turns*t; y = length*t; r = max(radius(t), inner+.004); c, d = math.cos(a), math.sin(a); h = thick/2
        rings.append([(inner*c,y-h,inner*d),(r*c,y-h*.35,r*d),(r*c,y+h*.35,r*d),(inner*c,y+h,inner*d)])
    return loft(rings)
def arc(r, y, a0, a1, w=.09, h=.05, n=18):
    rings = []
    for i in range(n+1):
        a = math.radians(a0+(a1-a0)*i/n); c, s = math.cos(a), math.sin(a)
        rings.append([((r+e)*c, y+f, (r+e)*s) for e, f in ((-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2))])
    return loft(rings)
def blade(r=.52, teeth=22, t=.022):
    p = []
    for i in range(teeth):
        a, b = 2*math.pi*i/teeth, 2*math.pi*(i+1)/teeth
        p += [(r*math.cos(a), r*math.sin(a)), ((r-.09)*math.cos(a+.03), (r-.09)*math.sin(a+.03)), ((r-.03)*math.cos(b-.05), (r-.03)*math.sin(b-.05))]
    return loft([[(x*k, y, z*k) for x, z in p] for y, k in ((-t/2,1),(t/2,1))])
def arrow(c, ang, s=.12, h=.03):
    p = [(-.18,-.5),(.18,-.5),(.18,.05),(.5,.05),(0,.55),(-.5,.05),(-.18,.05)]; a = math.radians(ang); q = [(s*(x*math.cos(a)+z*math.sin(a))+c[0], s*(-x*math.sin(a)+z*math.cos(a))+c[2]) for x, z in p]
    return loft([[(x,y,z) for x, z in q] for y in (c[1], c[1]+h)])
def rot(t, x=0, y=0, z=0):
    x, y, z = map(math.radians, (x,y,z)); c, s = math.cos, math.sin
    X = A([[1,0,0],[0,c(x),-s(x)],[0,s(x),c(x)]]); Y = A([[c(y),0,s(y)],[0,1,0],[-s(y),0,c(y)]]); Z = A([[c(z),-s(z),0],[s(z),c(z),0],[0,0,1]])
    return t@(Y@X@Z).T
def at(t, *p): return t+A(p, float)
def along_z(t, *p): return at(rot(t, x=90), *p)   # shape's +Y becomes +Z
def bolts(pts, r=.018, h=.02): return [at(lathe([(0,0),(r,0),(r*.8,h),(0,h)], 6), *p) for p in pts]
def port(x, y, z, ang, size=.17):
    """Housing that a cable socket sits on. The outer face is at (x, z)."""
    a = math.radians(ang); d = size*.55; c = (x-math.sin(a)*d/2, y, z-math.cos(a)*d/2)
    return at(rot(box((0,0,0), (size,size,d), .02, .025, 1), y=ang), *c)

# ---- parts: colour name -> list of shapes ----
# The drill and saw are drawn standing up with the tool along +Z, then on_wall() turns them for the game,
# which puts a part's underside (Y = 0) against the wall and its +Y straight out. +Z then points up the wall.
def on_wall(model, back, middle):
    """back: the Z of the mounting face. middle: the height that becomes the centre."""
    return {k: [np.stack([-t[...,0], t[...,2]-back, t[...,1]-middle], -1) for t in v] for k, v in model.items()}
DRILL_BACK, DRILL_MID, SAW_BACK, SAW_MID = -.47, .465, -.42, .42
def drill():
    side = lambda x: tube(chamfer([(x,.05,-.42),(x,.88,-.42),(x,.88,.30),(x,.05,.30)], .17), loop=True)
    plate = along_z(box((0,0,0),(.90,.09,.90),.10,.025), 0,DRILL_MID,-.425)
    light = [along_z(lathe([(0,-.33),(.20,-.33),(.25,-.28),(.25,.02),(.29,.05),(.29,.13),(.25,.16),(.22,.26),(0,.26)]), 0,DRILL_MID,0), port(.47,DRILL_MID,-.33,90), port(-.47,DRILL_MID,-.33,-90)]
    dark = [plate, along_z(lathe([(0,-.42),(.30,-.42),(.30,-.36),(.22,-.32),(0,-.32)]), 0,DRILL_MID,0), along_z(lathe([(0,.25),(.24,.25),(.26,.28),(.26,.35),(.20,.41),(0,.41)]), 0,DRILL_MID,0),
        along_z(lathe([(.24,-.20),(.275,-.20),(.275,-.14),(.24,-.14)], ring=True), 0,DRILL_MID,0)]
    blue = [box((0,.77,-.08),(.30,.16,.34),.05,.03)]
    yellow = [side(.41), side(-.41)]+[tube([(-.41,y,z),(.41,y,z)]) for y, z in ((.05,.13),(.88,-.25),(.88,.13))]
    nuts = [along_z(b, x, DRILL_MID+y, -.38) for x in (-.30,.30) for y in (-.36,.36) for b in bolts([(0,0,0)], .03, .025)]
    return on_wall(dict(light=light, dark=dark, blue=blue, yellow=yellow, mid=[box((0,.86,-.08),(.18,.05,.22),.03,.015)]+nuts+bolts([(.11,.85,.05),(-.11,.85,.05),(.11,.85,-.21),(-.11,.85,-.21)])), DRILL_BACK, DRILL_MID)
def drill_bit():
    """Tip at 0, back at 1.25."""
    r = lambda t: .05+.31*min(1, t*1.25)**.8
    return dict(mid=[flight(1.10, 4.0, r, .06, .06), ], dark=[lathe([(0,-.05),(.03,0),(.085,.20),(.10,1.27),(0,1.27)], 12)])
def saw():
    light = [box((0,.27,-.10),(.80,.30,.56),.08,.03), port(.47,.27,-.12,90), port(-.47,.27,-.12,-90)]
    dark = [along_z(box((0,0,0),(.90,.08,.62),.08,.025), 0,SAW_MID,-.38), box((0,.45,-.10),(.84,.10,.60),.09,.03), at(lathe([(0,0),(.045,0),(.045,.10),(.085,.24),(.085,.27),(.06,.27),(.05,.16),(0,.16)], 14), -.24,.48,-.26),
        at(lathe([(0,-.05),(.10,-.05),(.10,.05),(.07,.08),(0,.08)], 14), 0,.47,1.10)]
    blue = [box((.12,.57,-.12),(.34,.18,.36),.05,.03)]+[box((x,.30,.185),(.07,.26,.03),.01,.01) for x in (-.18,0,.18)]
    yellow = [tube([(s*.32,.44,.12),(s*.32,.52,.40),(s*.24,.52,.62),(s*.06,.52,1.06)], .03) for s in (1,-1)]+[tube([(-.31,.52,.45),(.31,.52,.45)], .026), at(arc(.56,.42,200,340), 0,0,1.10)]
    yellow += [tube([(s*.53,.42,.93),(s*.40,.50,.72),(s*.20,.52,.72)], .02) for s in (1,-1)]
    nuts = [along_z(b, x, y, -.34) for x in (-.37,.37) for y in (.18,.66) for b in bolts([(0,0,0)], .03, .025)]
    return on_wall(dict(light=light, dark=dark, blue=blue, yellow=yellow, mid=[box((.12,.67,-.12),(.20,.04,.22),.03,.012)]+nuts+bolts([(x,.50,.12) for x in (.36,-.36)])), SAW_BACK, SAW_MID)
def saw_blade(): return dict(light=[blade()], dark=[lathe([(0,-.03),(.13,-.03),(.13,.03),(0,.03)], 14)]+[at(lathe([(0,-.02),(.022,-.02),(.022,.02),(0,.02)], 8), .22*math.cos(a), 0, .22*math.sin(a)) for a in np.arange(5)*2*math.pi/5])
# The turret: a fixed base, a yoke that turns round, and a gun that tilts on the hinge at HINGE.
HINGE = .72
def turret():
    light = [lathe([(0,.05),(.36,.05),(.38,.08),(.36,.20),(.27,.27),(0,.27)], 24), port(0,.13,-.47,180), port(.47,.13,0,90), port(-.47,.13,0,-90)]
    dark = [box((0,.035,0),(.88,.07,.88),.16,.025), lathe([(0,.25),(.25,.25),(.25,.30),(0,.30)], 24)]
    yellow = [lathe([(.36,.10),(.405,.12),(.405,.17),(.36,.19)], 24, True)]
    mid = bolts([(x,.065,z) for x in (-.34,.34) for z in (-.34,.34)], .035, .03)+[box((0,.11,.40),(.20,.09,.10),.02,.02)]
    return dict(light=light, dark=dark, yellow=yellow, mid=mid)
def turret_yaw():
    arm = lambda s: loft([[(s*x,y,z) for y, z in ((.36,-.17),(.36,.17),(.60,.13),(HINGE+.08,.10),(HINGE+.12,0),(HINGE+.08,-.10),(.60,-.13))] for x in (.225,.30)])
    return dict(light=[arm(1), arm(-1)], dark=[lathe([(0,.30),(.29,.30),(.32,.33),(.32,.36),(.29,.39),(0,.39)], 24)],
        blue=[at(rot(lathe([(0,0),(.085,0),(.085,.03),(.06,.055),(0,.055)], 14), z=-90*s), s*.295, HINGE, 0) for s in (1,-1)])
def turret_gun():
    """Drawn round the hinge, pointing along +Z. The barrel ends at .95."""
    rings = [along_z(lathe([(.062,z),(.10,z),(.10,z+.035),(.062,z+.035)], 16, True), 0,0,0) for z in (.40,.48,.56)]
    return dict(light=[box((0,0,.02),(.40,.26,.52),.06,.04), along_z(lathe([(0,.27),(.12,.27),(.12,.33),(.09,.38),(0,.38)], 18), 0,0,0)],
        dark=[along_z(lathe([(0,.30),(.06,.30),(.06,.80),(.095,.84),(.095,.94),(.07,.95),(.05,.93),(0,.93)], 18), 0,0,0), box((0,0,-.27),(.30,.18,.08),.03,.02), box((0,-.15,.10),(.16,.08,.26),.03,.02)],
        blue=[box((0,.16,-.04),(.24,.09,.30),.04,.025)], yellow=rings, orange=[along_z(lathe([(0,.925),(.048,.925),(.030,.945),(0,.95)], 14), 0,0,0), box((0,.215,-.04),(.07,.03,.18),.02,.01)])
def junction():
    body = [box((0,.08,0),(.13,.13,.25),.03,.025,2), box((0,.08,0),(.25,.13,.13),.03,.025,2)]
    return dict(light=body, dark=[box((0,.15,0),(.10,.03,.10),.02,.01), box((0,.0125,0),(.19,.025,.19),.03,.006)], orange=[at(lathe([(0,0),(.03,0),(.026,.02),(0,.02)], 10), 0,.16,0)])
def cabinet():
    return dict(light=[box((0,.20,0),(.52,.32,.44),.07,.03), port(0,.14,-.27,180,.15)], dark=[box((0,.37,0),(.56,.08,.48),.08,.025)]+[box((x,.03,z),(.10,.06,.10),.025,.012) for x in (-.18,.18) for z in (-.14,.14)])
def merge(a, b): return {k: a.get(k, [])+b.get(k, []) for k in {**a, **b}}
def feeder():
    hop = at(rot(loft([[(x,y,z) for x, z in outline(w,w,.05)] for y, w in ((0,.16),(.05,.16),(.20,.40),(.24,.40),(.24,.35),(.20,.34),(.08,.10))]), y=0), 0,.40,0)
    return merge(cabinet(), dict(light=[port(0,.14,.27,0,.15)], green=[hop]+[box((s*.265,.21,0),(.02,.16,.26),.01,.008) for s in (1,-1)]))
def sorter():
    up = .425
    return merge(cabinet(), dict(light=[port(.31,.14,0,90,.15), port(-.31,.14,0,-90,.15), box((0,up-.01,0),(.40,.03,.34),.05,.01)],
        orange=[arrow((0,up,-.05),0)], green=[arrow((.10,up,.06),90)], blue=[arrow((-.10,up,.06),-90)]+[box((0,.21,.225),(.30,.16,.02),.01,.008)]))
def monitor():
    tilt = lambda t: at(rot(t, x=32), 0,.53,.02)
    return merge(cabinet(), dict(light=[port(0,.14,.27,0,.15), port(.31,.14,0,90,.15), tilt(box((0,0,0),(.42,.09,.32),.05,.02))], dark=[box((0,.44,.03),(.12,.12,.12),.03,.01), tilt(box((0,.045,0),(.36,.02,.26),.03,.006))],
        yellow=[tilt(box((-.10,.058,.045),(.06,.012,.10),.01,.004)), tilt(box((0,.058,.02),(.06,.012,.15),.01,.004)), tilt(box((.10,.058,-.01),(.06,.012,.21),.01,.004))], blue=[box((s*.265,.21,-.10),(.02,.16,.10),.01,.008) for s in (-1,)]))
def feet(w, d): return [box((x,.03,z),(.12,.06,.12),.03,.012) for x in (-w,w) for z in (-d,d)]
def side_ports(x, z, power=True):
    """Item pipes left and right, power and signal at the back."""
    return [port(x,.16,0,90), port(-x,.16,0,-90), port(-.16,.16,-z,180,.15)]+([port(.16,.16,-z,180,.15)] if power else [])
def kiln():
    """A squat fired-clay oven with a chimney. The front mouth is at +Z."""
    bands = [lathe([(.36,y),(.405,y),(.405,y+.05),(.36,y+.05)], 18, True) for y in (.16,.44)]
    mouth = [box((s*.155,.27,.36),(.07,.30,.14),.02,.02) for s in (1,-1)]+[box((0,.445,.36),(.40,.08,.16),.02,.02)]
    return dict(brown=[lathe([(0,.10),(.36,.10),(.385,.14),(.375,.46),(.31,.62),(.18,.71),(0,.73)], 18)],
        dark=[box((0,.075,0),(.84,.07,.80),.12,.02), at(lathe([(0,.62),(.09,.62),(.09,.98),(.125,1.0),(.125,1.05),(.09,1.07),(0,1.07)], 12), .12,0,-.12), box((0,.27,.355),(.25,.27,.06),.02,.01)]+feet(.32,.30),
        light=side_ports(.47,.45,False)[:3], mid=mouth, yellow=bands)
def kiln_fire(): return dict(orange=[box((0,.225,.375),(.19,.10,.05),.03,.02), loft([[(x,y,z) for x, z in outline(w,.04,.01)] for y, w in ((.26,.15),(.31,.09),(.36,.02))])+A([0,0,.375])])
def press():
    """A frame with a ram that stamps fuel into canisters."""
    post = [tube([(s*.29,.32,z),(s*.29,1.02,z)], .035) for s in (1,-1) for z in (-.20,.12)]
    return dict(light=[box((0,.20,0),(.78,.28,.62),.09,.035)]+side_ports(.43,.35), dark=[box((0,.345,-.04),(.70,.05,.48),.07,.015), box((0,1.03,-.04),(.74,.10,.46),.07,.025), lathe([(0,.36),(.17,.36),(.17,.42),(.14,.43),(.14,.40),(0,.40)], 18)]+feet(.31,.24),
        yellow=post, blue=[at(lathe([(0,1.07),(.14,1.07),(.14,1.22),(.10,1.27),(0,1.27)], 16), 0,0,-.04), box((0,.20,.315),(.34,.14,.02),.01,.008)], mid=bolts([(x,1.08,z) for x in (-.29,.29) for z in (-.20,.12)], .035, .025)+[box((x,.20,.33),(.04,.08,.02),.01,.006) for x in (-.09,0,.09)])
def press_ram():
    """Rests with its foot .15 above the table and moves down .10."""
    return dict(mid=[at(lathe([(0,.62),(.055,.62),(.055,1.0),(0,1.0)], 12), 0,0,0)], dark=[lathe([(0,.55),(.12,.55),(.12,.63),(.08,.66),(0,.66)], 16)], orange=[lathe([(.115,.575),(.135,.575),(.135,.605),(.115,.605)], 16, True)])
def smelter():
    """A tall furnace holding a crucible, with an ingot mould in front."""
    return dict(light=[box((0,.22,0),(.84,.30,.70),.10,.035), lathe([(0,.40),(.31,.40),(.34,.45),(.34,.74),(.29,.82),(.225,.84),(.225,.78),(0,.78)], 20)]+side_ports(.47,.40),
        dark=[box((0,.385,0),(.78,.05,.64),.09,.015), lathe([(.33,.55),(.375,.56),(.375,.63),(.33,.64)], 20, True), box((0,.40,.36),(.30,.08,.16),.02,.015)]+feet(.34,.27),
        yellow=[tube(chamfer([(s*.40,.36,-.18),(s*.40,.98,-.18),(s*.40,.98,.18),(s*.40,.36,.18)], .10), .03, loop=True) for s in (1,-1)]+[tube([(-.40,.98,z),(.40,.98,z)], .026) for z in (-.08,.08)],
        blue=[box((0,.22,.355),(.40,.15,.02),.01,.008)], mid=[tube([(0,.60,.30),(0,.60,.40),(0,.47,.40)], .04)]+bolts([(x,.41,z) for x in (-.33,.33) for z in (-.26,.26)], .03, .022))
def smelter_fire(): return dict(orange=[lathe([(0,.77),(.22,.77),(.215,.80),(0,.81)], 20), box((0,.44,.36),(.22,.02,.09),.01,.005)])
def blast():
    """Bolts on by its underside and fires along +Y. The bell ends where the game's thruster flame starts."""
    fins = [at(rot(box((0,0,0),(.05,.30,.13),.015,.015), y=a), .315*math.sin(math.radians(a)), .43, .315*math.cos(math.radians(a))) for a in range(45,360,90)]
    return dict(light=[lathe([(0,.10),(.30,.10),(.33,.14),(.33,.30),(.27,.40),(.20,.58),(.17,.64),(0,.64)], 24), port(.47,.12,.12,90), port(-.47,.12,.12,-90), port(.47,.12,-.12,90), port(-.47,.12,-.12,-90)],
        dark=[box((0,.05,0),(.90,.10,.90),.14,.03), lathe([(.13,.60),(.20,.60),(.22,.70),(.30,.90),(.39,1.08),(.40,1.15),(.35,1.15),(.34,1.08),(.25,.90),(.16,.72)], 24, True)],
        blue=[lathe([(.32,.17),(.365,.18),(.365,.26),(.32,.27)], 24, True)]+fins, yellow=[lathe([(.275,.86),(.315,.86),(.335,.92),(.295,.92)], 24, True), lathe([(.18,.60),(.225,.61),(.225,.66),(.18,.67)], 24, True)],
        orange=[lathe([(0,.66),(.155,.66),(.155,.70),(0,.71)], 20)], mid=bolts([(x,.095,z) for x in (-.35,.35) for z in (-.35,.35)], .04, .035)+[tube([(s*.26,.30,.20),(s*.33,.45,.20),(s*.20,.66,.12)], .028) for s in (1,-1)])
# ---- items ----
def lump(c, r, seed):
    g = np.random.default_rng(seed); t = lathe([(0,-.8),(.62,-.62),(.95,0),(.66,.6),(0,.78)], 7); k = {}
    for q in t.reshape(-1,3): k.setdefault(tuple(np.round(q,3)), 1+g.uniform(-.16,.16))
    return at(rot(A([[q*k[tuple(np.round(q,3))]*r for q in f] for f in t]), x=g.uniform(0,40), y=g.uniform(0,360)), *c)
def charcoal(): return dict(dark=[lump((-.10,.10,0),.13,1), lump((.12,.09,.05),.12,2), lump((.02,.10,-.14),.11,3), lump((.02,.24,-.01),.12,4), lump((.02,.09,.16),.075,5)])
def star_fuel():
    ring = lambda y: lathe([(.12,y),(.165,y),(.165,y+.04),(.12,y+.04)], 16, True)
    return dict(blue=[lathe([(0,.05),(.135,.05),(.145,.07),(.145,.36),(.135,.38),(0,.38)], 16)], yellow=[ring(.12),ring(.27)], dark=[lathe([(0,0),(.155,0),(.155,.06),(0,.06)], 16), lathe([(0,.37),(.155,.37),(.155,.42),(.07,.45),(.07,.49),(0,.49)], 16)])
def steel():
    bar = lambda x, y, z, a: at(rot(loft([[(p,q,r) for p, r in outline(w,d,.015,1)] for q, w, d in ((0,.17,.42),(.015,.19,.44),(.085,.14,.38),(.095,.12,.36))]), y=a), x, y, z)
    return dict(mid=[bar(-.115,0,0,0), bar(.115,0,0,0)], light=[bar(0,.096,0,90)])
def laser_core():
    """A blue lens held between two dark caps by three struts."""
    cap = lambda y: lathe([(0,y),(.13,y),(.15,y+.02),(.15,y+.05),(.13,y+.07),(0,y+.07)], 16)
    strut = [tube([(.125*math.cos(a),.05,.125*math.sin(a)),(.125*math.cos(a),.37,.125*math.sin(a))], .016) for a in np.arange(3)*2*math.pi/3]
    return dict(dark=[cap(0), cap(.35)], light=strut, blue=[lathe([(0,.075),(.05,.08),(.095,.15),(.105,.21),(.095,.27),(.05,.34),(0,.345)], 12)])
def star_core():
    """A bright crystal in a yellow cage."""
    ring = lambda y, r: lathe([(r-.03,y),(r,y),(r,y+.035),(r-.03,y+.035)], 18, True)
    strut = [tube([(.12*math.cos(a),.05,.12*math.sin(a)),(.175*math.cos(a),.22,.175*math.sin(a)),(.12*math.cos(a),.41,.12*math.sin(a))], .015) for a in np.arange(4)*math.pi/2]
    cap = lambda y: lathe([(0,y),(.11,y),(.13,y+.02),(.13,y+.05),(.11,y+.07),(0,y+.07)], 16)
    return dict(dark=[cap(0), cap(.39)], yellow=strut+[ring(.205,.19)], light=[lathe([(0,.075),(.12,.23),(0,.385)], 6)], blue=[lathe([(.10,.075),(.12,.075),(.12,.09),(.10,.09)], 16, True)])
def trash_chute():
    """An open bin on the usual cabinet, with a lid standing up behind it."""
    wall = lambda c, s: box(c, s, .02, .015)
    return merge(cabinet(), dict(light=[port(0,.14,.27,0,.15)], mid=[wall((s*.23,.52,0),(.05,.26,.44)) for s in (1,-1)]+[wall((0,.52,s*.195),(.46,.26,.05)) for s in (1,-1)],
        dark=[wall((0,.42,0),(.42,.03,.36))], yellow=[wall((s*.23,.655,0),(.07,.03,.46)) for s in (1,-1)]+[wall((0,.655,s*.195),(.46,.03,.07)) for s in (1,-1)],
        orange=[at(rot(wall((0,.17,0),(.46,.34,.035)), x=-12), 0,.66,-.215)]+[box((s*.265,.21,0),(.02,.16,.26),.01,.008) for s in (1,-1)]))
COLOURS = dict(light=LIGHT, dark=DARK, mid=MID, blue=BLUE, yellow=YELLOW, green=GREEN, orange=ORANGE, brown=BROWN)

# ---- writing ----
def write(name, shapes, smooth=38):
    V, faces, vn, vt = [], [], [], []
    for t in shapes:
        n = np.cross(t[:,1]-t[:,0], t[:,2]-t[:,0]); area = np.linalg.norm(n, axis=1, keepdims=True); f = n/area
        key = {}
        for i, tri in enumerate(t):
            for p in tri: key.setdefault(tuple(np.round(p,4)), []).append(i)
        for i, tri in enumerate(t):
            ax = int(np.argmax(np.abs(f[i]))); ids = []
            for p in tri:
                near = [j for j in key[tuple(np.round(p,4))] if f[j]@f[i] > math.cos(math.radians(smooth))]
                m = (n[near]).sum(0); m /= np.linalg.norm(m)
                V.append(p); vn.append(m); vt.append([p[2],p[1]] if ax == 0 else [p[0],p[2]] if ax == 1 else [p[0],p[1]]); ids.append(len(V))
            faces.append(ids)
    # The loader mirrors X, so it is mirrored here first and the face order turned round to match.
    L = [f"v {-x:.4f} {y:.4f} {z:.4f}" for x,y,z in V]+[f"vt {u/.8:.4f} {v/.8:.4f}" for u,v in vt]+[f"vn {-x:.3f} {y:.3f} {z:.3f}" for x,y,z in vn]
    L += ["f "+" ".join(f"{i}/{i}/{i}" for i in f[::-1]) for f in faces]
    (OUT/f"{name}.obj").write_text("\n".join(L)+"\n"); return len(faces)
def meshes(part, make, pos=(0,0,0), rotation=None):
    out = []
    for colour, shapes in make().items():
        if not shapes: continue
        write(f"ma_{part}_{colour}", shapes)
        d = dict(resource=f"ma_{part}_{colour}.obj", position=list(pos), scale=[1,1,1], color=COLOURS[colour])
        if rotation: d["rotation"] = rotation
        out.append(d)
    return out
def ink():
    """Tiling texture in the game's inked style: clean metal, patches of slanted hatching, a few scuffs."""
    from PIL import Image, ImageFilter
    S = 512; rng = np.random.default_rng(7); f = np.zeros((S,S)); yy, xx = np.mgrid[:S,:S]/S
    for _ in range(26):
        kx, ky = rng.integers(-3,4), rng.integers(-3,4); f += rng.normal()*np.cos(2*math.pi*(kx*xx+ky*yy)+rng.uniform(0,6.3))/(1+math.hypot(kx,ky))
    f = (f-f.mean())/f.std(); jag = np.repeat(np.repeat(rng.normal(0,.10,(S//4,S//4)),4,0),4,1); g = f+jag
    img = np.full((S,S), .86); img[g > .75] = .96; img[g < -.55] = .74
    hatch = ((xx+yy)*S/2 % 8) < 2.6; img[(g < -.95) & hatch] = .42
    for _ in range(26):
        x, y, l, a = rng.integers(S), rng.integers(S), rng.integers(10,34), rng.uniform(-.5,.5)
        for k in range(l): img[int(y+k*math.sin(a)) % S, int(x+k*math.cos(a)) % S] = .5
    Image.fromarray((img*255).astype(np.uint8)).convert("RGB").save(OUT/"ma_ink.png", optimize=True)
