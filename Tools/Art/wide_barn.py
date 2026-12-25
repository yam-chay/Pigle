#!/usr/bin/env python3
"""Wide barn (Pigle #129): the barn's walls, roof and door floor, one, two and three hold columns wider. No image generation.

    pip install pillow numpy scipy psd-tools
    python3 Tools/Art/wide_barn.py --art Assets/_Piglings/Art --out <folder outside the repo>

Reads the ORIGINAL art (real files, not LFS pointers), applies the same polish as polish_art.py, and writes new files under
<out>/Assets/_Piglings/Art/... with a .meta for each. It changes no existing file. Safe to run again: same files, same ids.

How it gets wider without stretching:
  - Stripes and zigzag are drawn again from their own rule (stripes every 160 px, zigzag every 880), so they go on past the
    old edge in step. The texture on top (planks, bricks, straw) goes on with a copy of itself, cut where it fits best.
  - The posts and the beams move out. The repair is drawn once, in the corner, as on the narrow wall.
  - The roof: its steep ends move out as they are, and only its shallow middle gets longer (same rule as BarnWidth.Roof, which
    moves the roof's collider). The round window, the doors and the chimney keep their size.
  - The relief (normal) maps are made with the rule of NightLightingTools.GenerateMaps, from the wide art.
Walls and roof are saved at 200 px a unit (the narrow ones are 400): the wide barn is only ever seen from further away, and
it takes a quarter of the memory. The door floor stays at 400: the camera comes close to it.
"""
import argparse
import pathlib
import re
import uuid

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

import polish_art as polish

COLUMN = 440            # px (400 px = 1 unit): one hold column, 1.1 units
WIDTHS = (1, 2, 3)      # extra columns
CX, X0, X1 = 1200, 384, 2016      # the narrow art: its middle, and the wall between the posts
KNEE = 540              # px from the middle: past it the roof moves out, inside it it gets longer (BarnWidth.RoofKnee, 1.35)
CREAM, SAND = (240, 232, 220), (215, 200, 177)
TOP_CREAM, TOP_SAND = (242, 234, 220), (214, 200, 178)       # the roof's and the door floor's own, a little different
WALL = ((203, 62, 70), (184, 53, 61), (188, 48, 56), (170, 40, 50))        # light, dark; the same under the zigzag
TOP_WALL = ((204, 62, 69), (184, 53, 62), (188, 49, 56), (169, 40, 49))


def cells(w, h, g, peak, foot):
    """Which of the four tones every pixel of a wall has (0..3), and the same 4x finer for smooth edges."""
    k = 4
    x = (np.arange(w * k) + 0.5) / k - g      # in the narrow art's own px
    y = (np.arange(h * k) + 0.5) / k
    dark = np.floor((x - 480) / 160) % 2 == 0
    dist = np.abs((x - CX + 440) % 880 - 440)
    under = y[:, None] > peak + (foot - peak) * dist[None] / 440
    return dark[None] + 2 * under


def paint(cell, tones):
    k = 4
    a = np.array(tones, float)[cell]
    h, w = a.shape[0] // k, a.shape[1] // k
    return a.reshape(h, k, w, k, 3).mean((1, 3))


def rgba(rgb, alpha=255):
    out = np.zeros((*rgb.shape[:2], 4))
    out[..., :3], out[..., 3] = rgb, alpha
    return out


def image(a):
    return Image.fromarray(np.clip(a, 0, 255).round().astype("uint8"))


