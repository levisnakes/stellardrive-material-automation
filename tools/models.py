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

# ---- version 0.9: industry ----
CYAN, PURPLE, COPPER = [.42,.90,.95], [.72,.58,.92], [.85,.48,.28]
def rod(a, b, r=.03, n=8): return tube([a, b], r, n)
def cyl(r, y0, y1, n=20, c=.02): return lathe([(0,y0),(r-c,y0),(r,y0+c),(r,y1-c),(r-c,y1),(0,y1)], n)
def band(r, y, h=.05, w=.03, n=20): return lathe([(r-.02,y),(r+w,y+.008),(r+w,y+h-.008),(r-.02,y+h)], n, True)
def ringz(r, z, h=.05, w=.03, n=20): return along_z(band(r, z, h, w, n), 0,0,0)
def feet2(w, d): return [box((x,.03,z),(.15,.06,.15),.03,.012) for x in (-w,w) for z in (-d,d)]
def lamp(): return dict(light=[lathe([(0,0),(.034,0),(.034,.016),(.022,.034),(0,.04)], 12)])
def lamp_ring(): return dict(dark=[lathe([(0,-.012),(.05,-.012),(.05,.006),(0,.006)], 12)])
def fluid_ports(xs, z, y=.16): return [port(x,y,z,0,.17) for x in xs]
def rivets(xs, y, zs): return bolts([(x,y,z) for x in xs for z in zs], .028, .02)

def mech_press():
    """A heavy hydraulic press: two thick pillars, a crown with a cylinder, and a table with plates on it."""
    pillar = [box((s*.34,.66,-.02),(.14,.72,.30),.03,.02) for s in (1,-1)]
    return dict(light=[box((0,.19,0),(.90,.26,.74),.06,.04)]+pillar+side_ports(.47,.40),
        dark=[box((0,.345,.0),(.52,.06,.50),.05,.015), box((0,1.09,-.02),(.90,.18,.42),.06,.035)]+feet(.36,.29),
        yellow=[box((s*.34,.66,.135),(.10,.60,.02),.01,.006) for s in (1,-1)]+[box((0,1.09,.195),(.70,.07,.02),.01,.006)],
        blue=[at(cyl(.15,1.17,1.40,18), 0,0,-.02)], orange=[at(band(.15,1.24,.05,.02,18), 0,0,-.02)],
        mid=[box((0,.384+.018*i,.0),(.30-.01*(i%2),.015,.26),.02,.005) for i in range(2)]+rivets((-.36,.36),1.18,(-.15,.11)))
def mech_press_ram():
    return dict(mid=[at(cyl(.075,.70,1.02,14), 0,0,-.02)], dark=[box((0,.62,0),(.44,.16,.36),.04,.03)], orange=[box((0,.53,0),(.36,.03,.30),.03,.01)])
def wire_mill():
    """Two rollers in a stand with a big copper spool behind them."""
    cheek = lambda s: loft([[(s*x,y,z) for y, z in ((.30,-.10),(.30,.34),(.62,.34),(.74,.22),(.74,.02),(.62,-.10))] for x in (.30,.37)])
    spoolside = lambda s: loft([[(s*x,y,z) for y, z in ((.30,-.34),(.30,-.14),(.60,-.17),(.60,-.31))] for x in (.30,.36)])
    return dict(light=[box((0,.18,0),(.86,.24,.76),.08,.035), cheek(1), cheek(-1)]+side_ports(.45,.41), dark=[box((0,.315,.05),(.58,.04,.56),.04,.012), spoolside(1), spoolside(-1)]+feet(.34,.30),
        yellow=[rod((-.37,.68,.28),(.37,.68,.28),.026)], blue=[box((.40,.50,.12),(.08,.20,.20),.03,.02)], mid=[at(rot(cyl(.05,0,.05,10), z=-90*s), s*.36, y, .12) for s in (1,-1) for y in (.42,.62)])
def roller():
    """Lies along Y until it is placed. Grooves make the turning visible."""
    grooves = [at(box((0,0,0),(.02,.50,.03),.005,.004), .083*math.cos(a), 0, .083*math.sin(a)) for a in np.arange(6)*math.pi/3]
    return dict(mid=[cyl(.083,-.28,.28,18,.012)], dark=grooves)
def spool():
    rim = lambda y: cyl(.20,y,y+.03,22,.008)
    return dict(dark=[rim(-.27), rim(.24)]+[at(box((0,0,0),(.05,.012,.30),.02,.004), 0, y, 0) for y in (-.276,.276)], copper=[lathe([(0,-.24),(.13,-.24)]+[(.15+.012*(i%2),-.24+.03*i) for i in range(17)]+[(.13,.24),(0,.24)], 20)])
