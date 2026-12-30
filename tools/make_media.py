"""Renders the mod page pictures in media/ from the same shapes the game loads (content/pack.json)."""
import json, math, pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFont
ROOT = pathlib.Path(__file__).resolve().parent.parent
PARTS = {p["asset"]: p for p in json.loads((ROOT/"content/pack.json").read_text())["parts"]}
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
    v, out = [], []
    for l in (ROOT/"content"/name).read_text().splitlines():
        p = l.split()
        if p[0] == "v": v.append([-float(p[1]), float(p[2]), float(p[3])])
        elif p[0] == "f": out.append([v[int(x.split("/")[0])-1] for x in p[1:]])
    return out
SHAPE = dict(cube=cube(), cylinder=lathe([(0,-1),(.5,-1),(.5,1),(0,1)]), sphere=lathe([(.5*math.sin(a),-.5*math.cos(a)) for a in np.linspace(0,math.pi,14)]))
def euler(e):
    x, y, z = np.radians(e); c, s = np.cos, np.sin
    X = np.array([[1,0,0],[0,c(x),-s(x)],[0,s(x),c(x)]]); Y = np.array([[c(y),0,s(y)],[0,1,0],[-s(y),0,c(y)]]); Z = np.array([[c(z),-s(z),0],[s(z),c(z),0],[0,0,1]])
    return Y@X@Z
def tris(asset, at=(0,0,0), turn=0):
    T, C = [], []
    for m in PARTS[asset]["visual"]["meshes"]:
        if m.get("shape") == "text": continue
        t = np.array(obj(m["resource"]) if "resource" in m else SHAPE[m["shape"]], float)*np.array(m["scale"])
        t = t@euler(m.get("rotation", [0,0,0])).T + np.array(m["position"])
        T.append(t@euler([0,turn,0]).T + np.array(at)); C.append(np.tile(m["color"], (len(t),1)))
    return np.concatenate(T), np.concatenate(C)
def floor(w, d, at=(0,0,0)):
    T, C = [], []
    for i in range(int(w/.25)):
        t = np.array(cube())*[.24,.1,d]+[(-w/2+.125+i*.25)+at[0], -.05+at[1], at[2]]; T.append(t); C.append(np.tile([.55,.34,.18] if i%2 else [.50,.31,.17], (12,1)))
    return np.concatenate(T), np.concatenate(C)
def render(scene, size, yaw, pitch, box=None, ss=2, margin=.08):
    W, H = size[0]*ss, size[1]*ss
    T = np.concatenate([s[0] for s in scene]); C = np.concatenate([s[1] for s in scene])
    f = euler([pitch, yaw, 0])@[0,0,1]; r = np.cross([0,1,0], f); r /= np.linalg.norm(r); u = np.cross(f, r)
    P = np.stack([T@r, T@u, T@f], -1)
    lo, hi = P[...,:2].min((0,1)), P[...,:2].max((0,1)); bx = box or (0,0,1,1)
    k = min(W*(bx[2]-bx[0])*(1-2*margin)/(hi[0]-lo[0]), H*(bx[3]-bx[1])*(1-2*margin)/(hi[1]-lo[1]))
    mid = (lo+hi)/2; X = W*(bx[0]+bx[2])/2+(P[...,0]-mid[0])*k; Y = H*(bx[1]+bx[3])/2-(P[...,1]-mid[1])*k; Z = P[...,2]
    n = np.cross(T[:,1]-T[:,0], T[:,2]-T[:,0]); n /= np.linalg.norm(n, axis=1, keepdims=True)+1e-12; n[(n@f) > 0] *= -1
    L = np.array([-.35,.8,-.5])@np.array([r,[0,1,0],f]); L /= np.linalg.norm(L)
    shade = .45+.7*np.clip(n@L, 0, 1)
    zb = np.full((H,W), 1e9); idx = np.full((H,W), -1)
    for i in range(len(T)):
        x, y = X[i], Y[i]; a, b = max(int(x.min()),0), min(int(x.max())+2,W); c, d = max(int(y.min()),0), min(int(y.max())+2,H)
        den = (y[1]-y[2])*(x[0]-x[2])+(x[2]-x[1])*(y[0]-y[2])
        if abs(den) < 1e-9 or a >= b or c >= d: continue
        gx, gy = np.meshgrid(np.arange(a,b)+.5, np.arange(c,d)+.5)
        p = ((y[1]-y[2])*(gx-x[2])+(x[2]-x[1])*(gy-y[2]))/den; q = ((y[2]-y[0])*(gx-x[2])+(x[0]-x[2])*(gy-y[2]))/den; o = 1-p-q
        z = p*Z[i,0]+q*Z[i,1]+o*Z[i,2]; s = zb[c:d,a:b]; ok = (p>=-1e-6)&(q>=-1e-6)&(o>=-1e-6)&(z<s); s[ok] = z[ok]; idx[c:d,a:b][ok] = i
    g = np.linspace(1.25,.8,H)[:,None,None]; img = np.ones((H,W,1))*np.array(BG)/255*g
    hit = idx >= 0; img[hit] = np.clip(C[idx[hit]]*shade[idx[hit]][:,None], 0, 1)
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
    save(render([tris(D)], (512,512), 215, 24)[0], "icon.png")
    pair = [tris(D,(-.75,0,0)), tris(S,(.75,0,0)), floor(3,1.5,(0,0,-.25))]
    im, _ = render(pair, (1280,720), 212, 24, (.42,0,1,1)); d = ImageDraw.Draw(im)
    d.text((70,235), "Material\nAutomation", font=font(84), fill=(245,245,245), spacing=0)
    d.text((74,460), "Mine, move and sort\nmaterials on your ship", font=font(32,False), fill=(190,198,214)); save(im, "thumbnail.png")
    for a, name in ((D,"ship-drill"),(S,"ship-saw")):
        im, _ = render([tris(a), floor(1.5,1.5,(0,0,-.25))], (1280,720), 215, 24, (0,.0,1,.88)); d = ImageDraw.Draw(im)
        d.text((640,664), PARTS[a]["label"], font=font(40), fill=(245,245,245), anchor="mm"); save(im, name+".png")
    row = ["MAAutoMiner","MAPipeJunction","MAFeeder","MASorter","MAStockMonitor"]; xs = [3.1,1.65,.5,-.75,-2.0]
    im, at = render([tris(a,(x,0,0),35) for a, x in zip(row, xs)], (1280,720), 180, 20, (0,.0,1,.9)); d = ImageDraw.Draw(im)
    for a, x in zip(row, xs): px, py = at(np.array([x,0,0])); d.text((px,at(np.array([0,0,0]))[1]+95), PARTS[a]["label"], font=font(24), fill=(245,245,245), anchor="mm")
    save(im, "machines.png")
