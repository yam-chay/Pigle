#!/usr/bin/env python3
"""Art polish 01 (Pigle #128): edits the EXISTING art with fixed, repeatable rules. No image generation.

    pip install pillow numpy scipy psd-tools
    python3 Tools/Art/polish_art.py --art Assets/_Piglings/Art --out <folder outside the repo>

Reads the original art, writes the changed files under <out>/Assets/_Piglings/Art/... and a copy of each original under
<out>/originals/... Every output keeps its file name, pixel size, pivot and (for the .psb) layer names, order and
rectangles, so Unity's import settings, rig and references hold. Run it on the ORIGINAL art, never on its own output.

What it does, by step of the issue:
  1. shadow   barn_top, peg_shelf get the wall shadow of their fixed parts; barn_perch, barn_perch_sign had a faint one,
              now as strong as the rest. (Pegs, robots and stones get theirs in code: WallShadows.cs.)
  2. outline  the robot's grey rim becomes the game's dark line, drawn INSIDE each part's own shape: the outline of the
              sprite doesn't move, so the skinned meshes, the ball and the collider are untouched.
  3. walls    straw, wood and brick keep their drawing at half the contrast; stripes and zigzag stay as they are.
  4. stones   level 2 and 3 leave the wolf's cold colours: moss green and plum.
  5. repairs  one per wall: rope round the straw's post, nailed plank in the wood, new bricks in the brick, two boards on the
              red one. Each wall also gets a second file, <name>_b.png, with the repair on the other side, for stacked floors.
              It comes with a .meta (a new id, everything else as the first one's), so it uses the same relief map.
"""
import argparse
import math
import pathlib
import shutil
import uuid

import numpy as np
from PIL import Image, ImageDraw, ImageOps
from scipy import ndimage as ndi

DARK = (41, 33, 47)         # the one dark of the whole game
CREAM, SAND = (240, 232, 220), (215, 200, 177)

# ---- the values to tune ------------------------------------------------------------------------------------------
SHADOW_ALPHA = 0.70         # Unity blends in linear light: this looks a bit over 40% darker. Same as Wall Shadow Alpha
ROOF_SHADOW = (18, 48)      # px (400 px = 1 unit): right, down
RING_SHADOW = (16, 28)
SHELF_SHADOW = (12, 26)
ROBOT_LINE = 11             # px of the 900 px rig = 0.011 units on screen, the stone's own line
WALL_DETAIL = 0.5          # share of the texture's contrast that stays (1 = the original)
STONE_HUES = {"stone_lv2": (96 / 360, 0.80, 1.0), "stone_lv3": (328 / 360, 0.95, 1.08)}   # hue, x saturation, x value
# ------------------------------------------------------------------------------------------------------------------


def load(path):
    return Image.open(path).convert("RGBA")


def over(top, bottom):
    out = bottom.copy()
    out.alpha_composite(top)
    return out