def assembler():
    """A closed workbench. Posts and a roof guard the arm that works inside."""
    return dict(light=[box((0,.21,0),(.92,.30,.80),.07,.04), box((0,1.10,-.02),(.92,.14,.76),.08,.04), box((0,.73,-.355),(.80,.62,.06),.02,.015)]+side_ports(.48,.43),
        dark=[box((0,.375,.02),(.80,.04,.66),.05,.012)]+[box((s*.40,.73,z),(.07,.64,.07),.02,.012) for s in (1,-1) for z in (-.32,.30)]+feet(.36,.32),
        yellow=[box((0,.21,.405),(.60,.06,.02),.01,.006), rod((-.40,.52,.31),(.40,.52,.31),.02)],
        blue=[box((.24,1.18,-.05),(.28,.08,.34),.03,.02), box((-.26,.42,-.18),(.18,.07,.20),.02,.012)],
        mid=[box((0,.402,.12),(.26,.02,.22),.02,.006), at(cyl(.05,.39,.47,12), .26,0,-.14), at(cyl(.04,.39,.45,12), .16,0,-.20)]+rivets((-.38,.38),1.165,(-.30,.26)))
def arm():
    """Hangs from the roof at 0 and reaches down."""
    return dict(dark=[lathe([(0,0),(.09,0),(.09,-.06),(.06,-.09),(0,-.09)], 14), at(rot(cyl(.045,-.05,.05,12), z=90), .0,-.26,.12)], yellow=[rod((0,-.07,0),(0,-.26,.12),.034), rod((0,-.26,.12),(0,-.47,.02),.028)],
        mid=[at(lathe([(0,-.62),(.012,-.62),(.03,-.55),(.04,-.50),(.04,-.45),(0,-.45)], 10), 0,0,.02)], orange=[at(band(.036,-.51,.02,.012,10), 0,0,.02)])
def foundry():
    """A squat armoured furnace. The door at +Z shows the melt."""
    frame = [box((s*.21,.50,.40),(.10,.40,.10),.02,.02) for s in (1,-1)]+[box((0,.73,.40),(.52,.08,.10),.02,.02), box((0,.27,.42),(.56,.08,.16),.02,.02)]
    return dict(light=[loft([[(x,y,z) for x, z in outline(w,d,.12)] for y, w, d in ((.14,.92,.80),(.62,.92,.80),(.86,.66,.58),(.92,.60,.52))]), ]+side_ports(.48,.43),
        dark=[box((0,.10,0),(.96,.10,.86),.12,.025), at(cyl(.13,.90,1.28,16), 0,0,-.08), at(lathe([(.12,1.24),(.18,1.24),(.18,1.32),(.12,1.32)], 16, True), 0,0,-.08), box((0,.50,.385),(.34,.38,.05),.02,.01)]+feet(.38,.33),
        brown=[box((s*.462,.42,z),(.03,.34,.20),.01,.01) for s in (1,-1) for z in (-.20,.20)], mid=frame, yellow=[tube(chamfer([(s*.40,.14,-.41),(s*.40,.80,-.35),(s*.40,.80,.35),(s*.40,.14,.41)],.10),.028) for s in (1,-1)], orange=[at(band(.13,1.02,.04,.02,16), 0,0,-.08)])
def foundry_fire(): return dict(orange=[box((0,.49,.412),(.30,.32,.02),.02,.006), at(cyl(.115,1.20,1.23,14), 0,0,-.08)])

def ind_assembler():
    """A long hall with a belt, two arms and a glass front."""
    return dict(light=[box((0,.22,0),(1.40,.32,.96),.08,.045), box((0,1.24,-.02),(1.40,.18,.90),.10,.05), box((0,.80,-.42),(1.24,.70,.07),.02,.015)]+side_ports(.72,.51),
        dark=[box((0,.40,.04),(1.26,.04,.78),.05,.012), box((0,.435,.08),(1.10,.03,.30),.02,.008)]+[box((x,.80,z),(.08,.72,.08),.02,.014) for x in (-.62,.0,.62) for z in (.38,)]+[box((s*.62,.80,-.36),(.08,.72,.08),.02,.014) for s in (1,-1)]+feet2(.58,.38),
        yellow=[box((0,.22,.485),(1.0,.07,.02),.01,.006)]+[rod((-.62,.58,.40),(.62,.58,.40),.022)], blue=[box((s*.36,1.35,-.05),(.40,.10,.46),.04,.025) for s in (1,-1)],
        mid=[box((x,.455,.08),(.03,.012,.30),.004,.003) for x in np.linspace(-.5,.5,9)]+[box((x,.47,.08),(.16,.05,.18),.02,.012) for x in (-.36,.34)]+rivets((-.62,.62),1.33,(-.36,.32)), orange=[box((0,1.24,.435),(.70,.06,.02),.01,.006)])
