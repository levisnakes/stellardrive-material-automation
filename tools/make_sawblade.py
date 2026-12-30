"""Writes content/ma_sawblade.obj: a flat toothed disc, 1.3 m across, centred on the origin."""
import math, pathlib
TEETH, T = 20, .025
out = []
for i in range(TEETH):
    a, b = 2*math.pi*i/TEETH, 2*math.pi*(i+1)/TEETH
    out += [(.65*math.cos(a), .65*math.sin(a)), (.52*math.cos(b-.02), .52*math.sin(b-.02))]
n = len(out); lines = [f"v {x:.4f} {y} {z:.4f}" for y in (T, -T) for x, z in out] + [f"v 0 {T} 0", f"v 0 {-T} 0", "vn 0 1 0", "vn 0 -1 0"]
faces, k = [], 2
for i in range(n):
    j = (i+1) % n
    faces += [f"f {2*n+1}//1 {j+1}//1 {i+1}//1", f"f {2*n+2}//2 {n+i+1}//2 {n+j+1}//2"]
    (x, z), (u, w) = out[i], out[j]; nx, nz = w-z, x-u; l = math.hypot(nx, nz); k += 1
    lines.append(f"vn {nx/l:.4f} 0 {nz/l:.4f}")
    faces += [f"f {i+1}//{k} {j+1}//{k} {n+j+1}//{k}", f"f {i+1}//{k} {n+j+1}//{k} {n+i+1}//{k}"]
pathlib.Path(__file__).resolve().parent.parent.joinpath("content/ma_sawblade.obj").write_text("\n".join(lines+faces)+"\n")
