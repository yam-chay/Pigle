#!/usr/bin/env python3
"""The wolf's hill (Pigle #170): the wolf's sheet, the land, the tree and tonight's wolfbots on it. Drawn in code, no image generation.

    pip install pillow psd-tools playwright        (and Chrome, for its canvas)
    python3 Tools/Art/wolf_hill.py --gear <the folder of WolfBot/Gear with real files> --out <folder outside the repo>

wolf_hill.js draws; this runs it, dresses the game's own wolfbot (wolfbot_rig.psb) in each kind's gear, and writes PNGs under
<out>/Assets/_Piglings/Art/WolfHill. Where the wolf's parts lie on their sheet is read out of WolfParts.cs, the game's own table.
A new drawing (the robotic tree of #164): the same file name, size and foot, and nothing in the game changes.
"""
import argparse, base64, io, os, re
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


def bots(gear):
    """The rig as it hangs: its own rest pose, its lights nearly out. The canvas is 900, the gear hangs where RobotGear puts it."""
    psd = PSDImage.open(os.path.join(ROOT, 'Art/WolfBot/wolfbot_rig.psb'))
    layers = {l.name: l for l in psd.descendants() if not l.is_group()}
    size = psd.size

    def part(canvas, name, alpha=1.0):
        l = layers[name]
        i = l.topil().convert('RGBA')
        if alpha < 1:
            i.putalpha(i.getchannel('A').point(lambda v: int(v * alpha)))
        canvas.alpha_composite(i, (l.left * 900 // size[0], l.top * 900 // size[1]))

    def hang(canvas, file, x, y, pivot):
        i = Image.open(os.path.join(gear, file + '.png')).convert('RGBA')
        canvas.alpha_composite(i, (round(x - pivot[0] * i.width), round(y - (1 - pivot[1]) * i.height)))

    for kind in ('basic', 'jumper', 'plungers', 'dish'):
        c = Image.new('RGBA', (900, 900))
        for n in ('tail_2', 'tail_1'):
            part(c, n)
        for side, x in (('L', 357), ('R', 543)):
            if kind == 'jumper':
                part(c, f'leg_{side}_upper')
                hang(c, 'gear_spring', x, 690, (0.5, 0.8145))
                hang(c, 'gear_foot', x, 768, (0.5, 0.8077))
            else:
                part(c, f'leg_{side}_lower')
                part(c, f'leg_{side}_upper')
        for side, x in (('L', 248), ('R', 652)):
            part(c, f'arm_{side}_lower')
            part(c, f'arm_{side}_upper')
            if kind == 'plungers':
                hang(c, 'gear_plunger', x, 300, (0.5, 0.0549))
        if kind == 'dish':
            hang(c, 'gear_pole', 450, 320, (0.5, 0.0625))
            hang(c, 'gear_dish', 450, 165, (0.5, 0.2414))
        else:
            part(c, 'antenna')
        for n in ('ear_B', 'body', 'ear_F'):
            part(c, n)
        part(c, 'eye_on', 0.45)
        # 640 × 760 of the canvas; the cable ends at y 128, a little into the antenna or the dish.
        yield kind, c.crop((130, 90, 770, 850)).resize((192, 228), Image.LANCZOS)


def main():
    a = argparse.ArgumentParser()
    a.add_argument('--gear', required=True)
    a.add_argument('--out', required=True)
    a = a.parse_args()
    out = os.path.join(a.out, 'Assets/_Piglings/Art/WolfHill')
    os.makedirs(out, exist_ok=True)

    def save(name, image):
        image.save(os.path.join(out, name + '.png'))
        print(name, image.size, os.path.getsize(os.path.join(out, name + '.png')) // 1024, 'KB')

    picture = lambda url: Image.open(io.BytesIO(base64.b64decode(url.split(',')[1]))).convert('RGBA')
    with sync_playwright() as p:
        b = p.chromium.launch(channel='chrome')
        page = b.new_page()
        page.add_script_tag(path=os.path.join(HERE, 'wolf_hill.js'))
        url, clipped = page.evaluate('([b,k,w,h])=>wolf(b,k,w,h)', [boxes(), 1.5, 1024, 512])
        assert not clipped, f'these parts touch the edge of their box: {clipped}'
        save('wolf_sheet', picture(url))
        for name, call in (('hill_land', 'hill(1.5)'), ('hill_far', 'far(.8)'), ('hill_cloud', 'cloud(1)'), ('hill_tree', 'tree(1.5)'), ('hill_tree_lamp', 'lamp(1.5)')):
            save(name, picture(page.evaluate(call)))
        b.close()
    for kind, image in bots(a.gear):
        save('hill_bot_' + kind, image)


if __name__ == '__main__':
    main()