# ---- a wall ----
def wide_wall(src, g):
    """The narrow wall (no repair yet) 2g px wider. src: 2400 x 640."""
    w, foot = 2400 + 2 * g, 568
    fine = cells(w, foot, g, 0, foot)
    out = np.zeros((640, w, 4))
    middle = fine[1::4, 1::4]
    old = cells(2400, foot, 0, 0, foot)[1::4, 1::4]
    s = src[:foot, :, :3].astype(float)
    flats = [np.median(s[:, X0:X1][old[:, X0:X1] == i], axis=0) for i in range(4)]
    flat_old = np.array(flats)[old]
    detail = s - flat_old
    if np.abs(detail[:, X0 + 8:X1 - 8]).mean() < 1.5:
        detail[:] = 0                         # the plain wall has no texture: only the pattern's own soft edges
    # A copied texture must not bring its old zigzag edge along.
    edge = np.zeros_like(old, bool)
    edge[:, 1:] |= old[:, 1:] != old[:, :-1]
    edge[1:] |= old[1:] != old[:-1]
    slanted = ndi.binary_dilation(edge & (ndi.uniform_filter1d(edge.astype(float), 9, axis=0) < 0.99), iterations=2)
    near = ndi.distance_transform_edt(slanted, return_distances=False, return_indices=True)
    clean = detail[near[0], near[1]]

    wall = paint(fine, flats)
    wall[:, X0 + g:X1 + g] += detail[:, X0:X1] if detail.any() else 0
    if detail.any():
        wall[:, X0 + g:X1 + g] = s[:, X0:X1]
        flat_new = paint(fine, flats)
        for cut, side in ((1920, 1), (480, -1)):   # from the last whole stripe outwards
            shift = best_shift(clean, cut, side)
            xs = np.arange(cut, X1 + 2 * g) if side > 0 else np.arange(X0 - 2 * g, cut)
            xs = xs[(xs + g >= X0) & (xs + g < w - X0)]
            from_x = xs - side * shift
            # one copy is long enough up to three columns; a longer wall would take the copy again
            while (from_x > X1 - 1).any() or (from_x < X0).any():
                from_x = np.where((from_x > X1 - 1) | (from_x < X0), from_x - side * shift, from_x)
            wall[:, xs + g] = flat_new[:, xs + g] + clean[:, from_x]
    out[:foot] = rgba(wall)
    left, right = X0 - 64, w - X0
    out[:, left:left + 48, :3], out[:, left + 48:left + 64, :3] = CREAM, SAND
    out[:, right + 16:right + 64, :3], out[:, right:right + 16, :3] = CREAM, SAND
    out[foot:620, left + 48:right + 16, :3] = CREAM
    out[620:640, left:right + 64, :3] = SAND
    out[..., 3] = 0
    out[:, left:right + 64, 3] = 255
    return out


def best_shift(detail, cut, side):
    """How far away the texture looks most like itself around the cut. Whole pairs of stripes first (planks sit on them)."""
    span = 70
    here = detail[:, cut - span:cut + span]
    def miss(s):
        a = cut - side * s
        return np.abs(detail[:, a - span:a + span] - here).mean()
    pairs = [640, 960, 1280]
    best = min(range(700, 1330), key=miss)
    return best if miss(best) < 0.6 * min(map(miss, pairs)) else min(pairs, key=miss)


# ---- the door floor ----
def wide_bottom(src, closed, g):
    w, h, foot = 2400 + 2 * g, 1200, 1120
    out = rgba(np.zeros((h, w, 3)), 0)
    out[:foot, X0:w - X0, :3] = paint(cells(w, foot, g, 0, foot), TOP_WALL)[:, X0:w - X0]
    out[:foot, X0:w - X0, 3] = 255
    for x, tone in ((320, TOP_CREAM), (368, TOP_SAND), (w - 384, TOP_SAND), (w - 368, TOP_CREAM)):
        n = 48 if tone is TOP_CREAM else 16
        out[:foot, x:x + n] = (*tone, 255)
    # The stones under it repeat every 416 px: the closed picture has them whole.
    xs = np.arange(264, w - 264) - g
    out[foot:, 264:w - 264] = closed[foot:, 330 + (xs - 330) % 1664]
    keep = slice(500, 1900)      # the doors and the wall around them
    out[:, keep.start + g:keep.stop + g] = src[:, keep]
    return out


