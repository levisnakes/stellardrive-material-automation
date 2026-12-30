"""Renders the mod page pictures in media/ from the same shapes the game loads (content/pack.json)."""
import json, pathlib
import numpy as np
import models as M
from PIL import Image, ImageDraw, ImageFont
ROOT = pathlib.Path(__file__).resolve().parent.parent
PACK = json.loads((ROOT/"content/pack.json").read_text()); PARTS = {p["asset"]: p for p in PACK["parts"]}
PARTS.update({i["name"]: dict(label=i["name"], visual=i["model"], sockets=[], bounds=dict(size=[1,1,1])) for i in PACK["items"]})
BG, INK = (30, 34, 44), (14, 15, 19)
def cube():
    out = []
    for ax in range(3):
        for s in (-.5, .5):
            q = []
            for a, b in ((-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)):
                v = [0,0,0]; v[ax] = s; v[(ax+1)%3] = a; v[(ax+2)%3] = b; q.append(v)
            out += [[q[0],q[1],q[2]],[q[0],q[2],q[3]]]
    return out
def lathe(prof, n=28):
    out, P = [], lambda r,y,i: [r*math.cos(2*math.pi*i/n), y, r*math.sin(2*math.pi*i/n)]
    for (r,y),(s,z) in zip(prof, prof[1:]):
        for i in range(n): out += [[P(r,y,i),P(s,z,i),P(s,z,i+1)],[P(r,y,i),P(s,z,i+1),P(r,y,i+1)]]
    return out
def obj(name):
    """Triangles, smooth normals and texture positions, mirrored in X the way the game loads them."""
    v, vt, vn, out = [], [], [], []
    for l in (ROOT/"content"/name).read_text().splitlines():
        p = l.split(); f = [float(x) for x in p[1:]] if p[0] != "f" else None
        if p[0] == "v": v.append([-f[0],f[1],f[2]])
        elif p[0] == "vt": vt.append(f)
        elif p[0] == "vn": vn.append([-f[0],f[1],f[2]])
        else: out.append([[int(k)-1 for k in x.split("/")] for x in p[1:]])
    I = np.array(out); return np.array(v)[I[...,0]], np.array(vn)[I[...,2]], np.array(vt)[I[...,1]]
INKED = np.asarray(Image.open(ROOT/"content/ma_ink.png").convert("L"))/255
def euler(e):
    x, y, z = np.radians(e); c, s = np.cos, np.sin
    X = np.array([[1,0,0],[0,c(x),-s(x)],[0,s(x),c(x)]]); Y = np.array([[c(y),0,s(y)],[0,1,0],[-s(y),0,c(y)]]); Z = np.array([[c(z),-s(z),0],[s(z),c(z),0],[0,0,1]])
    return Y@X@Z
def flat(t):
    n = np.cross(t[:,1]-t[:,0], t[:,2]-t[:,0]); n /= np.linalg.norm(n, axis=1, keepdims=True)+1e-12; return np.repeat(n[:,None], 3, 1)
OFF_WALL = np.array([[-1,0,0],[0,0,1],[0,1,0]])   # a wall part's axes as seen on a wall that faces +Z
def tris(asset, at=(0,0,0), turn=0, wall=False, aim=(0,0)):
    T, C, N, U = [], [], [], []; R = euler([0,turn,0])@(OFF_WALL if wall else np.eye(3))
    def add(t, n, u, c): T.append(t@R.T+np.array(at)); N.append(n@R.T); U.append(u); C.append(np.tile(c, (len(t),1)))
    for m in PARTS[asset]["visual"]["meshes"]:
        if m.get("shape") == "text": continue
        t, n, u = obj(m["resource"]); r = euler(m.get("rotation", [0,0,0]))
        if m["resource"].startswith("ma_yaw_"): r = euler([0,aim[0],0])
        if m["resource"].startswith("ma_aim_"): r = euler([-aim[1],aim[0],0])
        add(t@r.T+np.array(m["position"]), n@r.T, u, m["color"])
    # The game puts its own cable plugs on the sockets. These plain rings stand in for them.
    hw = {"item":[1,.54,.24], "power":[1,.89,.25], "signal":[.4,.8,.51]}
    for k in PARTS[asset]["sockets"]:
        x, y, z = k["position"]; b = PARTS[asset]["bounds"]["size"]; a = (90 if x > 0 else -90) if abs(x)/b[0] > abs(z)/b[2] else (0 if z > 0 else 180)
        for t, c in ((M.lathe([(.032,0),(.06,0),(.06,.022),(.05,.032),(.032,.032)], 16, True), M.DARK), (M.lathe([(0,0),(.034,0),(.034,.012),(0,.012)], 16), hw[k["type"]])):
            t = M.at(M.rot(M.rot(t, x=90), y=a), x, y, z); add(t, flat(t), t[...,:2]*0+.5, c)
    return tuple(map(np.concatenate, (T, C, N, U)))
