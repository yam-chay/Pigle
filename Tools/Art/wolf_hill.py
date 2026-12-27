#!/usr/bin/env python3
"""The wolf's hill (Pigle #170): the wolf's sheet, the land, the tree and tonight's wolfbots on it. Drawn in code, no image generation.

    pip install pillow psd-tools playwright        (and Chrome, for its canvas)
    python3 Tools/Art/wolf_hill.py --gear <the folder of WolfBot/Gear with real files> --out <folder outside the repo>

wolf_hill.js draws; this runs it, dresses the game's own wolfbot (wolfbot_rig.psb) in each kind's gear, and writes PNGs under
<out>/Assets/_Piglings/Art/WolfHill. Where the wolf's parts lie on their sheet is read out of WolfParts.cs, the game's own table.
A new drawing: the same file name, size and foot, and nothing in the game changes.
"""
import argparse, base64, io, math, os, re
from PIL import Image
from playwright.sync_api import sync_playwright
from psd_tools import PSDImage

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..', 'Assets', '_Piglings')


def boxes():
    s = open(os.path.join(ROOT, 'Scripts/Presentation/WolfParts.cs'), encoding='utf-8').read()
    names = re.search(r'enum WolfPart \{([^}]*)\}', s)[1].replace(' ', '').split(',')
    rows = [[float(v.strip().rstrip('f')) for v in m.split(',')] for m in re.findall(r'new Box\(([^)]*)\),', s)]
    assert len(names) == len(rows), (len(names), len(rows))
    return dict(zip(names, rows))


TREE = (('hill_tree', 'tree(1.5)'), ('hill_tree_arm', 'arm(1.5)'), ('hill_tree_gear', 'gear(1.5)'), ('hill_tree_lamp', 'lamp(1.5)'))
KINDS = ('basic', 'jumper', 'plungers', 'dish', 'pathfinder', 'dodger')   # the rows of hill_walkers, in WolfbotWalk.RowOf's order
# A joint and how far it swings in a step (radians), from the approved sketch: the tail, the legs, the arms.
SWING = {'tail': (450, 606, .18), 'leg_L': (378, 618, .14), 'leg_R': (522, 618, .14), 'arm_L': (312, 450, .17), 'arm_R': (588, 450, .17)}
# The walkers' cell and where the feet stand in it: WolfbotWalk's numbers, in the canvas's units.
CELL, FEET = (700, 840), 800


def bots(gear):
    """The rig as it hangs on the tree: its own rest pose, its lights nearly out."""
    draw = rig(gear)
    for kind in KINDS:
        # 640 × 760 of the canvas; the cable ends at y 128, a little into the antenna or the dish.
        yield kind, draw(kind, 0, 0.45).crop((130, 90, 770, 850)).resize((192, 228), Image.LANCZOS)


def walkers(gear, k=.3):
    """hill_walkers: a row for each kind, three steps in it. Every row stands on the same line."""
    draw = rig(gear)
    w, h = round(CELL[0] * k), round(CELL[1] * k)
    sheet = Image.new('RGBA', (w * 3, h * len(KINDS)))
    for row, kind in enumerate(KINDS):
        feet = draw(kind, 0, 1).getchannel('A').point(lambda v: 255 * (v > 128)).getbbox()[3]
        for step in range(3):
            c, top = draw(kind, step - 1, 0.85), feet - FEET
            box = c.getbbox()
            assert box[0] > 100 and box[2] < 800 and box[1] > top and box[3] < top + CELL[1], (kind, step, box, top)
            sheet.paste(c.crop((100, top, 100 + CELL[0], top + CELL[1])).resize((w, h), Image.LANCZOS), (step * w, row * h))
    return sheet


