"""Generates all textures and shapes for These Old Bones (original art, procedural).
Run: python3 tools/gen_assets.py  (from the repo root)"""
import json, os, random, math
from PIL import Image, ImageDraw

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'resources', 'assets', 'theseoldbones')

def P(*a):
    p = os.path.join(ROOT, *a); os.makedirs(os.path.dirname(p), exist_ok=True); return p

def clamp(v): return max(0, min(255, int(v)))

def noise(size, base, var, seed):
    r = random.Random(seed)
    im = Image.new('RGBA', (size, size))
    px = im.load()
    for y in range(size):
        for x in range(size):
            v = r.randint(-var, var)
            px[x, y] = tuple(clamp(base[i] + v) for i in range(3)) + (255,)
    return im

def save(im, *path):
    im.save(P('textures', *path))

BONE = (214, 196, 160)
BONE_DARK = (150, 128, 96)
STONE = (128, 122, 112)

# ------------------------------------------------------------------ block textures
# Fossilised bone (32px, used by the voxel chunk and bone items)
im = noise(32, BONE, 14, 1)
d = ImageDraw.Draw(im)
r = random.Random(2)
for i in range(18):
    x, y = r.randint(0, 31), r.randint(0, 31)
    d.point((x, y), fill=BONE_DARK + (255,))
for i in range(4):
    x = r.randint(0, 31); d.line([(x, 0), (x + r.randint(-4, 4), 31)], fill=(190, 170, 135, 255))
save(im, 'block', 'fossilbone.png')

# Overlay on host rock: faint bone fragments, so fossil rock reads as "rock with bones in it"
im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
col = (225, 208, 170, 235); dark = (120, 100, 75, 200)
d.line([(4, 22), (26, 10)], fill=col, width=3)               # long bone
d.ellipse([1, 19, 7, 25], fill=col); d.ellipse([23, 7, 29, 13], fill=col)
for i, x in enumerate([8, 13, 18]):                         # vertebrae
    d.rectangle([x, 26, x + 3, 29], fill=col); d.point((x + 1, 27), fill=dark)
d.arc([14, 0, 30, 14], 200, 330, fill=col, width=2)          # rib
d.line([(6, 22), (25, 11)], fill=dark, width=1)
save(im, 'block', 'fossilrock-overlay.png')

# Geode overlay: a faint ring so you can tell it apart from a plain stone
im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
d.ellipse([5, 5, 26, 26], outline=(255, 255, 255, 40), width=2)
d.ellipse([9, 9, 22, 22], outline=(0, 0, 0, 35), width=1)
for i in range(10):
    a = i / 10 * math.tau; x = 16 + 13 * math.cos(a); y = 16 + 13 * math.sin(a)
    d.point((x, y), fill=(255, 255, 255, 70))
save(im, 'block', 'geode-overlay.png')

# Ancient pot: dark weathered clay with a faded band and cracks
im = noise(32, (118, 82, 58), 12, 5)
d = ImageDraw.Draw(im)
d.rectangle([0, 9, 31, 12], fill=(60, 40, 30, 255))
for x in range(0, 32, 6):
    d.polygon([(x, 12), (x + 3, 9), (x + 6, 12)], fill=(170, 135, 90, 255))
d.rectangle([0, 22, 31, 23], fill=(70, 48, 34, 255))
d.line([(20, 0), (22, 5), (19, 9)], fill=(35, 24, 18, 255))
d.line([(7, 14), (10, 19), (8, 25), (11, 31)], fill=(35, 24, 18, 255))
for i in range(30):
    x, y = r.randint(0, 31), r.randint(0, 31)
    d.point((x, y), fill=(95, 105, 70, 255))  # lichen/soil specks
save(im, 'block', 'ancientpot.png')
# pot rim/inside
save(noise(32, (70, 50, 38), 8, 6), 'block', 'ancientpot-inside.png')

# Pottery decoration overlays (on top of vanilla hardened clay colours)
def band_overlay(name, motif):
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    motif(d)
    save(im, 'block', 'clay', name + '.png')