def wall(w, h):
    out = []
    for i in range(round(w/.25)):
        t = M.box((-w/2+.125+i*.25, 0, -.05), (.24,h,.1), .01, .01, 1); out.append((t, np.tile([.62,.42,.27] if i%2 else [.58,.39,.25], (len(t),1)), flat(t), np.stack([t[...,1]*.5+i*.3, t[...,0]*3], -1)))
    return tuple(map(np.concatenate, zip(*out)))
def render(scene, size, yaw, pitch, box=None, ss=2, margin=.08):
    W, H = size[0]*ss, size[1]*ss
    T = np.concatenate([s[0] for s in scene]); C, VN, UV = (np.concatenate([s[i] for s in scene]) for i in (1,2,3))
    f = euler([pitch, yaw, 0])@[0,0,1]; r = np.cross([0,1,0], f); r /= np.linalg.norm(r); u = np.cross(f, r)
    P = np.stack([T@r, T@u, T@f], -1)
    lo, hi = P[...,:2].min((0,1)), P[...,:2].max((0,1)); bx = box or (0,0,1,1)
    k = min(W*(bx[2]-bx[0])*(1-2*margin)/(hi[0]-lo[0]), H*(bx[3]-bx[1])*(1-2*margin)/(hi[1]-lo[1]))
    mid = (lo+hi)/2; X = W*(bx[0]+bx[2])/2+(P[...,0]-mid[0])*k; Y = H*(bx[1]+bx[3])/2-(P[...,1]-mid[1])*k; Z = P[...,2]
    n = np.cross(T[:,1]-T[:,0], T[:,2]-T[:,0]); n /= np.linalg.norm(n, axis=1, keepdims=True)+1e-12; n[(n@f) > 0] *= -1
    L = np.array([-.35,.8,-.5])@np.array([r,[0,1,0],f]); L /= np.linalg.norm(L)
    zb = np.full((H,W), 1e9); idx = np.full((H,W), -1); bp = np.zeros((H,W)); bq = np.zeros((H,W))
    for i in range(len(T)):
        x, y = X[i], Y[i]; a, b = max(int(x.min()),0), min(int(x.max())+2,W); c, d = max(int(y.min()),0), min(int(y.max())+2,H)
        den = (y[1]-y[2])*(x[0]-x[2])+(x[2]-x[1])*(y[0]-y[2])
        if abs(den) < 1e-9 or a >= b or c >= d: continue
        gx, gy = np.meshgrid(np.arange(a,b)+.5, np.arange(c,d)+.5)
        p = ((y[1]-y[2])*(gx-x[2])+(x[2]-x[1])*(gy-y[2]))/den; q = ((y[2]-y[0])*(gx-x[2])+(x[0]-x[2])*(gy-y[2]))/den; o = 1-p-q
        z = p*Z[i,0]+q*Z[i,1]+o*Z[i,2]; s = zb[c:d,a:b]; ok = (p>=-1e-6)&(q>=-1e-6)&(o>=-1e-6)&(z<s); s[ok] = z[ok]; idx[c:d,a:b][ok] = i; bp[c:d,a:b][ok] = p[ok]; bq[c:d,a:b][ok] = q[ok]
    g = np.linspace(1.25,.8,H)[:,None,None]; img = np.ones((H,W,1))*np.array(BG)/255*g
    hit = idx >= 0; k3 = idx[hit]; w = np.stack([bp[hit], bq[hit], 1-bp[hit]-bq[hit]], -1)[...,None]; vn = (VN[k3]*w).sum(1); vn /= np.linalg.norm(vn, axis=1, keepdims=True)+1e-9
    uv = (UV[k3]*w).sum(1) % 1; ink = INKED[((1-uv[:,1])*511).astype(int), (uv[:,0]*511).astype(int)]
    img[hit] = np.clip(C[k3]*(ink*(.5+.72*np.clip(vn@L, 0, 1)))[:,None], 0, 1)
    N = np.where(hit[...,None], n[idx], 0); zz = np.where(hit, zb, 99); e = np.zeros((H,W), bool)
    for ax in (0,1):
        jump = (np.abs(np.diff(zz, axis=ax)) > .09) | ((np.diff(N, axis=ax)**2).sum(-1) > .55)
        if ax == 0: e[1:] |= jump; e[:-1] |= jump
        else: e[:,1:] |= jump; e[:,:-1] |= jump
    img[e] = np.array(INK)/255
    return Image.fromarray((img*255).astype(np.uint8)).resize(size, Image.LANCZOS), (lambda p: ((W*(bx[0]+bx[2])/2+(np.dot(p,r)-mid[0])*k)/ss, (H*(bx[1]+bx[3])/2-(np.dot(p,u)-mid[1])*k)/ss))
