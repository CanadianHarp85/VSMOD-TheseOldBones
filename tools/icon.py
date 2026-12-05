"""Draws resources/modicon.png (original art)."""
import os, random, math
from PIL import Image, ImageDraw
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'resources', 'modicon.png')
S = 128
r = random.Random(3)
im = Image.new('RGBA', (S, S))
px = im.load()
for y in range(S):
    for x in range(S):
        v = r.randint(-12, 12) + (y // 16 % 2) * 6
        px[x, y] = (122 + v, 112 + v, 98 + v, 255)
d = ImageDraw.Draw(im)
for y in (30, 62, 96): d.line([(0, y), (S, y + r.randint(-4, 4))], fill=(95, 86, 74, 255), width=2)
bone = (232, 216, 180, 255); dark = (60, 48, 38, 255)
# skull
d.ellipse([30, 22, 98, 82], fill=bone)
d.rectangle([44, 70, 84, 96], fill=bone)
d.ellipse([42, 40, 60, 60], fill=dark); d.ellipse([68, 40, 86, 60], fill=dark)
d.polygon([(64, 62), (58, 74), (70, 74)], fill=dark)
for x in range(48, 82, 7): d.rectangle([x, 84, x + 4, 96], fill=dark)
# ammonite in corner
pts = []
for i in range(120):
    a = i / 120 * math.tau * 2.6; rr = 1 + i / 120 * 17
    pts.append((104 + rr * math.cos(a), 108 + rr * math.sin(a)))
d.line(pts, fill=bone, width=3)
# vertebrae
for i, x in enumerate(range(8, 34, 9)): d.rectangle([x, 104, x + 6, 116], fill=bone)
im.save(out)
print('icon', out)