def ind_smelter():
    """Two crucibles under one gantry, with a pair of moulds in front."""
    pot = lambda x: at(lathe([(0,.42),(.29,.42),(.33,.47),(.33,.86),(.28,.95),(.215,.97),(.215,.90),(0,.90)], 20), x,0,-.06)
    return dict(light=[box((0,.23,0),(1.40,.32,.96),.10,.045), pot(.34), pot(-.34)]+side_ports(.72,.51), dark=[box((0,.41,0),(1.32,.05,.88),.09,.015)]+[at(band(.33,.58,.09,.035), x,0,-.06) for x in (-.34,.34)]+[box((x,.44,.36),(.32,.09,.18),.02,.015) for x in (-.34,.34)]+feet2(.58,.38),
        yellow=[tube(chamfer([(s*.66,.38,-.34),(s*.66,1.22,-.34),(s*.66,1.22,.24),(s*.66,.38,.24)],.12),.036,loop=True) for s in (1,-1)]+[rod((-.66,1.22,z),(.66,1.22,z),.03) for z in (-.16,.06)],
        blue=[box((0,1.20,-.05),(.30,.16,.26),.04,.025), box((0,.23,.485),(.60,.17,.02),.01,.008)], mid=[tube([(x,.70,.24),(x,.70,.36),(x,.54,.38)],.045) for x in (-.34,.34)]+[rod((0,1.14,-.05),(0,.98,-.05),.02)]+rivets((-.60,.60),.43,(-.34,.34)))
def ind_smelter_fire(): return dict(orange=[at(lathe([(0,.89),(.21,.89),(.205,.93),(0,.94)], 20), x,0,-.06) for x in (-.34,.34)]+[box((x,.488,.36),(.24,.02,.11),.01,.005) for x in (-.34,.34)])
def ind_kiln():
    """A brick tunnel with three fires side by side and two chimneys."""
    vault = loft([[(x,y,z) for y, z in ((.16,-.42),(.16,.40),(.62,.40),(.82,.26),(.90,0),(.82,-.28),(.62,-.42))] for x in (-.66,.66)])
    mouth = [p for x in (-.42,0,.42) for p in (box((x-.15,.36,.41),(.05,.32,.10),.015,.015), box((x+.15,.36,.41),(.05,.32,.10),.015,.015), box((x,.55,.41),(.36,.07,.12),.02,.018))]
    return dict(brown=[vault], dark=[box((0,.11,0),(1.40,.10,.94),.10,.025)]+[at(lathe([(0,.70),(.10,.70),(.10,1.22),(.14,1.24),(.14,1.30),(.10,1.32),(0,1.32)], 14), x,0,-.10) for x in (-.34,.34)]+[box((x,.36,.40),(.26,.30,.04),.02,.01) for x in (-.42,0,.42)]+feet2(.58,.36),
        light=side_ports(.72,.49), mid=mouth, yellow=[tube([(x,.16,-.44),(x,.63,-.44),(x,.84,-.29),(x,.925,0),(x,.84,.27),(x,.63,.42),(x,.16,.42)],.03) for x in (-.66,-.21,.21,.66)])
def ind_kiln_fire(): return dict(orange=[f for x in (-.42,0,.42) for f in (box((x,.28,.425),(.20,.12,.03),.03,.01), loft([[(x+u,y,.425+v) for u, v in outline(w,.03,.01)] for y, w in ((.33,.16),(.40,.10),(.46,.02))]))])
def generator():
    """A drum lying along Z with an open rotor at the front and a stack at the back."""
    drum = along_z(lathe([(0,-.42),(.36,-.42),(.42,-.36),(.42,.22),(.46,.24),(.46,.38),(.40,.38),(.40,.27),(0,.27)], 26), 0,.62,0)
    return dict(light=[drum]+side_ports(.57,.53), dark=[box((0,.13,0),(1.10,.14,1.02),.10,.03)]+[box((s*.34,.30,z),(.16,.24,.14),.03,.02) for s in (1,-1) for z in (-.26,.20)]+[at(lathe([(0,.90),(.11,.90),(.11,1.30),(.15,1.32),(.15,1.38),(.11,1.40),(0,1.40)], 14), .0,0,-.26)]+feet2(.42,.38),
        yellow=[along_z(band(.42,z,.05,.03,26), 0,.62,0) for z in (-.30,.08)], mid=[along_z(cyl(.10,-.50,-.40,14), 0,.62,0)]+[rod((.43*math.cos(a),.62+.43*math.sin(a),-.24),(.43*math.cos(a),.62+.43*math.sin(a),.07),.016) for a in np.arange(8)*math.pi/4+.39],
        blue=[box((.36,1.02,-.02),(.26,.16,.34),.03,.025), box((-.36,1.0,.0),(.20,.12,.26),.03,.02)], orange=[at(band(.11,1.12,.05,.02,14), 0,0,-.26)])
def rotor(r=.37, n=7):
    """Blades round Y. Placed so that Y points out of the drum."""
    fan = [rot(loft([[(x,y+dy,z) for x, y, z in ((.07,-.03,-.05),(r-.01,-.05,-.09),(r-.01,.04,.09),(.07,.03,.05))] for dy in (-.008,.008)]), y=360*i/n) for i in range(n)]
    return dict(mid=fan, dark=[lathe([(0,-.05),(.09,-.05),(.09,.04),(.05,.09),(0,.10)], 16)], yellow=[lathe([(.0,.095),(.03,.095),(.02,.115),(0,.12)], 10)])