def rig(gear):
    """Draws a kind on its 900 canvas, the gear where RobotGear puts it. swing: -1, 0 or 1; eyes: how lit."""
    psd = PSDImage.open(os.path.join(ROOT, 'Art/WolfBot/wolfbot_rig.psb'))
    layers = {l.name: l for l in psd.descendants() if not l.is_group()}
    size = psd.size

    def turned(canvas, joint, swing, paint):
        x, y, far = SWING[joint]
        i = Image.new('RGBA', canvas.size)
        paint(i)
        if swing:
            i = i.rotate(-math.degrees(swing * far), Image.BICUBIC, center=(x, y))
        canvas.alpha_composite(i)

    def part(canvas, name, alpha=1.0):
        l = layers[name]
        i = l.topil().convert('RGBA')
        if alpha < 1:
            i.putalpha(i.getchannel('A').point(lambda v: int(v * alpha)))
        canvas.alpha_composite(i, (l.left * 900 // size[0], l.top * 900 // size[1]))

    def hang(canvas, file, x, y, pivot):
        i = Image.open(os.path.join(gear, file + '.png')).convert('RGBA')
        canvas.alpha_composite(i, (round(x - pivot[0] * i.width), round(y - (1 - pivot[1]) * i.height)))

    def legs(c, kind, side, x):
        if kind != 'jumper':
            part(c, f'leg_{side}_lower')
        part(c, f'leg_{side}_upper')
        if kind == 'jumper':
            hang(c, 'gear_spring', x, 690, (0.5, 0.8145))
            hang(c, 'gear_foot', x, 768, (0.5, 0.8077))

    def arms(c, kind, side, x):
        part(c, f'arm_{side}_lower')
        part(c, f'arm_{side}_upper')
        if kind == 'plungers':
            hang(c, 'gear_plunger', x, 300, (0.5, 0.0549))

    def draw(kind, swing, eyes):
        c = Image.new('RGBA', (900, 900))
        turned(c, 'tail', swing, lambda i: (part(i, 'tail_2'), part(i, 'tail_1')))
        for side, x in (('L', 357), ('R', 543)):
            turned(c, 'leg_' + side, swing, lambda i: legs(i, kind, side, x))
        for side, x in (('L', 248), ('R', 652)):
            turned(c, 'arm_' + side, swing, lambda i: arms(i, kind, side, x))
        if kind == 'dish':
            hang(c, 'gear_pole', 450, 320, (0.5, 0.0625))
            hang(c, 'gear_dish', 450, 165, (0.5, 0.2414))
        elif kind == 'pathfinder':
            hang(c, 'gear_lamp', 450, 310, (0.5, 0.0543))
        else:
            part(c, 'antenna')
        if kind == 'dodger':
            hang(c, 'gear_tails', 450, 345, (0.9722, 0.6471))
        for n in ('ear_B', 'body', 'ear_F'):
            part(c, n)
        part(c, 'eye_on', eyes)
        if kind == 'pathfinder':
            hang(c, 'gear_map', 450, 560, (0.5, 0.5))
        if kind == 'dodger':
            hang(c, 'gear_band', 450, 345, (0.5, 0.5))
        return c

    return draw


def main():
    a = argparse.ArgumentParser()
    a.add_argument('--gear')
    a.add_argument('--out', required=True)
    a.add_argument('--walkers', action='store_true', help='only the wolfbots: hill_walkers.png and hill_bot_*.png (needs no Chrome)')
    a.add_argument('--tree', action='store_true', help='only the robotic tree: hill_tree*.png (needs no gear)')
    a = a.parse_args()
    out = os.path.join(a.out, 'Assets/_Piglings/Art/WolfHill')
    os.makedirs(out, exist_ok=True)

    def save(name, image):
        image.save(os.path.join(out, name + '.png'))
        print(name, image.size, os.path.getsize(os.path.join(out, name + '.png')) // 1024, 'KB')

    if not a.tree:
        save('hill_walkers', walkers(a.gear))
        for kind, image in bots(a.gear):
            save('hill_bot_' + kind, image)
    if a.walkers:
        return
    picture = lambda url: Image.open(io.BytesIO(base64.b64decode(url.split(',')[1]))).convert('RGBA')
    with sync_playwright() as p:
        b = p.chromium.launch(channel='chrome')
        page = b.new_page()
        page.add_script_tag(path=os.path.join(HERE, 'wolf_hill.js'))
        if a.tree:
            for name, call in TREE:
                save(name, picture(page.evaluate(call)))
            return
        url, clipped = page.evaluate('([b,k,w,h])=>wolf(b,k,w,h)', [boxes(), 1.5, 1024, 512])
        assert not clipped, f'these parts touch the edge of their box: {clipped}'
        save('wolf_sheet', picture(url))
        for name, call in (('hill_land', 'hill(1.5)'), ('hill_far', 'far(.8)'), ('hill_cloud', 'cloud(1)'), *TREE):
            save(name, picture(page.evaluate(call)))
        b.close()


if __name__ == '__main__':
    main()