def meander(d):
    c = (40, 25, 20, 200)
    d.rectangle([0, 4, 31, 5], fill=c); d.rectangle([0, 15, 31, 16], fill=c)
    for x in range(0, 32, 8):
        d.line([(x, 14), (x, 7), (x + 5, 7), (x + 5, 12), (x + 2, 12), (x + 2, 10)], fill=c)
    d.rectangle([0, 24, 31, 25], fill=c)
def waves(d):
    c = (35, 22, 18, 190)
    for y0 in (6, 20):
        pts = [(x, y0 + 2 * math.sin(x / 32 * math.tau * 3)) for x in range(33)]
        d.line(pts, fill=c, width=2)
    for x in range(2, 32, 6): d.ellipse([x, 12, x + 2, 14], fill=c)
def leaves(d):
    c = (30, 22, 16, 200)
    d.line([(0, 3), (31, 3)], fill=c); d.line([(0, 28), (31, 28)], fill=c)
    for x in range(3, 32, 8):
        d.line([(x, 25), (x, 8)], fill=c)
        for y in range(10, 24, 4):
            d.line([(x, y), (x - 3, y - 3)], fill=c); d.line([(x, y), (x + 3, y - 3)], fill=c)
band_overlay('amphora-overlay', meander)
band_overlay('urn-overlay', waves)
band_overlay('vase-overlay', leaves)

# Water surface for the vase
save(noise(32, (60, 90, 110), 10, 9), 'block', 'clay', 'vase-water.png')

# ------------------------------------------------------------------ fossil item textures
def plate(name, draw, base=STONE, seed=0):
    im = noise(32, base, 10, 100 + seed)
    d = ImageDraw.Draw(im)
    draw(d)
    save(im, 'item', 'fossil', name + '.png')

IMP = (230, 214, 178, 255); IMPD = (100, 88, 70, 255)
def ammonite(d):
    pts = []
    for i in range(160):
        a = i / 160 * math.tau * 3.2; rr = 1 + i / 160 * 13
        pts.append((16 + rr * math.cos(a), 16 + rr * math.sin(a)))
    d.line(pts, fill=IMP, width=2)
    for i in range(0, 160, 8): d.line([pts[i], (16 + (pts[i][0] - 16) * 0.8, 16 + (pts[i][1] - 16) * 0.8)], fill=IMPD)
def leaf(d):
    d.polygon([(16, 2), (25, 12), (24, 22), (16, 29), (8, 22), (7, 12)], fill=(160, 150, 120, 255), outline=IMPD)
    d.line([(16, 3), (16, 31)], fill=IMPD)
    for y in range(7, 27, 4): d.line([(16, y + 3), (9, y)], fill=IMPD); d.line([(16, y + 3), (23, y)], fill=IMPD)
def fern(d):
    d.line([(16, 1), (16, 31)], fill=IMPD, width=2)
    for i, y in enumerate(range(3, 30, 3)):
        w = 3 + i
        d.line([(16, y + 2), (16 - w, y)], fill=IMP, width=2); d.line([(16, y + 2), (16 + w, y)], fill=IMP, width=2)
def feather(d):
    d.line([(6, 28), (26, 4)], fill=IMPD, width=1)
    for t in range(4, 20):
        x = 6 + t; y = 28 - t * 1.2
        d.line([(x, y), (x - 6, y - 5)], fill=IMP); d.line([(x, y), (x + 5, y + 4)], fill=IMP)
def trilobite(d):
    d.ellipse([8, 3, 24, 11], fill=IMP, outline=IMPD)
    for y in range(11, 25, 2): d.rectangle([9, y, 23, y + 1], fill=IMP if y % 4 else IMPD)
    d.line([(16, 4), (16, 28)], fill=IMPD)
    d.polygon([(12, 25), (20, 25), (16, 30)], fill=IMP)
def fish(d):
    d.ellipse([5, 11, 22, 21], outline=IMP, width=2)
    d.polygon([(21, 16), (29, 10), (29, 22)], outline=IMP)
    d.line([(6, 16), (21, 16)], fill=IMP)
    for x in range(8, 21, 2): d.line([(x, 12), (x, 20)], fill=IMPD)
    d.point((9, 14), fill=IMPD)