def silo():
    """A tall round bin on legs, with a window up its front."""
    return dict(light=[lathe([(0,.18),(.20,.18),(.42,.36),(.44,.40),(.44,1.44),(.40,1.52),(.14,1.66),(0,1.66)], 24), port(.47,.16,0,90), port(-.47,.16,0,-90)],
        dark=[box((0,.06,0),(.90,.12,.90),.14,.03), at(cyl(.13,1.64,1.74,14), 0,0,0), box((0,.90,.425),(.17,.92,.05),.03,.015)]+[box((s*.41,.16,0),(.14,.20,.20),.03,.02) for s in (1,-1)],
        yellow=[band(.44,y,.05,.022,24) for y in (.44,.92,1.38)], mid=[rod((x,.12,z),(x*.86,.40,z*.86),.035) for x in (-.33,.33) for z in (-.33,.33)]+[rod((.30,y,-.36),(.42,y,-.24),.012) for y in np.arange(.5,1.4,.12)])
def silo_level(): return dict(orange=[box((0,.5,0),(.11,1,.02),.008,.002)])
def splitter():
    up = .425
    return merge(cabinet(), dict(light=[port(.31,.14,0,90,.15), port(-.31,.14,0,-90,.15), box((0,up-.01,0),(.40,.03,.34),.05,.01)], orange=[arrow((0,up,-.07),0,.11)], yellow=[arrow((.11,up,.05),90,.17)], mid=[arrow((-.12,up,.06),-90,.09)],
        blue=[box((0,.21,.225),(.30,.16,.02),.01,.008)], dark=[box((s*.265,.22,.0),(.02,.12,.24),.01,.008) for s in (1,-1)]))

def distiller():
    """Two columns, tall and short, joined by a swan neck."""
    return dict(light=[box((0,.19,0),(1.20,.26,.84),.08,.04), at(lathe([(0,.30),(.24,.30),(.26,.34),(.26,1.10),(.20,1.24),(.08,1.30),(0,1.30)], 22), -.28,0,-.04)]+side_ports(.62,.45)+fluid_ports((-.2,.2),.45),
        dark=[box((0,.335,0),(1.08,.04,.74),.06,.012)]+feet2(.48,.32), copper=[at(lathe([(0,.35),(.20,.35),(.22,.39),(.22,.78),(.16,.88),(.05,.92),(0,.92)], 20), .30,0,-.04), tube([(-.28,1.26,-.04),(-.28,1.42,-.04),(-.10,1.48,-.04),(.16,1.36,-.04),(.30,1.12,-.04),(.30,.88,-.04)],.045)],
        yellow=[at(band(.26,y,.05,.02,22), -.28,0,-.04) for y in (.46,.94)], blue=[box((.02,.52,.25),(.24,.30,.10),.03,.02)], mid=[tube([(.12,.60,.18),(.30,.60,.18)],.03), at(band(.22,.56,.04,.02), .30,0,-.04), box((.02,.56,.305),(.14,.10,.01),.01,.003)])
def intake():
    """A square duct with a grille. The fan sits just behind the bars."""
    wall = [box((s*.42,.24,0),(.08,.32,.92),.02,.02) for s in (1,-1)]+[box((0,.24,s*.42),(.80,.32,.08),.02,.02) for s in (1,-1)]
    return dict(light=wall+[port(0,.14,-.48,180), port(.48,.14,0,90), port(-.48,.14,0,-90)], dark=[box((0,.05,0),(.94,.10,.94),.08,.025), lathe([(.35,.10),(.42,.10),(.42,.30),(.35,.30)], 24, True)],
        yellow=[tube(chamfer([(-.42,.40,-.42),(.42,.40,-.42),(.42,.40,.42),(-.42,.40,.42)],.08),.028,loop=True)], mid=[rod((x,.395,-.40),(x,.395,.40),.014) for x in np.linspace(-.3,.3,6)]+[rod((-.40,.405,0),(.40,.405,0),.016)], blue=[box((.30,.24,-.475),(.14,.14,.03),.02,.01)])
def fan(): return rotor(.33, 6)
def tank(r=.42, h=1.24, bands=(.30,.66,1.02), body='light', trim='yellow'):
    shell = lathe([(0,.10),(r-.08,.10),(r,.18),(r,h-.14),(r-.10,h-.03),(r-.30,h),(0,h)], 26)
    d = dict(light=[port(s*(r+.05),.18,0,90*s) for s in (1,-1)]+[port(0,.18,s*(r+.05),0 if s > 0 else 180) for s in (1,-1)], dark=[box((0,.06,0),(2*r+.06,.12,2*r+.06),.16,.03), box((0,h*.53,r-.005),(.16,h*.62,.05),.03,.015), cyl(.09,h-.02,h+.07,14)], mid=[tube([(0,h+.04,0),(.14,h+.04,0),(.14,h-.04,0)],.024)])
    d[body] = d.get(body, [])+[shell]; d[trim] = d.get(trim, [])+[band(r,y,.05,.022,26) for y in bands]
    return d
def ind_tank(): return merge(tank(), dict(light=[port(.30,.18,-.36,140,.14)]))
def adv_tank():
    t = tank(.58, 1.56, (.36,1.28), 'light', 'cyan')
    return merge(t, dict(mid=[rod((.60*math.cos(a),.14,.60*math.sin(a)),(.60*math.cos(a),1.36,.60*math.sin(a)),.026) for a in np.arange(4)*math.pi/2+math.pi/4], light=[port(.41,.18,-.50,140,.14)], blue=[box((s*.565,.82,0),(.05,.50,.22),.02,.015) for s in (1,-1)]))