# ---- the roof ----
def wide_top(src, g):
    w, h, foot = 2400 + 2 * g, 1360, 1288
    s = src.astype(float)
    r, gr, b, al = (s[..., i] for i in range(4))
    yy, xx = np.mgrid[:h, :2400]
    brown = (al > 0) & (yy < 420) & (xx > 1540) & (xx < 1775) & (gr < 110) & (r < 160)
    hole = (r < 60) & (gr < 50) & (al > 200)
    cy, cx = ndi.center_of_mass(hole)
    ring = np.hypot(xx - cx, yy - cy) < 202
    # Each column's roof board: from its first light pixel down to the wall (or to the post, whose top it covers).
    pale = (al > 0) & (gr > 120) & ~ring & (yy < 960)
    board = np.zeros((h, 2400), bool)
    for x in range(2400):
        on = np.nonzero(pale[:, x])[0]
        if not len(on):
            continue
        gap = np.nonzero(np.diff(on) > 3)[0]
        end = on[gap[0]] if len(gap) else on[-1]
        board[on[0]:end + 1, x] = True
    for x in (*range(318, 386), *range(2014, 2082)):   # over the posts: as deep as just inside them, on the same slope
        side = 1 if x < CX else -1
        ref = 390 if side > 0 else 2009
        top, deep = np.nonzero(board[:, x])[0].min(), np.nonzero(board[:, ref])[0]
        board[:, x] = False
        board[top:top + deep.max() - deep.min() + 1, x] = True

    layer = np.where(board[..., None], s, 0)
    new = np.arange(w) - g - CX + 0.0                 # px from the middle, in the wide picture
    inner = np.abs(new) < KNEE + g
    old = np.where(inner, new * KNEE / (KNEE + g), new - np.sign(new) * g) + CX
    lo = np.clip(np.floor(old).astype(int), 0, 2398)
    t = (old - lo)[None, :, None]
    t[:, (old < 0) | (old > 2399)] = 0
    pre = layer.copy()
    pre[..., :3] *= pre[..., 3:] / 255
    roof = pre[:, lo] * (1 - t) + pre[:, lo + 1] * t
    roof[..., :3] = np.where(roof[..., 3:] > 0, roof[..., :3] * 255 / np.maximum(roof[..., 3:], 1), 0)

    out = rgba(np.zeros((h, w, 3)), 0)
    # the chimney, with its foot carried on down behind the board
    chimney = np.where(brown[..., None], s, 0)
    for x in np.nonzero(brown.any(0))[0]:
        last = np.nonzero(brown[:, x])[0].max() - 3
        if last < 150:      # only the cap reaches this far out
            continue
        chimney[last:last + 260, x] = chimney[last, x]
    at = 1656 + g + round(g * (1656 - CX) / KNEE) - 1656
    x_from = np.arange(1540, 1775)
    out[:, x_from + at] = chimney[:, x_from]
    # the wall under the board
    wall = rgba(paint(cells(w, h, g, 162, 1358), TOP_WALL))
    solid = roof[..., 3] > 127
    has = solid.any(0)
    under = np.where(has, h - 1 - np.argmax(solid[::-1], 0), h)
    rows = np.arange(h)[:, None]
    show = (rows > under[None] - 3) & (rows < foot)
    show[:, :X0] = show[:, w - X0:] = False
    out[show] = wall[show]
    # posts and the beam
    for x, tone in ((320, TOP_CREAM), (368, TOP_SAND), (w - 384, TOP_SAND), (w - 368, TOP_CREAM)):
        n = 48 if tone is TOP_CREAM else 16
        for c in range(x, x + n):
            out[(under[c] - 3 if has[c] else 860):, c] = (*tone, 255)
    out[foot:1340, 368:w - 368] = (*TOP_CREAM, 255)
    out[1340:, 320:w - 320] = (*TOP_SAND, 255)
    out = np.asarray(polish.over(image(roof), image(out))).astype(float)
    x_from = np.arange(int(cx) - 204, int(cx) + 205)
    keep = np.hypot(xx - cx, yy - cy)[:, x_from]
    a = np.clip(199.5 - keep, 0, 1)[..., None]
    out[:, x_from + g] = out[:, x_from + g] * (1 - a) + s[:, x_from] * a
    return out


