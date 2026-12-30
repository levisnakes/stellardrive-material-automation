"""Writes content/ma_auger.obj: a pointed shaft with a spiral blade. Tip at y=0, top at y=1.6."""
import math, pathlib
V, F = [], []
def v(x, y, z): V.append((x, y, z)); return len(V)
def quad(a, b, c, d): F.append((a, b, c)); F.append((a, c, d))
N = 12
rings = [[v(r*math.cos(2*math.pi*i/N), y, r*math.sin(2*math.pi*i/N)) for i in range(N)] for r, y in ((.02, 0), (.09, .25), (.09, 1.6))]
for lo, hi in zip(rings, rings[1:]):
    for i in range(N): quad(lo[i], hi[i], hi[(i+1) % N], lo[(i+1) % N])
turns, steps, thick = 3.5, 70, .035
prev = None
for s in range(steps + 1):
    t = s/steps; a = 2*math.pi*turns*t; y = .06 + 1.2*t; r = .07 + .23*min(1, t*2.2)
    c, d = math.cos(a), math.sin(a)
    cur = [v(.05*c, y+thick, .05*d), v(r*c, y+thick, r*d), v(r*c, y, r*d), v(.05*c, y, .05*d)]
    if prev:
        for i in range(4): quad(prev[i], cur[i], cur[(i+1) % 4], prev[(i+1) % 4])
    prev = cur
lines = [f"v {x:.4f} {y:.4f} {z:.4f}" for x, y, z in V]
# Separate normals per face give the flat look the game's own parts have.
faces = []
for n, (a, b, c) in enumerate(F, 1):
    p, q, r = V[a-1], V[b-1], V[c-1]
    u = [q[i]-p[i] for i in range(3)]; w = [r[i]-p[i] for i in range(3)]
    m = [u[1]*w[2]-u[2]*w[1], u[2]*w[0]-u[0]*w[2], u[0]*w[1]-u[1]*w[0]]; l = math.sqrt(sum(k*k for k in m)) or 1
    lines.append("vn %.4f %.4f %.4f" % tuple(k/l for k in m)); faces.append(f"f {a}//{n} {b}//{n} {c}//{n}")
pathlib.Path(__file__).resolve().parent.parent.joinpath("content/ma_auger.obj").write_text("\n".join(lines+faces)+"\n")
print(len(V), "points", len(F), "faces")
