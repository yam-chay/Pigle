#!/usr/bin/env python3
"""What the pathfinder and the dodger wear, and the way and the arrow they show (Pigle #173). Drawn in code from the approved sketch, no image generation.

    pip install pycairo pillow
    python3 Tools/Art/smart_gear.py --out <folder outside the repo>

One pixel = one unit of the wolfbot's 900 canvas (300 pixels to a unit of its rig); the way, the X and the ring are in world units at the same 300.
Prints each picture's pivot, for WolfbotKindsTool.
"""
import argparse, math, os
import cairo
from PIL import Image

INK, LINE = '2a2233', 'ffe9a8'
AA = 3


def rgb(h):
    return [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]


def paint(c, fill, line=14):
    c.set_source_rgb(*rgb(fill))
    c.fill_preserve()
    if line:
        c.set_source_rgb(*rgb(INK))
        c.set_line_width(line)
        c.stroke()
    c.new_path()


def stroke(c, colour, width):
    c.set_source_rgb(*rgb(colour))
    c.set_line_width(width)
    c.stroke()


def quad(c, x1, y1, x, y):
    a, b = c.get_current_point()
    c.curve_to(a + 2 / 3 * (x1 - a), b + 2 / 3 * (y1 - b), x + 2 / 3 * (x1 - x), y + 2 / 3 * (y1 - y), x, y)


def rounded(c, x, y, w, h, r):
    c.new_sub_path()
    for cx, cy, a in ((x + w - r, y + r, -90), (x + w - r, y + h - r, 0), (x + r, y + h - r, 90), (x + r, y + r, 180)):
        c.arc(cx, cy, r, math.radians(a), math.radians(a + 90))
    c.close_path()


def lamp(c):     # from its foot on the head (450, 310)
    c.rectangle(-12, -95, 24, 95); paint(c, '5d6675', 12)
    rounded(c, -66, -160, 132, 84, 26); paint(c, 'f2b541')
    c.save(); c.translate(0, -118); c.scale(40, 26); c.arc(0, 0, 1, 0, 7); c.restore(); paint(c, 'fff3c0', 9)


def map_(c):     # its middle on the belly (450, 560)
    c.move_to(-150, -62)
    for x, y in ((-50, -40), (50, -62), (150, -40), (150, 78), (50, 56), (-50, 78), (-150, 56)):
        c.line_to(x, y)
    c.close_path(); paint(c, 'f6e3b4', 13)
    c.set_dash([22, 26]); c.move_to(-112, 40); quad(c, -40, -34, 10, 24); stroke(c, '8a5a34', 13); c.set_dash([])
    c.move_to(62, -24); c.line_to(108, 24); c.move_to(108, -24); c.line_to(62, 24); stroke(c, 'd8402f', 19)


def band(c):     # its middle at (450, 345)
    c.move_to(-166, -15); quad(c, 0, -45, 166, -15); c.line_to(170, 29); quad(c, 0, -1, -170, 29); c.close_path(); paint(c, 'e2533f', 13)


def tails(c):    # flying to the left, from the middle of the band
    for shape in (((-160, 0), (-330, -45), (-300, 7)), ((-160, 5), (-300, 67), (-250, 91))):
        c.move_to(*shape[0])
        for p in shape[1:]:
            c.line_to(*p)
        c.close_path(); paint(c, 'e2533f')
    c.rectangle(-165, -12, 165, 30); paint(c, 'e2533f', 0)


def lean(c):     # the wolfbot is drawn at 0.3, so one world unit is 1000 of these
    for w, col in ((100, INK), (50, LINE)):
        c.move_to(-50, -90); c.line_to(50, 0); c.line_to(-50, 90); stroke(c, col, w)


def star(c):
    for i in range(10):
        r, a = (26 if i % 2 else 60), i * math.pi / 5 - math.pi / 2
        c.line_to(math.cos(a) * r, math.sin(a) * r)
    c.close_path(); paint(c, 'ffd23f', 15)


def dot(c):      # one tile of the line, 0.12 of a world unit
    for w, col in ((25, INK), (13, LINE)):
        c.move_to(18, 0); c.line_to(18, 0.01); stroke(c, col, w)


def cross(c):
    r = 22.5
    for w, col in ((25, INK), (13, LINE)):
        c.move_to(-r, -r); c.line_to(r, r); c.move_to(r, -r); c.line_to(-r, r); stroke(c, col, w)


def ring(c):
    c.set_dash([30, 21 + .56]); c.set_line_cap(cairo.LINE_CAP_BUTT)
    c.arc(0, 0, 90, 0, 2 * math.pi); stroke(c, LINE, 13.5)


# name, width, height, where 0, 0 of the drawing lies from its top left
PICTURES = (('gear_lamp', 148, 184, 74, 174, lamp), ('gear_map', 320, 176, 160, 80 + 8, map_), ('gear_band', 360, 84, 180, 42, band),
            ('gear_tails', 360, 170, 350, 60, tails), ('gear_lean', 220, 300, 110, 150, lean), ('gear_star', 148, 148, 74, 74, star),
            ('gear_way_dot', 36, 28, 0, 14, dot), ('gear_way_cross', 76, 76, 38, 38, cross), ('gear_way_ring', 200, 200, 100, 100, ring))


def main():
    a = argparse.ArgumentParser()
    a.add_argument('--out', required=True)
    out = os.path.join(a.parse_args().out, 'Assets/_Piglings/Art/WolfBot/Gear')
    os.makedirs(out, exist_ok=True)
    for name, w, h, x, y, draw in PICTURES:
        s = cairo.ImageSurface(cairo.FORMAT_ARGB32, w * AA, h * AA)
        c = cairo.Context(s)
        c.scale(AA, AA); c.translate(x, y)
        c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_cap(cairo.LINE_CAP_ROUND)
        draw(c)
        s.flush()
        # Cairo's colours are multiplied by their alpha; shrink them like that, then divide.
        i = Image.frombuffer('RGBa', (w * AA, h * AA), bytes(s.get_data()), 'raw', 'BGRa', 0, 1).resize((w, h), Image.BOX).convert('RGBA')
        edge = i.getchannel('A')
        if name != 'gear_way_dot':
            assert not any(edge.crop(b).getbbox() for b in ((0, 0, w, 1), (0, h - 1, w, h), (0, 0, 1, h), (w - 1, 0, w, h))), name + ' touches its edge'
        i.save(os.path.join(out, name + '.png'))
        print(f'{name} {w}x{h} pivot {x / w:.4f}, {1 - y / h:.4f}')


if __name__ == '__main__':
    main()