def level(w=.10): return dict(light=[box((0,.5,0),(w,1,.02),.008,.002)])
def fluid_monitor():
    dial = lambda t: at(rot(t, x=58), 0,.52,.05)
    return merge(cabinet(), dict(light=[port(0,.14,.27,0,.15), port(.31,.14,0,90,.15), dial(lathe([(0,0),(.17,0),(.19,.02),(.19,.05),(.16,.06),(.16,.045),(0,.045)], 24)) ], dark=[box((0,.44,.0),(.12,.12,.12),.03,.01), dial(cyl(.155,.04,.052,24,.004))],
        yellow=[dial(at(box((0,0,0),(.02,.012,.13),.004,.003), .03,.06,-.04))], blue=[dial(arc(.12,.056,200,300,.03,.012)), box((-.265,.21,-.10),(.02,.16,.10),.01,.008)], orange=[dial(arc(.12,.056,300,340,.03,.012))]))
def pipe_body(l=.27): return [along_z(cyl(.085,-l+.04,l-.04,16), 0,.15,0)]+[along_z(cyl(.115,z-.025,z+.025,16,.008), 0,.15,0) for z in (-l+.06,l-.06)]
def valve():
    return dict(light=pipe_body()+[port(0,.15,.28,0,.15), port(0,.15,-.28,180,.15), port(.22,.12,0,90,.13)], dark=[box((0,.03,0),(.32,.06,.40),.05,.015), at(cyl(.09,.20,.28,14), 0,0,0)], mid=[cyl(.03,.27,.38,10), box((.12,.12,0),(.14,.07,.09),.02,.01)], blue=[box((-.13,.13,0),(.08,.10,.16),.02,.012)])
def wheel():
    ring = lathe([(.13,-.018),(.165,-.018),(.165,.018),(.13,.018)], 20, True)
    return dict(orange=[ring]+[rot(box((.0,0,0),(.28,.022,.03),.008,.005), y=a) for a in (0,90)], dark=[cyl(.035,-.025,.03,12,.006)])
def flow_meter():
    dial = lambda t: at(rot(t, x=30), 0,.34,0)
    return dict(light=pipe_body()+[port(0,.15,.28,0,.15), port(0,.15,-.28,180,.15), dial(lathe([(0,-.05),(.10,-.05),(.17,-.01),(.18,.03),(.15,.04),(.15,.025),(0,.025)], 22))], dark=[box((0,.03,0),(.32,.06,.40),.05,.015), cyl(.06,.20,.30,12), dial(cyl(.145,.02,.03,22,.004))], blue=[dial(arc(.115,.034,40,140,.025,.012))], green=[arrow((.125,.06,.02),0,.09,.012)], yellow=[dial(arc(.115,.034,-20,30,.025,.012))])
def meter_wheel(): return dict(yellow=[rot(box((.045,0,0),(.09,.012,.022),.006,.003), y=120*i) for i in range(3)], dark=[cyl(.02,-.01,.012,10,.004)])
def dock():
    """A flat coupling plate: two nozzles inside a guard ring."""
    noz = lambda x: [at(lathe([(.05,.14),(.115,.14),(.115,.26),(.10,.30),(.06,.30),(.05,.27)], 18, True), x,0,0)]
    return dict(light=[box((0,.10,0),(.90,.12,.72),.12,.03), port(.47,.14,0,90), port(-.47,.14,0,-90), port(0,.14,-.38,180,.15)]+noz(.17)+noz(-.17), dark=[box((0,.03,0),(.94,.06,.76),.12,.02)]+[at(cyl(.055,.13,.20,14), x,0,0) for x in (-.17,.17)], yellow=[tube(chamfer([(-.38,.22,-.26),(.38,.22,-.26),(.38,.22,.26),(-.38,.22,.26)],.12),.03,loop=True)]+[rod((x,.12,z),(x,.22,z),.026) for x in (-.36,.36) for z in (-.22,.22)],
        cyan=[at(band(.115,.20,.03,.012,18), .17,0,0)], purple=[at(band(.115,.20,.03,.012,18), -.17,0,0)], mid=rivets((-.40,.40),.155,(-.31,.31)))

def electrolyzer():
    """Hydrogen column on the left, oxygen column on the right, the cell housing between them."""
    col = lambda x, r, h: at(lathe([(0,.32),(r-.02,.32),(r,.36),(r,h-.10),(r-.08,h),(0,h)], 20), x,0,-.02)
    return dict(light=[box((0,.19,0),(1.10,.26,.80),.08,.04), col(-.33,.19,1.24), col(.33,.16,1.04)]+side_ports(.57,.43)+fluid_ports((-.24,.24),.43),
        dark=[box((0,.335,0),(1.02,.04,.70),.06,.012), box((0,.60,-.02),(.26,.50,.44),.05,.03), box((-.33,.78,.165),(.09,.56,.03),.02,.01), box((.33,.70,.135),(.08,.44,.03),.02,.01)]+feet2(.42,.30),
        purple=[at(band(.19,y,.05,.02), -.33,0,-.02) for y in (.42,1.04)]+[box((-.24,.27,.405),(.18,.03,.02),.008,.005)], cyan=[at(band(.16,y,.05,.02), .33,0,-.02) for y in (.42,.88)]+[box((.24,.27,.405),(.18,.03,.02),.008,.005)],
        mid=[tube([(-.33,1.22,-.02),(-.33,1.32,-.02),(-.10,1.32,-.02),(-.06,.86,-.02)],.032), tube([(.33,1.02,-.02),(.33,1.12,-.02),(.10,1.12,-.02),(.06,.86,-.02)],.032)], yellow=[box((0,.60,.205),(.18,.34,.02),.02,.008)])