def shell(d):
    d.pieslice([4, 6, 28, 30], 180, 360, fill=IMP, outline=IMPD)
    d.rectangle([12, 18, 20, 24], fill=IMP, outline=IMPD)
    for a in range(190, 360, 18):
        d.line([(16, 18), (16 + 12 * math.cos(math.radians(a)), 18 + 12 * math.sin(math.radians(a)))], fill=IMPD)
def beetle(d):
    d.ellipse([10, 8, 22, 26], fill=(150, 110, 50, 255), outline=IMPD)
    d.ellipse([12, 3, 20, 10], fill=(150, 110, 50, 255), outline=IMPD)
    d.line([(16, 10), (16, 26)], fill=IMPD)
    for y in (12, 17, 22):
        d.line([(10, y), (5, y - 2)], fill=IMPD); d.line([(22, y), (27, y - 2)], fill=IMPD)
for i, (n, f) in enumerate([('ammonite', ammonite), ('leaf', leaf), ('fern', fern), ('feather', feather), ('trilobite', trilobite), ('fish', fish), ('shell', shell), ('beetle', beetle)]):
    plate(n, f, seed=i)
save(noise(32, STONE, 10, 300), 'item', 'fossil', 'stone.png')

# ------------------------------------------------------------------ schematics
def schematic(name, outline):
    im = noise(32, (222, 204, 164), 8, 400 + len(name))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 31, 31], outline=(150, 120, 80, 255))
    ink = (60, 45, 70, 255)
    d.line(outline, fill=ink, width=1)
    d.line([(31 - x, y) for x, y in outline], fill=ink, width=1)
    for y in range(26, 30, 2): d.line([(4, y), (14, y)], fill=(120, 100, 90, 255))
    save(im, 'item', 'schematic-' + name + '.png')
schematic('amphora', [(16, 3), (13, 3), (13, 7), (9, 10), (9, 18), (12, 23), (16, 25)])
schematic('urn', [(16, 4), (11, 4), (11, 6), (7, 9), (7, 19), (10, 22), (12, 23), (16, 23)])
schematic('vase', [(16, 3), (11, 3), (13, 7), (13, 12), (10, 17), (10, 22), (12, 24), (16, 24)])
save(noise(32, (90, 60, 40), 8, 450), 'item', 'schematic-cord.png')

