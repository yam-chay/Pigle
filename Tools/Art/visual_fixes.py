#!/usr/bin/env python3
"""Round 16 (Pigle #183): the sun at 512 px, and the jumper's springs and the dish, bigger and in one flat colour each. Drawn in code.

    pip install pillow pycairo numpy
    python3 Tools/Art/visual_fixes.py --out <folder outside the repo>

The sun is the same drawing as the kit's 80 px icon_sun: --like <the real icon_sun.png> says how far this one, made as small, is from it.
The gear is on the wolfbot's canvas (300 px to a unit of the rig); each picture's pivot is printed, for WolfbotKindsTool. Then run
wolf_hill.py --walkers --heads with the new gear, so the hill and the heads wear it too.
"""
import argparse, math, os
import cairo
from PIL import Image

INK, YELLOW, ORANGE = '2a2233', 'ffc93c', 'f0813a'
BIGGER = 1.35                       # than round 6's
SPRING = round(78 * BIGGER)         # RobotGear.SpringPixels: 105


def rgb(h):
    return [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]


def picture(w, h, x, y, draw, s=4):
    """s: drawn this many times as big, then made smaller."""
    surface = cairo.ImageSurface(cairo.FORMAT_ARGB32, w * s, h * s)
    c = cairo.Context(surface)
    c.scale(s, s)
    c.translate(x, y)
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    draw(c)
    # Made smaller with its alpha multiplied in, so no dark edge comes into the colour.
    im = Image.frombuffer('RGBa', (w * s, h * s), bytes(surface.get_data()), 'raw', 'BGRa', 0, 1)
    return im.resize((w, h), Image.BOX).convert('RGBA')


def fill(c, colour, line=0):
    c.set_source_rgb(*rgb(colour))
    c.fill_preserve() if line else c.fill()
    if line:
        c.set_source_rgb(*rgb(INK))
        c.set_line_width(line)
        c.stroke()


# On the kit's 80 px canvas, from the middle: eight rays, a dark ring, a pale disc. Measured from the 80 px picture.
TIP, FOOT_AT, FOOT_HALF, RING, RING_WIDE = 36.0, 22.0, 13.0, 22.0, 5.0


def sun(c, tip=TIP, at=FOOT_AT, half=FOOT_HALF, ring=RING, wide=RING_WIDE):
    for i in range(8):
        c.save()
        c.rotate(i * math.pi / 4)
        c.move_to(0, -tip)
        c.line_to(half, -at)
        c.line_to(half, 0)
        c.line_to(-half, 0)
        c.line_to(-half, -at)
        c.close_path()
        fill(c, 'ffd86b')
        c.restore()
    c.arc(0, 0, ring, 0, 7)
    fill(c, 'ffe9a0')
    c.arc(0, 0, ring, 0, 7)
    c.set_source_rgb(*rgb('29212f'))
    c.set_line_width(wide)
    c.stroke()


def spring(c):
    k = BIGGER
    for wide, colour in ((36 * k, INK), (17 * k, YELLOW)):
        for i in range(5):          # fewer, thicker turns: at 15 px the old seven closed up
            c.line_to((34 if i % 2 else -34) * k, i * SPRING / 4)
        c.set_source_rgb(*rgb(colour))
        c.set_line_width(wide)
        c.stroke()


def foot(c):
    k, r = BIGGER, 14 * BIGGER
    w, h = 48 * k, 32 * k
    for x, y, a in ((w - r, r, -90), (w - r, h - r, 0), (-w + r, h - r, 90), (-w + r, r, 180)):
        c.arc(x, y, r, math.radians(a), math.radians(a + 90))
    c.close_path()
    fill(c, YELLOW, 15)


def dish(c):
    k = BIGGER
    c.scale(k, k)
    c.move_to(-146, -72)
    c.curve_to(-49, 57, 49, 57, 146, -72)
    c.close_path()
    fill(c, ORANGE, 15)
    c.save(); c.translate(0, -68); c.scale(146, 30); c.arc(0, 0, 1, 0, 7); c.restore()
    fill(c, ORANGE, 15)
    c.rectangle(-8, -122, 16, 56)
    fill(c, ORANGE, 11)
    c.arc(0, -128, 25, 0, 7)
    fill(c, ORANGE, 13)


def main():
    a = argparse.ArgumentParser()
    a.add_argument('--out', required=True)
    a.add_argument('--like')
    a = a.parse_args()
    art = os.path.join(a.out, 'Assets/_Piglings/Art')
    ui, gear = os.path.join(art, 'UI'), os.path.join(art, 'WolfBot/Gear')
    for folder in (ui, gear):
        os.makedirs(folder, exist_ok=True)
    big = picture(512, 512, 256, 256, lambda c: (c.scale(6.4, 6.4), sun(c)), 2)
    big.save(os.path.join(ui, 'icon_sun_512.png'))
    if a.like:
        import numpy as np
        old = np.asarray(Image.open(a.like).convert('RGBA').convert('RGBa')).astype(int)
        new = np.asarray(picture(80, 80, 40, 40, sun, 8).convert('RGBa')).astype(int)
        off = abs(old - new).max(axis=2)
        print(f'icon_sun: mean {off.mean():.2f} of 255, {100 * (off > 40).mean():.1f}% of the pixels more than 40 away')
    # Every side a multiple of 4, so they compress. (w, h, pivot x, pivot y from the top)
    for name, w, h, x, y, draw in (('gear_spring', 156, 164, 78, 30, spring), ('gear_foot', 156, 68, 78, 12, foot), ('gear_dish', 436, 284, 218, 220, dish)):
        im = picture(w, h, x, y, draw)
        box = im.getbbox()
        assert box[0] > 0 and box[1] > 0 and box[2] < w and box[3] < h, (name, box)
        im.save(os.path.join(gear, name + '.png'))
        print(name, (w, h), f'pivot {x / w:.4f}, {1 - y / h:.4f}', box)


if __name__ == '__main__':
    main()