def cells(n=4, w=.028): return dict(cyan=[box((0,.48+.08*i,0),(.14,w,.012),.006,.003) for i in range(n)])
def long_cells(): return cells(6)
def ind_electrolyzer():
    """Four chambers in a row between two header pipes."""
    xs = (-.54,-.18,.18,.54)
    cham = [at(lathe([(0,.36),(.14,.36),(.16,.40),(.16,1.10),(.10,1.20),(0,1.20)], 18), x,0,-.06) for x in xs]
    return dict(light=[box((0,.21,0),(1.62,.30,1.06),.10,.045)]+cham+side_ports(.83,.56)+fluid_ports((-.4,.4),.56), dark=[box((0,.375,0),(1.52,.04,.96),.08,.012)]+[box((x,.76,.115),(.09,.56,.03),.02,.01) for x in xs]+feet2(.68,.42),
        purple=[tube([(-.66,1.30,-.06),(.60,1.30,-.06)],.05)]+[rod((x,1.16,-.06),(x,1.30,-.06),.035) for x in xs]+[box((-.4,.30,.535),(.18,.03,.02),.008,.005), tube([(-.66,1.30,-.06),(-.74,1.22,-.06),(-.74,.40,-.06)],.05)],
        cyan=[tube([(-.60,.50,-.34),(.66,.50,-.34)],.05)]+[rod((x,.50,-.34),(x,.50,-.16),.035) for x in xs]+[box((.4,.30,.535),(.18,.03,.02),.008,.005), tube([(.66,.50,-.34),(.74,.42,-.34),(.74,.36,-.34)],.05)],
        yellow=[at(band(.16,y,.05,.02,18), x,0,-.06) for x in xs for y in (.46,1.0)], blue=[box((0,.50,.36),(.60,.20,.16),.04,.025)], mid=[box((0,.53,.445),(.44,.10,.01),.01,.003)])

def ind_thruster():
    """A caged engine: armoured block, thick bell, struts all round."""
    strut = [rod((.44*math.cos(a),.16,.44*math.sin(a)),(.30*math.cos(a),.74,.30*math.sin(a)),.034) for a in np.arange(6)*math.pi/3]
    return dict(light=[lathe([(0,.10),(.36,.10),(.40,.15),(.40,.36),(.32,.48),(.22,.66),(0,.66)], 26), port(.56,.13,0,90), port(-.56,.13,0,-90), port(0,.13,-.56,180,.15)],
        dark=[box((0,.05,0),(1.08,.10,1.08),.18,.03), lathe([(.16,.62),(.24,.62),(.27,.74),(.38,.98),(.47,1.20),(.48,1.30),(.42,1.30),(.41,1.20),(.31,.98),(.19,.76)], 26, True)],
        blue=[band(.40,.20,.10,.035,26)]+[box((s*.20,.44,z),(.16,.18,.14),.03,.02) for s in (1,-1) for z in (.24,-.24)], yellow=strut+[band(.29,.74,.05,.03,26)], orange=[lathe([(0,.70),(.185,.70),(.185,.74),(0,.75)], 22), band(.455,1.18,.04,.025,26)], mid=rivets((-.44,.44),.095,(-.44,.44))+[tube([(s*.36,.30,.14),(s*.42,.52,.10),(s*.27,.72,.06)],.03) for s in (1,-1)])
def hyd_thruster():
    """Smooth and long, with a narrow bell and pale cyan rings."""
    fin = [rot(loft([[(x,y,z) for x, y in ((.34,.14),(.52,.14),(.50,.34),(.30,.86),(.24,.86))] for z in (-.022,.022)]), y=a) for a in (45,135,225,315)]
    return dict(light=[lathe([(0,.10),(.34,.10),(.38,.16),(.37,.40),(.30,.70),(.22,.90),(.17,.98),(0,.98)], 30), port(.56,.13,0,90), port(-.56,.13,0,-90), port(0,.13,-.56,180,.15)]+fin,
        dark=[lathe([(0,0),(.54,0),(.56,.03),(.54,.09),(0,.11)], 30), lathe([(.12,.94),(.18,.94),(.20,1.06),(.27,1.30),(.33,1.52),(.335,1.60),(.29,1.60),(.285,1.52),(.22,1.30),(.14,1.08)], 28, True)]+[box((s*.51,.12,0),(.10,.10,.20),.02,.015) for s in (1,-1)]+[box((0,.12,-.51),(.18,.10,.10),.02,.015)],
        cyan=[band(.385,.24,.035,.012,30), band(.345,.52,.03,.014,30), band(.17,.96,.05,.03,28), band(.31,1.50,.035,.022,28)], mid=[at(rot(lathe([(0,-.16),(.05,-.12),(.055,.10),(0,.16)], 12), x=8), .0,.50,.40), at(rot(lathe([(0,-.16),(.05,-.12),(.055,.10),(0,.16)], 12), x=-8), .0,.50,-.40)], blue=[lathe([(0,1.0),(.135,1.0),(.135,1.03),(0,1.04)], 20)])