def font(s, bold=True): return ImageFont.truetype("C:/Windows/Fonts/"+("segoeuib.ttf" if bold else "segoeui.ttf"), s)
def save(im, name): im.save(ROOT/"media"/name, optimize=True); print(name, im.size)
if __name__ == "__main__":
    D, S = "MAWoodDrill", "MAShipSaw"
    save(render([tris(D, wall=True)], (512,512), 215, 20)[0], "icon.png")
    pair = [tris(D,(-.8,0,0), wall=True), tris(S,(.8,0,0), wall=True), wall(3,1.25)]
    im, _ = render(pair, (1280,720), 212, 20, (.42,0,1,1)); d = ImageDraw.Draw(im)
    d.text((70,235), "Material\nAutomation", font=font(84), fill=(245,245,245), spacing=0)
    d.text((74,460), "Mine, move and sort\nmaterials on your ship", font=font(32,False), fill=(190,198,214)); save(im, "thumbnail.png")
    for a, name in ((D,"ship-drill"),(S,"ship-saw")):
        im, _ = render([tris(a, wall=True), wall(1.5,1.5)], (1280,720), 215, 20, (0,.0,1,.88)); d = ImageDraw.Draw(im)
        d.text((640,664), PARTS[a]["label"], font=font(40), fill=(245,245,245), anchor="mm"); save(im, name+".png")
    # The turret at work: a rock ahead of it and the beam between them.
    T, aim = "MAAutoMiner", (28,4); hinge = np.array([0,M.HINGE,0]); way = euler([-aim[1],aim[0],0])
    beam = M.tube([hinge+way@[0,0,.95], hinge+way@[0,0,2.75]], .022); rng = np.random.default_rng(4)
    rock = M.lathe([(0,-.42),(.30,-.36),(.46,-.10),(.42,.16),(.24,.36),(0,.40)], 9); rock = rock*(1+.10*np.sin(rock[...,:1]*9+rock[...,1:2]*7)); rock = rock+hinge+way@[0,0,3.1]
    lit = lambda t, c, u=0: (t, np.tile(c, (len(t),1)), flat(t), np.stack([t[...,0], t[...,1]], -1)*u+.5*(u==0))
    im, _ = render([tris(T, aim=aim), lit(rock, [.62,.55,.50], 1), lit(beam, [3,1.5,.8])], (1280,720), 238, 16, (0,0,1,.88)); d = ImageDraw.Draw(im)
    d.text((640,664), PARTS[T]["label"], font=font(40), fill=(245,245,245), anchor="mm"); save(im, "laser-turret.png")
    row = ["MAPipeJunction","MAFeeder","MASorter","MAStockMonitor"]; xs = [1.55,.6,-.45,-1.5]
    im, at = render([tris(a,(x,0,0),35) for a, x in zip(row, xs)], (1280,720), 180, 20, (0,.0,1,.9)); d = ImageDraw.Draw(im)
    for a, x in zip(row, xs): px, py = at(np.array([x,0,0])); d.text((px,at(np.array([0,0,0]))[1]+95), PARTS[a]["label"], font=font(24), fill=(245,245,245), anchor="mm")
    save(im, "machines.png")
    # The factory: three machines, with what each one makes standing in front of it.
    row = [("MAKiln","Charcoal"),("MAFuelPress","Star Fuel"),("MASmelter","Steel")]; xs = [1.45,0,-1.45]
    im, at = render([s for (a, i), x in zip(row, xs) for s in (tris(a,(x,0,0),25), tris(i,(x-.28,0,1.0),25))], (1280,720), 180, 22, (0,.0,1,.88)); d = ImageDraw.Draw(im)
    for (a, i), x in zip(row, xs): px = at(np.array([x,0,0]))[0]; d.text((px,640), PARTS[a]["label"], font=font(28), fill=(245,245,245), anchor="mm"); d.text((px,676), "makes "+i, font=font(22,False), fill=(190,198,214), anchor="mm")
    save(im, "factory.png")
    im, _ = render([tris("MABlastThruster", wall=True), wall(1.5,1.5)], (1280,720), 215, 20, (0,.0,1,.88)); d = ImageDraw.Draw(im)
    d.text((640,664), PARTS["MABlastThruster"]["label"], font=font(40), fill=(245,245,245), anchor="mm"); save(im, "blast-thruster.png")