def shift(mask, dx, dy):
    out = np.zeros_like(mask)
    h, w = mask.shape
    out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = mask[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
    return out


# 1 ---- shadows ----
def linear_mix(rgb, mask):
    """Darkens rgb by SHADOW_ALPHA x mask the way Unity will darken the wall under the shadow sprites (linear light)."""
    lin = (rgb / 255.0) ** 2.2 * (1 - SHADOW_ALPHA * mask[..., None])
    return lin ** (1 / 2.2) * 255.0


def barn_top(im):
    a = np.asarray(im).astype(float)
    r, g, b, al = (a[..., i] for i in range(4))
    red = ((al > 200) & (r > 130) & (g < 90)).astype(float)
    cream = ((al > 200) & (g > 170)).astype(float)
    ring = cream.copy()   # the ring around the hole: the cream near it, everything else is the roof and the posts
    yy, xx = np.mgrid[:a.shape[0], :a.shape[1]]
    hole = (r < 60) & (g < 50) & (al > 200)
    cy, cx = ndi.center_of_mass(hole)
    near = np.hypot(xx - cx, yy - cy) < 0.72 * 400
    disc = (np.hypot(xx - cx, yy - cy) < np.hypot(xx - cx, yy - cy)[near & (cream > 0)].max()).astype(float)
    base = np.nonzero(cream[:, a.shape[1] // 2])[0].max() - 90   # above the bottom beam: no shadow under beams (floor light)
    roof = ring * ~near * (yy < base)
    mask = np.maximum(shift(roof, *ROOF_SHADOW), shift(disc, *RING_SHADOW)) * red
    mask = np.clip(ndi.gaussian_filter(mask, 1.2), 0, 1) * red
    out = a.copy()
    out[..., :3] = linear_mix(a[..., :3], mask)
    return Image.fromarray(out.round().astype("uint8"))


def under(im, dx, dy):
    """A shadow under a sprite with transparent margins (the shelf). It never grows the picture."""
    al = np.asarray(im)[..., 3] / 255.0
    sh = np.clip(ndi.gaussian_filter(shift(al, dx, dy), 1.0), 0, 1)
    layer = np.zeros((*al.shape, 4), "uint8")
    layer[..., 3] = (sh * SHADOW_ALPHA * 255).round()
    return over(im, Image.fromarray(layer))


def stronger_shadow(im):
    """The perch and the sign were drawn with a black shadow at alpha 40: the same shape, as strong as the new ones."""
    a = np.asarray(im).copy()
    soft = (a[..., :3].max(-1) < 12) & (a[..., 3] > 0) & (a[..., 3] <= 40)
    a[..., 3] = np.where(soft, (a[..., 3] / 40 * SHADOW_ALPHA * 255).round(), a[..., 3])
    return Image.fromarray(a.astype("uint8"))


# 2 ---- the robot's line ----
LINED = {"tail_1", "tail_2", "leg_L_lower", "leg_L_upper", "leg_R_lower", "leg_R_upper", "arm_L_lower", "arm_L_upper",
         "arm_R_lower", "arm_R_upper", "ear_B", "ear_F", "body", "antenna"}
OPEN_AT_BODY = {"ear_F", "ear_B", "antenna"}   # their foot sits on the head: no line across it


def robot(path, out):
    from psd_tools import PSDImage
    psd = PSDImage.open(path)
    layers = {l.name: l for l in psd.descendants()}
    centre, radius = (450, 484), 174   # the ball (wolfbot_parts.json)
    yy, xx = np.mgrid[:psd.height, :psd.width]
    head = np.clip(radius - 2 - np.hypot(xx - centre[0], yy - centre[1]), 0, 1)
    for name, layer in layers.items():
        if name not in LINED:
            continue
        a = np.asarray(layer.topil().convert("RGBA")).astype(float)
        solid = np.pad(a[..., 3], 1) > 127
        line = ROBOT_LINE if name == "body" else ROBOT_LINE - 1
        dist = ndi.distance_transform_edt(solid)[1:-1, 1:-1]
        ink = np.clip(line - dist + 1.0, 0, 1)
        if name == "antenna":   # the red lamp and its glow stay as they are; only the thin rod gets darker
            ink *= (np.abs(a[..., 0] - a[..., 1]) < 40) & (dist < 5)
        if name in OPEN_AT_BODY:
            ink *= 1 - head[layer.top:layer.bottom, layer.left:layer.right]
        # The old grey rim goes too, wherever it is, or it would show as a second line.
        rim = (np.abs(a[..., :3] - (92, 101, 116)).max(-1) < 10) & (dist < line + 6)
        ink = np.maximum(ink, rim if name != "ear_B" else 0)
        ink = (ink * (a[..., 2] - a[..., 0] < 70))[..., None]   # the joints' light rings stay whole
        rgb = a[..., :3] * (1 - ink) + np.array(DARK) * ink
        for i in range(3):
            info = layer._record.channel_info[i + 1]
            assert int(info.id) == i, "unexpected channel order"
            channel = layer._channels[i + 1]
            channel.set_data(rgb[..., i].round().astype("uint8").tobytes(), layer.width, layer.height, psd.depth, psd._record.header.version)
            info.length = len(channel.data) + 2
    psd.save(out)
    done = PSDImage.open(out)   # what must not change
    for old, new in zip(PSDImage.open(path).descendants(), done.descendants()):
        assert old.name == new.name and old.bbox == new.bbox and old.visible == new.visible
        assert np.array_equal(np.asarray(old.topil())[..., 3], np.asarray(new.topil())[..., 3]), old.name


# 3 ---- quieter walls ----


def wall_box(a):
    """Where the texture is: between the cream posts, above the cream beam."""
    cream = (np.abs(a[..., :3] - CREAM).max(-1) < 14) | (np.abs(a[..., :3] - SAND).max(-1) < 14)
    row, col = cream[40], cream[:, a.shape[1] // 2]
    mid = a.shape[1] // 2
    left = np.nonzero(row[:mid])[0].max() + 1
    right = mid + np.nonzero(row[mid:])[0].min()
    return left, 0, right, np.nonzero(col)[0].min()


def quiet(im, plain):
    """Every stripe-and-zigzag cell of the plain wall is one flat colour: pull the texture towards that cell's average."""
    a = np.asarray(im).astype(float)
    x0, y0, x1, y1 = wall_box(np.asarray(plain).astype(float))
    w = a[y0:y1, x0:x1, :3]
    p = np.asarray(plain).astype(int)[y0:y1, x0:x1, :3]
    tones = [np.array(t) for t in ((203, 62, 70), (184, 53, 61), (188, 48, 56), (170, 40, 50))]
    cell = np.argmin([np.abs(p - t).sum(-1) for t in tones], axis=0)
    flat = np.zeros_like(w)
    for i in range(len(tones)):
        flat[cell == i] = np.median(w[cell == i], axis=0)
    a[y0:y1, x0:x1, :3] = flat + (w - flat) * WALL_DETAIL
    return Image.fromarray(a.round().astype("uint8"))


# 4 ---- stones ----
def recolour(im, hue, sat, val):
    import colorsys
    a = np.asarray(im).copy()
    flat, index = np.unique(a[..., :3].reshape(-1, 3), axis=0, return_inverse=True)
    new = flat.copy()
    for i, (r, g, b) in enumerate(flat / 255.0):
        h, s, v = colorsys.rgb_to_hsv(r, g, b)
        if 0.45 < h < 0.80 and s > 0.05 and v > 0.25:   # the cold ones; the dark line, whites and gold specks stay
            new[i] = [round(c * 255) for c in colorsys.hsv_to_rgb(hue, min(1, s * sat), min(1, v * val))]
    a[..., :3] = new[index.reshape(-1)].reshape(a.shape[0], a.shape[1], 3)
    return Image.fromarray(a)


# 5 ---- repairs (all in a slice's top right corner: clear of the pegs, which sit at x 0, +-1.1 on that row) ----
def draw(size, paint, k=4):
    im = Image.new("RGBA", (size[0] * k, size[1] * k))
    paint(ImageDraw.Draw(im), k)
    return im.resize(size, Image.LANCZOS)


LEFT = False   # drawing for the mirrored file: its shadows must still fall to the right once it is turned back


def shaded(layer, dx=6, dy=9):
    dx = -dx if LEFT else dx
    al = np.asarray(layer)[..., 3] / 255.0
    sh = np.zeros((*al.shape, 4), "uint8")
    sh[..., 3] = (ndi.gaussian_filter(shift(al, dx, dy), 1.0) * SHADOW_ALPHA * 0.75 * 255).round()
    return over(layer, Image.fromarray(sh))


def put(im, layer, x, y):
    big = Image.new("RGBA", im.size)
    big.paste(layer, (int(x), int(y)))
    al = im.getchannel("A")
    out = over(big, im)
    out.putalpha(al)
    return out


def nail(d, k, x, y, r=6):
    d.ellipse([(x - r) * k, (y - r) * k, (x + r) * k, (y + r) * k], fill=DARK)


def plank(w, h, light, shade, angle):
    """A short board with a lighter top edge, a facet of shade and two nails at each end, like the perch."""
    def paint(d, k):
        d.rectangle([0, 0, w * k, h * k], fill=light)
        d.polygon([(w * 0.35 * k, h * k), (w * 0.62 * k, 0), (w * k, 0), (w * k, h * k)], fill=shade)
        for x in (16, w - 16):
            nail(d, k, x, h * 0.3, 5)
            nail(d, k, x, h * 0.72, 5)
    board = draw((w, h), paint)
    return board.rotate(angle, Image.BICUBIC, expand=True)


def margin(layer, m=24):
    out = Image.new("RGBA", (layer.width + 2 * m, layer.height + 2 * m))
    out.paste(layer, (m, m))
    return out


def repair_wood(im, box):
    # A crack, and a paler new board nailed across it.
    def crack(d, k):
        d.line([(x * k, y * k) for x, y in ((30, 0), (22, 60), (40, 110), (26, 170), (38, 240))], fill=(92, 53, 32), width=7 * k, joint="curve")
    im = put(im, draw((60, 240), crack), box[2] - 150, 46)
    return put(im, shaded(margin(plank(196, 50, (214, 160, 104), (190, 134, 82), 17))), box[2] - 246, 92)


def repair_red(im, box):
    def split(d, k):
        d.line([(x * k, y * k) for x, y in ((20, 0), (30, 70), (14, 130), (28, 200))], fill=(112, 24, 34), width=7 * k, joint="curve")
    im = put(im, draw((50, 200), split), box[2] - 142, 60)
    im = put(im, shaded(margin(plank(176, 44, CREAM, SAND, -14))), box[2] - 232, 70)
    return put(im, shaded(margin(plank(168, 44, CREAM, SAND, 9))), box[2] - 226, 166)


def repair_brick(im, box):
    # Two bricks that fell out and were replaced, from another batch, on the wall's own grid and in its own mortar.
    a = np.asarray(im).astype(int)
    x0, y0, x1, y1 = box
    wall = a[y0:y1, x0:x1, :3].sum(-1)
    rows = wall[:, 40:-40].mean(1)
    joints = [y for y in range(2, len(rows) - 2) if rows[y] == rows[max(0, y - 12):y + 13].min()]
    joints = [y for i, y in enumerate(joints) if i == 0 or y - joints[i - 1] > 20]
    top = [y for y in joints if y > 90][0]
    step = int(round(np.median(np.diff(joints))))
    mortar = tuple(int(v) for v in np.median(a[y0 + top + 1, x1 - 230:x1 - 30, :3], axis=0))
    def bricks(d, k):
        for x, y, w, c in ((8, 8, 122, (221, 132, 88)), (72, 8 + step, 122, (196, 106, 68))):
            d.rectangle([(x - 7) * k, (y - 5) * k, (x + w + 7) * k, (y + step - 5) * k], fill=mortar)
            d.rectangle([x * k, y * k, (x + w) * k, (y + step - 11) * k], fill=c)
            d.rectangle([x * k, y * k, (x + w) * k, (y + 7) * k], fill=tuple(min(255, v + 22) for v in c))
    return put(im, draw((210, 2 * step + 10), bricks), x1 - 236, y0 + top + 2)


def repair_straw(im, box):
    # A rope tied round the post, holding the straw to it: two turns, a knot, two loose ends.
    post = 2080 - box[2]   # its width in this file (the play area's edge is at 2080)
    w, h, turn = post + 96, 132, 78   # turn: how far the rope reaches over the straw, to the knot
    rope, dark = (232, 208, 160), (150, 112, 62)
    def paint(d, k):
        for y in (36, 60):
            d.rounded_rectangle([(96 - turn) * k, (y - 10) * k, (w + 20) * k, (y + 10) * k], 10 * k, fill=rope)
            for x in range(96 - turn + 8, w + 10, 17):
                d.line([(x * k, (y + 10) * k), ((x + 13) * k, (y - 10) * k)], fill=dark, width=4 * k)
        cx = 96 - turn + 14
        for ex, ey in ((cx - 12, 120), (cx + 32, 110)):
            d.line([(cx * k, 52 * k), (ex * k, ey * k)], fill=dark, width=17 * k)
            d.line([(cx * k, 52 * k), (ex * k, ey * k)], fill=rope, width=11 * k)
        d.ellipse([(cx - 25) * k, 23 * k, (cx + 25) * k, 73 * k], fill=dark)
        d.ellipse([(cx - 20) * k, 28 * k, (cx + 20) * k, 68 * k], fill=rope)
        d.arc([(cx - 14) * k, 32 * k, (cx + 22) * k, 72 * k], 170, 300, fill=dark, width=5 * k)
    return put(im, shaded(draw((w, h), paint), 4, 9), box[2] - 96, 90)


def other_side(repair, im, box):
    global LEFT
    LEFT = True
    turned = ImageOps.mirror(im)
    done = ImageOps.mirror(repair(turned, (im.width - box[2], box[1], im.width - box[0], box[3])))
    LEFT = False
    return done


# ---- all of it ----
def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--art", required=True, type=pathlib.Path, help="the game's Art folder (real files, not LFS pointers)")
    ap.add_argument("--out", required=True, type=pathlib.Path)
    args = ap.parse_args()
    target = args.out / "Assets/_Piglings/Art"

    def job(rel, change):
        src = args.art / rel
        if src.stat().st_size < 1024:
            raise SystemExit(f"{src} is a Git LFS pointer: run `git lfs pull` first")
        for folder in (target, args.out / "originals/Assets/_Piglings/Art"):
            (folder / rel).parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(src, args.out / "originals/Assets/_Piglings/Art" / rel)
        old = load(src)
        new = change(old)
        assert new.size == old.size, rel
        new.save(target / rel)
        print("wrote", rel)

    slices = "Barn/Slices/"
    plain = load(args.art / (slices + "barn_slice.png"))
    box = wall_box(np.asarray(plain).astype(float))
    job(slices + "barn_top.png", barn_top)
    job("Pegs/peg_shelf.png", lambda im: under(im, *SHELF_SHADOW))
    job("Barn/barn_perch.png", stronger_shadow)
    job("Barn/barn_perch_sign.png", stronger_shadow)
    for name, repair in (("", repair_red), ("_wood", repair_wood), ("_brick", repair_brick), ("_straw", repair_straw)):
        rel = f"{slices}barn_slice{name}.png"
        base = lambda im, n=name: quiet(im, plain) if n else im
        job(rel, lambda im: repair(base(im), box))
        second = rel.replace(".png", "_b.png")
        other_side(repair, base(load(args.art / rel)), box).save(target / second)
        meta = (args.art / (rel + ".meta")).read_text()
        guid = uuid.uuid5(uuid.NAMESPACE_URL, "piglings/" + second).hex   # the same id on every run
        old = meta.split("guid: ", 1)[1].split("\n", 1)[0]
        (target / (second + ".meta")).write_text(meta.replace("guid: " + old, "guid: " + guid, 1))
        print("wrote", second, "and its .meta")
    for name, hue in STONE_HUES.items():
        job(f"Props/Weapons/Stone/{name}.png", lambda im, h=hue: recolour(im, *h))

    rig = "WolfBot/wolfbot_rig.psb"
    for folder in (target, args.out / "originals/Assets/_Piglings/Art"):
        (folder / rig).parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(args.art / rig, args.out / "originals/Assets/_Piglings/Art" / rig)
    robot(args.art / rig, target / rig)
    print("wrote", rig)


if __name__ == "__main__":
    main()