def terminal():
    """A desk with a leaning screen. The player stands at +Z."""
    side = lambda s: loft([[(s*x,y,z) for y, z in ((.04,-.30),(.04,.18),(.66,.30),(.76,.30),(.98,-.10),(1.32,-.22),(1.32,-.32),(.60,-.32))] for x in (.52,.58)])
    slab = lambda t: at(rot(t, x=70), 0,1.02,-.14)
    return dict(light=[side(1), side(-1), box((0,.40,-.10),(1.06,.70,.36),.04,.03), port(0,.16,-.33,180,.15), port(.24,.16,-.33,180,.15), port(-.24,.16,-.33,180,.15), port(.40,.16,-.33,180,.13)], dark=[box((0,.04,-.06),(1.16,.08,.52),.06,.02), slab(box((0,0,0),(1.02,.05,.66),.03,.015)), at(rot(box((0,0,0),(1.0,.04,.34),.02,.01), x=16), 0,.735,.12)],
        blue=[box((0,.42,.09),(.80,.34,.03),.03,.012)], yellow=[slab(tube(chamfer([(-.50,.03,-.32),(.50,.03,-.32),(.50,.03,.32),(-.50,.03,.32)],.05),.016,loop=True))], mid=[at(rot(box((0,0,0),(.52,.02,.14),.01,.006), x=16), -.14,.762,.14)]+[at(rot(cyl(.022,0,.03,10,.004), x=16), .24+.07*i,.765,.10) for i in range(3)], green=[at(rot(cyl(.018,.0,.028,10,.004), x=16), .24,.750,.17)], orange=[at(rot(cyl(.018,0,.028,10,.004), x=16), .31,.750,.17)], cyan=[at(rot(cyl(.018,0,.028,10,.004), x=16), .38,.750,.17)])
def terminal_screen(): return dict(cyan=[at(rot(box((0,0,0),(.94,.01,.58),.02,.003), x=70), 0,1.02+.028*math.cos(math.radians(70)),-.14+.028*math.sin(math.radians(70)))])

# ---- items of version 0.9 ----
def steel_plate(): return dict(mid=[at(rot(box((0,0,0),(.42,.035,.30),.02,.008), y=a), 0,.02+.042*i,0) for i, a in enumerate((0,7,-5))], light=[at(rot(box((0,0,0),(.42,.035,.30),.02,.008), y=12), 0,.146,0)], dark=[at(rot(x, y=12), 0,.16,0) for x in bolts([(a,0,b) for a in (-.17,.17) for b in (-.11,.11)],.016,.012)])
def copper_wire(): return dict(copper=[lathe([(.09,.03)]+[(.17+.012*(i%2),.03+.022*i) for i in range(12)]+[(.09,.27)], 22, True), tube([(.17,.26,.02),(.22,.24,.10),(.24,.12,.16),(.22,.02,.22)],.011)], dark=[cyl(.095,.0,.03,16,.006), cyl(.095,.27,.30,16,.006), cyl(.06,.02,.28,12)])
def gear(r, n, y, h):
    p = [(rr*math.cos(2*math.pi*(i+o)/n), rr*math.sin(2*math.pi*(i+o)/n)) for i in range(n) for o, rr in ((-.30,r*.80),(-.18,r),(.18,r),(.30,r*.80))]
    return loft([[(x,yy,z) for x, z in p] for yy in (y,y+h)])
def mechanical_component(): return dict(mid=[at(gear(.17,10,0,.07), -.06,.02,0)], light=[at(gear(.11,8,0,.07), .16,.05,.10)], dark=[at(cyl(.05,0,.16,12), -.06,0,0), at(cyl(.032,0,.17,12), .16,0,.10)], yellow=[at(band(.05,.10,.03,.012,12), -.06,0,0)])
def electric_motor(): return dict(blue=[along_z(cyl(.14,-.17,.13,20), 0,.17,0)], dark=[along_z(cyl(.145,-.21,-.16,20), 0,.17,0), along_z(cyl(.145,.12,.17,20), 0,.17,0), box((0,.02,0),(.26,.04,.24),.03,.01)], mid=[along_z(cyl(.03,.16,.29,12,.006), 0,.17,0)], copper=[along_z(band(.14,z,.03,.012,20), 0,.17,0) for z in (-.08,.0,.08)], light=[box((0,.33,-.02),(.10,.05,.12),.02,.01)])
def frame_item(main, trim, r=.026):
    c = [(-.19,-.19),(.19,-.19),(.19,.19),(-.19,.19)]
    ring = lambda y: tube([(x,y,z) for x, z in c], r, 4, True)
    return {main: [ring(.03), ring(.39)]+[tube([(x,.03,z),(x,.39,z)], r, 4) for x, z in c], trim: [box((x,y,z),(.09,.09,.09),.015,.01) for x, z in c for y in (.03,.39)]}