# ------------------------------------------------------------------ ancient crops
CROPS = {
    'frigid':    ((170, 200, 225), (225, 240, 255)),
    'cold':      ((120, 170, 160), (200, 220, 140)),
    'cool':      ((100, 160, 90), (210, 190, 110)),
    'temperate': ((90, 150, 60), (220, 170, 70)),
    'warm':      ((110, 140, 40), (200, 90, 50)),
    'hot':       ((150, 130, 50), (170, 40, 40)),
}
STAGES = 7
for ci, (ctype, (leafc, headc)) in enumerate(CROPS.items()):
    for st in range(1, STAGES + 1):
        rr = random.Random(ci * 100 + st)
        im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        h = int(4 + (st / STAGES) * 26)
        for k in range(5):
            x = 4 + k * 6 + rr.randint(-1, 1)
            top = 31 - h + rr.randint(0, 3)
            d.line([(x, 31), (x + rr.randint(-2, 2), top)], fill=leafc + (255,), width=1)
            if st >= 2:
                d.line([(x, 31 - h // 3), (x - 3, 31 - h // 3 - 3)], fill=leafc + (255,))
                d.line([(x, 31 - h // 2), (x + 3, 31 - h // 2 - 3)], fill=leafc + (255,))
            if st >= STAGES - 1:
                c = headc if st == STAGES else tuple((a + b) // 2 for a, b in zip(headc, leafc))
                d.ellipse([x - 2, top - 1, x + 2, top + 5], fill=c + (255,))
        save(im, 'block', 'crop', ctype, 'normal%d.png' % st)
    # seed bag picture (16px) and grain pile (32px)
    im = noise(16, headc, 14, 500 + ci)
    d = ImageDraw.Draw(im)
    for k in range(10):
        x, y = rr.randint(1, 14), rr.randint(1, 14)
        d.point((x, y), fill=tuple(clamp(c * 0.6) for c in headc) + (255,))
    save(im, 'item', 'ancientseeds-' + ctype + '.png')
    im = noise(32, headc, 22, 600 + ci)
    save(im, 'item', 'ancientgrain-' + ctype + '.png')

# ------------------------------------------------------------------ shapes
def box(name, fr, to, tex, uv=None, rot=None, origin=None, faces=None):
    dims = [to[i] - fr[i] for i in range(3)]
    fd = {}
    for f in ['north', 'east', 'south', 'west', 'up', 'down']:
        if faces is not None and f not in faces: continue
        t = tex if isinstance(tex, str) else tex.get(f, tex.get('*'))
        w, hh = {'north': (dims[0], dims[1]), 'south': (dims[0], dims[1]), 'east': (dims[2], dims[1]), 'west': (dims[2], dims[1]), 'up': (dims[0], dims[2]), 'down': (dims[0], dims[2])}[f]
        u0, v0 = (uv or (0, 0))
        fd[f] = {'texture': t, 'uv': [u0, v0, min(16, u0 + max(0.5, w)), min(16, v0 + max(0.5, hh))]}
    e = {'name': name, 'from': fr, 'to': to, 'faces': fd}
    if rot:
        e['rotationOrigin'] = origin or [(fr[i] + to[i]) / 2 for i in range(3)]
        for k, v in rot.items(): e['rotation' + k.upper()] = v
    return e

def shape(path, textures, elements):
    s = {'textureWidth': 16, 'textureHeight': 16, 'textures': textures, 'elements': elements}
    json.dump(s, open(P('shapes', path + '.json'), 'w'), indent=1)

def ring_layers(profile, tex, y0=0, hollow=True, prefix='l', cx=8, cz=8, layer_h=1.0, uvtex=None):
    """Build a round-ish vessel from a radius profile: each layer is a plus-shaped pair of cuboids."""
    els = []
    y = y0
    for i, rad in enumerate(profile):
        r1 = rad; r2 = max(0.5, rad * 0.72)
        els.append(box('%s%da' % (prefix, i), [cx - r1, y, cz - r2], [cx + r1, y + layer_h, cz + r2], tex, uv=(0, (y % 16))))
        els.append(box('%s%db' % (prefix, i), [cx - r2, y, cz - r1], [cx + r2, y + layer_h, cz + r1], tex, uv=(0, (y % 16))))
        y += layer_h
    return els

# Fossil chunk (only used for the item/GUI; placed chunks render their voxels)
shape('block/fossilchunk', {'rock': 'game:block/stone/rock/limestone1', 'bone': 'theseoldbones:block/fossilbone'}, [
    box('base', [2, 0, 2], [14, 6, 14], '#rock'),
    box('top', [3, 6, 3], [13, 9, 12], '#rock'),
    box('cap', [5, 9, 4], [11, 10, 10], '#rock'),
    box('bone', [6, 5.5, 13.6], [12, 7.5, 14.3], '#bone'),
])
# Geode: rounded stone
shape('block/geode', {'rock': 'game:block/stone/rock/limestone1'}, [
    box('mid', [4, 1, 4], [12, 7, 12], '#rock'),
    box('x', [3, 2, 5], [13, 6, 11], '#rock'),
    box('z', [5, 2, 3], [11, 6, 13], '#rock'),
    box('bot', [5, 0, 5], [11, 1, 11], '#rock'),
    box('top', [5, 7, 5], [11, 8, 11], '#rock'),
])
# Ancient pot: squat jar with a broken rim
shape('block/ancientpot', {'clay': 'theseoldbones:block/ancientpot', 'inside': 'theseoldbones:block/ancientpot-inside'},
      ring_layers([3, 4.5, 5.5, 6, 6, 6, 5.5, 5, 4, 3.5], '#clay') + [
          box('rim1', [4.5, 10, 4.5], [11.5, 11.5, 5.5], '#clay'),
          box('rim2', [4.5, 10, 10.5], [9, 11, 11.5], '#clay'),
          box('rim3', [4.5, 10, 5.5], [5.5, 11, 10.5], '#clay'),
          box('rim4', [10.5, 10, 5.5], [11.5, 12, 10.5], '#clay'),
          box('hole', [5.5, 9.9, 5.5], [10.5, 10.01, 10.5], '#inside', faces=['up']),
      ])

# Fossil items
shape('item/fossil/plate', {'fossil': 'theseoldbones:item/fossil/ammonite', 'stone': 'theseoldbones:item/fossil/stone'}, [
    box('slab', [2, 0, 2], [14, 2, 14], {'*': '#stone', 'up': '#fossil'}, uv=(0, 0)),
    box('chip1', [3, 2, 3], [6, 2.5, 5], '#stone'),
])
# fix the plate's top face to show the whole picture
def fix_up_uv(path):
    s = json.load(open(P('shapes', path + '.json')))
    s['elements'][0]['faces']['up']['uv'] = [0, 0, 16, 16]
    json.dump(s, open(P('shapes', path + '.json'), 'w'), indent=1)
fix_up_uv('item/fossil/plate')

B = '#bone'
bones = {
    'skull': [box('cranium', [4, 0, 5], [12, 6, 12], B), box('snout', [5, 0, 1], [11, 4, 5], B),
              box('jaw', [5, 0, 1], [11, 1.5, 12], B), box('eyeL', [4.5, 3, 6], [5, 5, 8], '#dark'),
              box('eyeR', [11, 3, 6], [11.5, 5, 8], '#dark'),
              box('tooth1', [5.5, -1, 1.5], [6.5, 0, 2.5], B), box('tooth2', [9.5, -1, 1.5], [10.5, 0, 2.5], B)],
    'vertebra': [box('body', [6, 0, 6], [10, 4, 10], B), box('spine', [7.25, 4, 7], [8.75, 9, 9], B),
                 box('wingL', [2.5, 2, 7.25], [6, 3.5, 8.75], B), box('wingR', [10, 2, 7.25], [13.5, 3.5, 8.75], B)],
    'rib': [box('r1', [3, 0, 2], [5, 1.5, 7], B), box('r2', [4, 0, 6.5], [6, 1.5, 11], B, rot={'y': 20}),
            box('r3', [6, 0, 10], [8, 1.5, 14], B, rot={'y': 40})],
    'femur': [box('shaft', [7, 0, 3], [9, 2, 13], B), box('head1', [6, 0, 1], [10, 3, 3.5], B),
              box('head2', [6, 0, 12.5], [10, 3, 15], B), box('knob', [9, 0.5, 1], [11, 2.5, 2.5], B)],
    'tooth': [box('root', [6.5, 0, 6.5], [9.5, 3, 9.5], '#dark'), box('crown', [6.5, 3, 6.5], [9.5, 7, 9.5], B),
              box('tip', [7.25, 7, 7.25], [8.75, 10, 8.75], B), box('point', [7.6, 10, 7.6], [8.4, 11.5, 8.4], B)],
    'claw': [box('base', [6, 0, 4], [10, 3.5, 7], B), box('c2', [6.5, 0.5, 7], [9.5, 3.5, 10], B, rot={'x': -12}, origin=[8, 0.5, 7]),
             box('c3', [7, 0.5, 10], [9, 3, 12.5], B, rot={'x': -28}, origin=[8, 0.5, 10]),
             box('tip', [7.4, 1, 12.5], [8.6, 2.5, 14.5], B, rot={'x': -45}, origin=[8, 1, 12.5])],
}
for n, els in bones.items():
    shape('item/fossil/' + n, {'bone': 'theseoldbones:block/fossilbone', 'dark': 'theseoldbones:item/fossil/stone'}, els)

# Schematic: a rolled-up sheet tied with cord
shape('item/schematic', {'paper': 'theseoldbones:item/schematic-amphora', 'cord': 'theseoldbones:item/schematic-cord'}, [
    box('sheet', [2, 0, 2], [14, 0.5, 14], '#paper'),
    box('roll', [2, 0, 12], [14, 2, 14], '#paper'),
    box('cord', [7.5, 0, 11.8], [8.5, 2.2, 14.2], '#cord'),
])
fix_up_uv('item/schematic')

# ------------------------------------------------------------------ pottery shapes
C = '#ceramic'
amph = [1.5, 2.5, 3.5, 4.5, 5, 5.5, 5.5, 5.5, 5.5, 5, 4.5, 3.5, 2.5, 2, 2, 2.5]
shape('block/clay/amphora', {'ceramic': 'game:block/clay/hardened/earthyorange', 'inside': 'theseoldbones:block/ancientpot-inside'},
      ring_layers(amph, C) + [
          box('handleL1', [2, 9, 7.25], [3, 14, 8.75], C), box('handleL2', [3, 13.5, 7.25], [6, 14.5, 8.75], C),
          box('handleR1', [13, 9, 7.25], [14, 14, 8.75], C), box('handleR2', [10, 13.5, 7.25], [13, 14.5, 8.75], C),
          box('mouth', [6.5, 15.9, 6.5], [9.5, 16.01, 9.5], '#inside', faces=['up']),
      ])
urn = [3, 4.5, 5.5, 6, 6.5, 6.5, 6.5, 6, 5.5, 5, 5.5, 6]
shape('block/clay/urn', {'ceramic': 'game:block/clay/hardened/earthyorange'},
      ring_layers(urn, C) + [
          box('lid', [3.5, 12, 3.5], [12.5, 13, 12.5], C), box('knob', [7, 13, 7], [9, 14.5, 9], C),
      ])
vase = [2.5, 3, 3.5, 3.5, 3.5, 3, 2.5, 2, 2, 2, 2.5, 3]
shape('block/clay/vase-empty', {'ceramic': 'game:block/clay/hardened/earthyorange', 'inside': 'theseoldbones:block/ancientpot-inside'},
      ring_layers(vase, C) + [box('mouth', [6, 11.9, 6], [10, 12.01, 10], '#inside', faces=['up'])])
shape('block/clay/vase-filled', {'ceramic': 'game:block/clay/hardened/earthyorange', 'soil': 'theseoldbones:block/clay/vase-water'},
      ring_layers(vase, C) + [box('water', [6, 11.9, 6], [10, 12.01, 10], '#soil', faces=['up'])])

# ------------------------------------------------------------------ clay forming patterns
def pattern(profile, solid_layers=1, wall=1):
    layers = []
    for i, rad in enumerate(profile):
        rows = []
        for z in range(16):
            row = ''
            for x in range(16):
                dist = math.hypot(x - 7.5, z - 7.5)
                filled = dist <= rad and (i < solid_layers or dist > rad - wall)
                row += '#' if filled else '_'
            rows.append(row)
        layers.append(rows)
    return layers

def recipe(name, profile, out_code, extra_layers=None, solid=1):
    pat = pattern(profile, solid)
    if extra_layers: pat += extra_layers
    r = {
        'ingredient': {'type': 'item', 'code': 'game:clay-*', 'name': 'type', 'allowedVariants': ['blue', 'fire', 'red']},
        'pattern': pat,
        'name': name,
        'output': {'type': 'block', 'code': out_code},
    }
    json.dump(r, open(P('recipes', 'clayforming', name.lower() + '.json'), 'w'), indent=1)

recipe('Amphora', [1.6, 2.6, 3.6, 4.6, 5.1, 5.6, 5.6, 5.6, 5.6, 5.1, 4.6, 3.6, 2.6, 2.1, 2.1, 2.6], 'theseoldbones:amphora-{type}-raw')
lid = pattern([6.6], 1)[0]
knob = pattern([1.1], 1)[0]
recipe('Urn', [3.1, 4.6, 5.6, 6.1, 6.6, 6.6, 6.6, 6.1, 5.6, 5.1, 5.6, 6.1], 'theseoldbones:urn-{type}-raw', extra_layers=[lid, knob])
recipe('Vase', [2.6, 3.1, 3.6, 3.6, 3.6, 3.1, 2.6, 2.1, 2.1, 2.1, 2.6, 3.1], 'theseoldbones:vase-{type}-raw')

print('assets generated in', ROOT)
