"""Builds the raptor skeleton voxel model (2px voxels, 8 per block) and writes
resources/assets/theseoldbones/config/skeletons/raptor.json. Also renders tools/raptor_preview.png.
Axes: x = length (tail tip at 0, snout at +x), y = up, z = width (centre 12)."""
import json, math, os
import numpy as np
from PIL import Image

SX, SY, SZ = 80, 48, 24
CZ = 11.5
grid = np.zeros((SX, SY, SZ), dtype=np.uint8)
PARTS = ['skull', 'neck', 'spine', 'ribcage', 'hips', 'tail', 'arml', 'armr', 'legl', 'legr', 'footl', 'footr']
SIDE = {-1: 'l', 1: 'r'}
PI = {p: i + 1 for i, p in enumerate(PARTS)}

def put(x, y, z, part):
    xi, yi, zi = int(round(x)), int(round(y)), int(round(z))
    if 0 <= xi < SX and 0 <= yi < SY and 0 <= zi < SZ and grid[xi, yi, zi] == 0:
        grid[xi, yi, zi] = PI[part]

def sphere(c, r, part):
    for x in range(int(c[0] - r - 1), int(c[0] + r + 2)):
        for y in range(int(c[1] - r - 1), int(c[1] + r + 2)):
            for z in range(int(c[2] - r - 1), int(c[2] + r + 2)):
                if (x - c[0]) ** 2 + (y - c[1]) ** 2 + (z - c[2]) ** 2 <= r * r + 0.25:
                    put(x, y, z, part)

def capsule(a, b, r1, part, r2=None):
    r2 = r1 if r2 is None else r2
    n = int(max(abs(b[i] - a[i]) for i in range(3)) * 2) + 1
    for i in range(n + 1):
        t = i / n
        sphere([a[k] + (b[k] - a[k]) * t for k in range(3)], r1 + (r2 - r1) * t, part)

def poly(pts, r, part, r_end=None):
    for i in range(len(pts) - 1):
        ra = r if r_end is None else r + (r_end - r) * i / (len(pts) - 1)
        rb = r if r_end is None else r + (r_end - r) * (i + 1) / (len(pts) - 1)
        capsule(pts[i], pts[i + 1], ra, part, rb)

# ---- tail: long, held out straight and slightly raised, with little vertebra spines
tail = [(3, 31, CZ), (10, 29, CZ), (18, 27.5, CZ), (26, 26.5, CZ), (31, 26.5, CZ)]
poly(tail, 0.6, 'tail', 1.6)
for x in range(6, 30, 3):
    y = np.interp(x, [p[0] for p in tail], [p[1] for p in tail])
    capsule((x, y, CZ), (x - 0.5, y + 1.5 + x / 15, CZ), 0.5, 'tail')
    capsule((x, y - 1, CZ), (x - 0.5, y - 2.5 - x / 20, CZ), 0.5, 'tail')   # chevrons

# ---- hips (ilium blade, pubis with "boot", ischium)
for z in (CZ - 2, CZ + 2):
    capsule((29, 28, z), (37, 28, z), 1.4, 'hips')
    capsule((30, 30, z), (36, 30, z), 1.0, 'hips')
    capsule((33, 26, z), (37, 15, z), 1.0, 'hips')                 # pubis
    capsule((35, 14.5, z), (39, 14.5, z), 1.2, 'hips')             # pubic boot
    capsule((31, 26, z), (28, 19, z), 0.9, 'hips')                 # ischium

# ---- back spine with neural spines
back = [(31, 27, CZ), (38, 28.5, CZ), (45, 30, CZ), (51, 31, CZ)]
poly(back, 1.6, 'spine')
for x in range(32, 52, 2):
    y = np.interp(x, [p[0] for p in back], [p[1] for p in back])
    capsule((x, y, CZ), (x - 0.5, y + 3.5, CZ), 0.6, 'spine')

# ---- ribcage
for i, x in enumerate(range(38, 52, 3)):
    y = np.interp(x, [p[0] for p in back], [p[1] for p in back])
    depth = 10 - abs(i - 2) * 1.5
    for s in (-1, 1):
        poly([(x, y, CZ + s * 1.5), (x + 0.5, y - 2, CZ + s * 6), (x + 1, y - depth * 0.6, CZ + s * 7),
              (x + 1.5, y - depth, CZ + s * 4.5), (x + 2, y - depth - 1, CZ + s * 1)], 0.6, 'ribcage')