def industrial_frame(): return merge(frame_item('mid','dark'), dict(yellow=[tube([(-.19,.03,.19),(.19,.39,.19)],.016,4), tube([(.19,.03,-.19),(-.19,.39,-.19)],.016,4)]))
def advanced_frame(): return merge(frame_item('light','cyan',.030), dict(blue=[at(rot(cyl(.07,-.09,.09,16), z=90), 0,.21,0)], mid=[rod((-.19,.21,0),(.19,.21,0),.020), rod((0,.21,-.19),(0,.21,.19),.020), rod((0,.03,0),(0,.39,0),.02)]))
def reinforced_glass():
    pane = lambda t: at(rot(t, x=-72), 0,.21,0)
    return dict(cyan=[pane(box((0,0,0),(.38,.03,.38),.02,.006))], dark=[pane(tube([(-.20,0,-.20),(.20,0,-.20),(.20,0,.20),(-.20,0,.20)],.024,4,True))], mid=[pane(rod((-.18,.0,x),(.18,.0,x),.009)) for x in (-.07,.07)]+[pane(rod((x,.0,-.18),(x,.0,.18),.009)) for x in (-.07,.07)])
def lightweight_alloy():
    bar = lambda x, y, z, a: at(rot(loft([[(p,q,r) for p, r in outline(w,d,.03,2)] for q, w, d in ((0,.13,.40),(.02,.15,.42),(.07,.15,.42),(.09,.12,.38))]), y=a), x, y, z)
    return dict(light=[bar(-.17,0,0,0), bar(0,0,0,0), bar(.17,0,0,0), bar(-.085,.092,0,0), bar(.085,.092,0,0)], cyan=[at(box((0,0,0),(.13,.012,.05),.01,.003), x,.186,0) for x in (-.085,.085)])
def circuit_board(): return dict(green=[box((0,.03,0),(.44,.03,.32),.02,.006)], dark=[box((-.06,.06,.02),(.13,.04,.13),.01,.006), box((.13,.055,-.07),(.09,.03,.07),.008,.005), box((.13,.055,.08),(.09,.03,.05),.008,.005)], yellow=[box((-.17,.048,z),(.05,.008,.016),.004,.002) for z in np.linspace(-.11,.11,6)], copper=[tube([(-.14,.047,.11),(.02,.047,.11),(.06,.047,.08),(.08,.047,.08)],.006,4), tube([(.01,.047,-.02),(.05,.047,-.07),(.08,.047,-.07)],.006,4), tube([(-.14,.047,-.11),(.02,.047,-.12),(.18,.047,-.12)],.006,4)], light=[at(cyl(.018,.04,.09,10,.004), x,0,-.12) for x in (-.05,.0)])
def processing_unit(): return dict(dark=[box((0,.05,0),(.36,.05,.36),.03,.01)], light=[box((0,.095,0),(.26,.05,.26),.02,.012)], cyan=[box((0,.125,0),(.15,.014,.15),.02,.004)], yellow=[box((s*.20,.04,z),(.05,.018,.022),.004,.003) for s in (1,-1) for z in np.linspace(-.13,.13,6)]+[box((x,.04,s*.20),(.022,.018,.05),.004,.003) for s in (1,-1) for x in np.linspace(-.13,.13,6)], blue=[box((x,.123,0),(.012,.01,.24),.003,.002) for x in (-.10,.10)])
COLOURS = dict(light=LIGHT, dark=DARK, mid=MID, blue=BLUE, yellow=YELLOW, green=GREEN, orange=ORANGE, brown=BROWN, cyan=CYAN, purple=PURPLE, copper=COPPER)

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
    # Corners that are alike in every way are written once, which keeps the mod's file small.
    num = lambda v, d: (f"{v:.{d}f}".rstrip("0").rstrip(".") or "0").replace("-0", "0") if abs(v) < .5*10**-d else f"{v:.{d}f}".rstrip("0").rstrip(".")
    seen, rows, order = {}, [], []
    for (x,y,z), (u,v), (a,b,c) in zip(V, vt, vn):
        row = (" ".join((num(-x,4),num(y,4),num(z,4))), " ".join((num(u/.8,3),num(v/.8,3))), " ".join((num(-a,2),num(b,2),num(c,2))))
        if row not in seen: rows.append(row); seen[row] = len(rows)
        order.append(seen[row])
    L = ["v "+r[0] for r in rows]+["vt "+r[1] for r in rows]+["vn "+r[2] for r in rows]
    L += ["f "+" ".join(f"{order[i-1]}/{order[i-1]}/{order[i-1]}" for i in f[::-1]) for f in faces]
    (OUT/f"{name}.obj").write_text("\n".join(L)+"\n", newline="\n"); return len(faces)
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