# ---- the relief maps: NightLightingTools.GenerateMaps (scale 0.4, bevel 10, tones 1) ----
def relief(im, bevel=10.0, tones=1.0):
    scale = 0.4
    size = [(max(4, round(v * scale)) + 3) // 4 * 4 for v in im.size]
    a = np.asarray(im.resize(size, Image.BILINEAR)).astype(float)[::-1] / 255
    inside = a[..., 3] > 0.5
    lum = np.where(inside, a[..., :3] @ (0.299, 0.587, 0.114), 0.5)
    def blur(v, n):
        for _ in range(n):
            for ax in (1, 0):
                v = ndi.convolve1d(v, [0.25, 0.5, 0.25], axis=ax, mode="nearest")
        return v
    dist = ndi.distance_transform_cdt(np.pad(inside, 1), metric="chessboard")[1:-1, 1:-1]
    dist = np.minimum(dist * 1.0, ndi.distance_transform_edt(np.pad(inside, 1))[1:-1, 1:-1])
    t = np.clip(dist / bevel, 0, 1)
    height = blur(bevel * 0.7 * np.sqrt(1 - (1 - t) ** 2) + tones * 16 * blur(lum, 2), 1)
    p = np.pad(height, 1, mode="edge")
    dx, dy = (p[1:-1, 2:] - p[1:-1, :-2]) / 2, (p[2:, 1:-1] - p[:-2, 1:-1]) / 2
    n = np.hypot(dx, dy)
    f = np.where(n > 2.2, 2.2 / np.maximum(n, 1e-6), 1)
    v = np.stack([-dx * f, -dy * f, np.ones_like(dx)], -1)
    v /= np.linalg.norm(v, axis=-1, keepdims=True)
    return image((v[::-1] * 0.5 + 0.5) * 255)


# ---- files ----
def guid(rel):
    return uuid.uuid5(uuid.NAMESPACE_URL, "piglings/" + rel).hex


def meta(text, rel, ppu=None, relief_of=None, bottom_pivot=False):
    """The narrow file's import settings, for the new one."""
    text = re.sub(r"^guid: \w+", "guid: " + guid(rel), text, count=1, flags=re.M)
    text = re.sub(r"  internalIDToNameTable:\n(?:  - first:\n.*\n.*\n)+", "  internalIDToNameTable: []\n", text)
    text = re.sub(r"maxTextureSize: \d+", "maxTextureSize: 4096", text)
    text = re.sub(r"  spriteMode: 2", "  spriteMode: 1", text)
    text = re.sub(r"    sprites:\n(?:    - serializedVersion.*\n(?:      .*\n)+)+", "    sprites: []\n", text)
    text = re.sub(r"    nameFileIdTable:\n(?:      .*\n)+", "    nameFileIdTable: {}\n", text)
    if ppu:
        text = re.sub(r"spritePixelsToUnits: \d+", f"spritePixelsToUnits: {ppu}", text)
    if relief_of:
        text = re.sub(r"(secondaryTextures:\n    - texture: \{fileID: 2800000, guid: )\w+", r"\g<1>" + guid(relief_of), text)
    return text


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--art", required=True, type=pathlib.Path)
    ap.add_argument("--out", required=True, type=pathlib.Path)
    ap.add_argument("--check", action="store_true", help="make the narrow barn with the same rules and compare it with the art")
    args = ap.parse_args()
    target = args.out / "Assets/_Piglings/Art"
    slices, normals = "Barn/Slices/", "Lighting/Normals/"

    def read(rel):
        if (args.art / rel).stat().st_size < 1024:
            raise SystemExit(f"{args.art / rel} is a Git LFS pointer: run `git lfs pull` first")
        return polish.load(args.art / rel)

    def save(im, rel, like, ppu, relief_rel=None):
        (target / rel).parent.mkdir(parents=True, exist_ok=True)
        im.save(target / rel, optimize=False)
        (target / (rel + ".meta")).write_text(meta((args.art / (like + ".meta")).read_text(), rel, ppu, relief_rel), newline="\n")
        print("wrote", rel, im.size)

    def tight(im, half=True):
        """No empty sides (a wide texture is expensive), a size that compresses (a multiple of 4), the middle stays the middle."""
        x0, _, x1, _ = im.getbbox()
        reach = max(im.width / 2 - x0, x1 - im.width / 2)
        reach = int(-(-(reach + 4) // 8) * 8)
        im = im.crop((im.width // 2 - reach, 0, im.width // 2 + reach, im.height))
        return im.convert("RGBa").resize((im.width // 2, im.height // 2), Image.BOX).convert("RGBA") if half else im

    plain = read(slices + "barn_slice.png")
    repairs = (("", polish.repair_red), ("_wood", polish.repair_wood), ("_brick", polish.repair_brick), ("_straw", polish.repair_straw))
    top = np.asarray(read(slices + "barn_top.png"))
    doors = {n: np.asarray(read(f"{slices}barn_bottom_{n}.png")) for n in ("closed", "open")}

    if args.check:
        for name, new, old in [("wall" + n, wide_wall(np.asarray(read(f"{slices}barn_slice{n}.png")), 0), read(f"{slices}barn_slice{n}.png")) for n, _ in repairs] \
                + [("roof", wide_top(top, 0), Image.fromarray(top))] + [("doors " + n, wide_bottom(a, doors["closed"], 0), Image.fromarray(a)) for n, a in doors.items()]:
            d = np.abs(new - np.asarray(old).astype(float))
            d[..., :3] *= (np.asarray(old)[..., 3:] > 0)
            print(f"check {name}: mean difference {d.mean():.2f}, pixels off by more than 24: {(d.max(-1) > 24).mean():.2%}")
        return

    for k in WIDTHS:
        g = k * COLUMN // 2
        wide_plain = image(wide_wall(np.asarray(plain), g))
        box = (X0, 0, 2400 + 2 * g - X0, 568)
        for name, repair in repairs:
            rel = f"{slices}barn_slice{name}.png"
            raw = image(wide_wall(np.asarray(read(rel)), g))
            base = polish.quiet(raw, wide_plain) if name else raw
            relief_rel = f"{normals}barn_slice{name}_w{k}_n.png"
            save(tight(repair(base, box)), f"{slices}barn_slice{name}_w{k}.png", rel, 200, relief_rel)
            save(tight(polish.other_side(repair, base, box)), f"{slices}barn_slice{name}_b_w{k}.png", rel, 200, relief_rel)
            save(relief(tight(raw, False)), relief_rel, f"{normals}barn_slice{name}_n.png", None)
        raw = image(wide_top(top, g))
        relief_rel = f"{normals}barn_top_w{k}_n.png"
        save(tight(polish.barn_top(raw)), f"{slices}barn_top_w{k}.png", slices + "barn_top.png", 200, relief_rel)
        save(relief(tight(raw, False)), relief_rel, normals + "barn_top_n.png", None)
        for n, a in doors.items():
            save(tight(image(wide_bottom(a, doors["closed"], g)), False), f"{slices}barn_bottom_{n}_w{k}.png", f"{slices}barn_bottom_{n}.png", 400)


if __name__ == "__main__":
    main()