# gastralia (belly ribs)
for x in range(34, 47, 3):
    capsule((x, 17.5, CZ - 4), (x + 1, 17, CZ + 4), 0.5, 'ribcage')

# ---- neck: S-curve up and forward
neck = [(51, 31, CZ), (55, 33, CZ), (58, 37, CZ), (61, 39.5, CZ)]
poly(neck, 1.7, 'neck', 1.4)
for (x, y, _) in neck[1:3]:
    capsule((x, y, CZ), (x - 1, y + 2.2, CZ), 0.6, 'neck')

# ---- skull: long, deep snout, big openings, teeth
def skull_profile(x):
    """top and bottom of the upper skull at length position x (60..78)"""
    t = (x - 60) / 18
    top = 44 - t * 4.5
    bot = 38.5 - t * 1.5
    half = 4.0 - t * 2.4
    return top, bot, half
for xi in range(60, 79):
    top, bot, half = skull_profile(xi)
    for yi in range(int(bot), int(top) + 1):
        for zi in range(SZ):
            dz = abs(zi - CZ)
            # hollow inside -> a shell of bone
            inside = (yi > bot + 1 and yi < top - 1 and dz < half - 1.2)
            if dz <= half and not inside:
                put(xi, yi, zi, 'skull')
# eye socket + antorbital opening (clear the side walls)
def clear_side(x0, x1, y0, y1):
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            for z in range(SZ):
                if grid[x, y, z] == PI['skull'] and abs(z - CZ) > 1.5 and not (y >= 43): grid[x, y, z] = 0
clear_side(63, 65, 41, 42)     # orbit
clear_side(67, 72, 39, 40)     # antorbital fenestra
# lower jaw
for xi in range(61, 78):
    t = (xi - 61) / 17
    yb = 36.5 - t * 0.5
    half = 3.6 - t * 2.2
    for zi in range(SZ):
        if abs(zi - CZ) <= half and abs(zi - CZ) >= half - 1.2:
            put(xi, yb, zi, 'skull'); put(xi, yb + 0.6, zi, 'skull')
# teeth (upper pointing down, lower pointing up)
for x in range(64, 78, 2):
    _, bot, half = skull_profile(x)
    for s in (-1, 1):
        put(x, bot - 1, CZ + s * (half - 0.5), 'skull')
        put(x + 1, 37.5, CZ + s * (half - 0.8), 'skull')

# ---- small arms with three claws
for s in (-1, 1):
    z = CZ + s * 5
    poly([(50, 27, CZ + s * 3.5), (53, 24, z), (56, 22, z)], 0.9, 'arm' + SIDE[s])
    for k in range(3):
        capsule((56, 22, z), (58.5, 20.5 - k * 0.8, z + s * (k - 1) * 0.6), 0.45, 'arm' + SIDE[s])

# ---- legs: thick femur, long shin, metatarsus, toes with claws
for s in (-1, 1):
    z = CZ + s * 4.5
    capsule((33, 27, CZ + s * 3), (37, 16, z), 1.8, 'leg' + SIDE[s], 1.5)         # femur
    capsule((37, 16, z), (33, 6, z), 1.4, 'leg' + SIDE[s], 1.1)                    # tibia
    capsule((33, 6, z), (35, 1.5, z), 1.0, 'foot' + SIDE[s], 0.9)                  # metatarsus
    for k in (-1, 0, 1):
        capsule((35, 1, z), (40, 1, z + k * 1.3), 0.6, 'foot' + SIDE[s], 0.45)     # toes
    capsule((35, 1.5, z - s * 1.2), (36.5, 3.5, z - s * 1.4), 0.55, 'foot' + SIDE[s])  # raised sickle claw
    put(37, 4, z - s * 1.4, 'foot' + SIDE[s])

# ---------------------------------------------------------------- write
flat = grid.transpose(1, 2, 0).flatten()   # index = (y*SZ + z)*SX + x
chars = ''.join('.' if v == 0 else chr(ord('a') + v - 1) for v in flat)
# run length encode: "<count><char>"
rle = []
prev, n = chars[0], 0
for ch in chars:
    if ch == prev: n += 1
    else:
        rle.append('%d%s' % (n, prev)); prev, n = ch, 1
rle.append('%d%s' % (n, prev))
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
out = os.path.join(root, 'resources', 'assets', 'theseoldbones', 'config', 'skeletons', 'raptor.json')
os.makedirs(os.path.dirname(out), exist_ok=True)
SPAWN = {"chancePerChunk": 0.015, "minY": 40, "maxY": 90, "minTemp": 4, "maxTemp": 24, "minRain": 0.25, "maxRain": 0.7,
         "minForest": 0, "maxForest": 0.35, "maxMissingParts": 3}
json.dump({"name": "raptor", "displayName": "Raptor", "spawn": SPAWN, "size": [SX, SY, SZ], "voxelsPerBlock": 8, "parts": PARTS, "rle": ''.join(rle)}, open(out, 'w'))
print('bone voxels', int((grid > 0).sum()), 'blocks touched', len({(x // 8, y // 8, z // 8) for x, y, z in zip(*np.nonzero(grid))}), 'rle chars', len(''.join(rle)))

# preview: side view (looking along z) and top view
cols = [(0, 0, 0)] + [(230, 214, 178)] * len(PARTS)
side = np.zeros((SY, SX, 3), dtype=np.uint8) + 40
occ = grid.max(axis=2)
for x in range(SX):
    for y in range(SY):
        if occ[x, y]: side[SY - 1 - y, x] = (230, 214, 178)
for bx in range(0, SX, 8): side[:, bx] = np.maximum(side[:, bx], 70)
for by in range(0, SY, 8): side[SY - 1 - by] = np.maximum(side[SY - 1 - by], 70)
top = np.zeros((SZ, SX, 3), dtype=np.uint8) + 40
occ2 = grid.max(axis=1)
for x in range(SX):
    for z in range(SZ):
        if occ2[x, z]: top[z, x] = (230, 214, 178)
img = np.concatenate([side, np.zeros((4, SX, 3), dtype=np.uint8), top], axis=0)
Image.fromarray(img).resize((SX * 8, img.shape[0] * 8), Image.NEAREST).save(os.path.join(root, 'tools', 'raptor_preview.png'))

# ---- key cells: each part's "home" block (the one with most of that part), all distinct
from collections import Counter
counts = {p: Counter() for p in PARTS}
for x, y, z in zip(*np.nonzero(grid)):
    counts[PARTS[grid[x, y, z] - 1]][(int(x) // 8, int(y) // 8, int(z) // 8)] += 1
keys, used = {}, set()
for p in sorted(PARTS, key=lambda p: sum(counts[p].values())):
    for cell, n in counts[p].most_common():
        if cell not in used:
            keys[p] = list(cell); used.add(cell); break
d = json.load(open(out)); d['keys'] = keys; json.dump(d, open(out, 'w'))
print('keys', keys)

# ---- clay forming recipes: a clay cast of each part's side silhouette (unlocked by holding the real bone)
rdir = os.path.join(root, 'resources', 'assets', 'theseoldbones', 'recipes', 'clayforming', 'replica')
os.makedirs(rdir, exist_ok=True)
for pi, part in enumerate(PARTS):
    xs, ys, zs = np.nonzero(grid == pi + 1)
    if len(xs) == 0: continue
    # project onto the plane of its two biggest extents
    ext = [xs.max() - xs.min() + 1, ys.max() - ys.min() + 1, zs.max() - zs.min() + 1]
    axes = sorted(range(3), key=lambda a: -ext[a])[:2]
    coords = [xs, ys, zs]
    a0, a1 = coords[axes[0]] - coords[axes[0]].min(), coords[axes[1]] - coords[axes[1]].min()
    scale = 15.0 / max(ext[axes[0]], ext[axes[1]])
    rows = [['_'] * 16 for _ in range(16)]
    for u, v in zip(a0, a1):
        rows[min(15, int(v * scale))][min(15, int(u * scale))] = '#'
    # thicken a bit so it holds together
    rows2 = [r[:] for r in rows]
    for j in range(16):
        for i in range(16):
            if rows[j][i] == '#':
                for dj, di in ((0, 1), (1, 0)):
                    if j + dj < 16 and i + di < 16: rows2[j + dj][i + di] = '#'
    layer = [''.join(r) for r in rows2]
    json.dump({
        "ingredient": {"type": "item", "code": "game:clay-*", "name": "type", "allowedVariants": ["blue", "fire", "red"]},
        "pattern": [layer, layer],
        "name": "Clay raptor " + part,
        "output": {"type": "item", "code": "theseoldbones:fossilreplica-raw", "attributes": {"species": "raptor", "part": part}},
    }, open(os.path.join(rdir, 'raptor-' + part + '.json'), 'w'), indent=1)
print('replica recipes written')
