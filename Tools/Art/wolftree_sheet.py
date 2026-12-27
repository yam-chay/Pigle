"""Draws the wolf's tree's one sheet (#164): Assets/_Piglings/Art/WolfTree/wolftree_sheet.png, and Scripts/Presentation/WolfTreeSheet.cs, which knows where
each piece is in it.
Everything is drawn by the approved sketch's own code (sea-alive-studio, projects/pigle/trees-07/src: kit, tree, robot, game), so the look is the sketch's.
  python3 Tools/Art/wolftree_sheet.py --sketch <trees-07/src> --out <the project's root, or an art round's folder> [--code <the project's root>]
Needs Pillow and Playwright's Chromium."""
import argparse, base64, io, json, pathlib
from PIL import Image
from playwright.sync_api import sync_playwright

here = pathlib.Path(__file__).parent
ap = argparse.ArgumentParser(); ap.add_argument('--sketch', required=True); ap.add_argument('--out', required=True); ap.add_argument('--code')
a = ap.parse_args(); src = pathlib.Path(a.sketch); WIDE = 2048; GAP = 10      # the gap keeps neighbours apart in the small mip levels

art = json.loads((src / 'assets/art.json').read_text())
for k in ('hand', 'hand_shut'): art['img'][k] = 'data:image/webp;base64,' + base64.b64encode((src / f'assets/{k}.webp').read_bytes()).decode()
tree = json.loads((src.parent / 'tree.json').read_text())
js = f'const ART={json.dumps(art)},TREE={json.dumps(tree)};\n' + '\n'.join((src / f'{f}.js').read_text() for f in ('rig', 'kit', 'icons', 'tree', 'demo', 'robot', 'game')).replace('const disc =', 'let disc =') + '\n' + (here / 'wolftree_sheet.js').read_text()
import re
PAGE = re.sub(r'<(script|style).*?</\1>', '', (src / 'page.html').read_text(), flags=re.S)
with sync_playwright() as p:
    b = p.chromium.launch(); pg = b.new_page(); errors = []; pg.on('pageerror', lambda e: errors.append(str(e)))
    pg.set_content(PAGE + '<script>' + js.replace('</script', '<\\/script') + '</script>')
    pg.wait_for_function('window.DONE', timeout=60000); pieces = pg.evaluate('window.DONE'); b.close()
assert not errors, errors

# Each piece goes where it lies lowest on what is already packed, the biggest first.
looks = [(n, per, Image.open(io.BytesIO(base64.b64decode(u.split(',')[1]))).convert('RGBA')) for n, per, u in pieces]
# Only what is drawn stays; mid = from the point it was drawn round to the middle of what stays, in units.
mid, cut = {}, []
for n, per, im in looks:
    l, t, r, b = im.getbbox(); r = l + -(-(r - l) // 4) * 4; b = t + -(-(b - t) // 4) * 4
    mid[n] = ((l + r - im.width) / 2 / per, (t + b - im.height) / 2 / per); cut.append((n, per, im.crop((l, t, r, b))))
looks = cut
def pack(key):
    top, at = [GAP] * WIDE, {}
    for n, per, im in sorted(looks, key=key):
        w, h = im.width + GAP, im.height + GAP
        y, x = min((max(top[x:x + w]), x) for x in range(GAP, WIDE - w + 1, 4))
        at[n] = (x, y); top[x:x + w] = [y + h] * w
    return max(top), at
used, at = min((pack(k) for k in (lambda q: (-q[2].height, -q[2].width), lambda q: (-q[2].width, -q[2].height), lambda q: -q[2].width * q[2].height, lambda q: -max(q[2].size))), key=lambda r: r[0])
high = 256
while high < used: high *= 2
sheet = Image.new('RGBA', (WIDE, high))
for n, per, im in looks: sheet.paste(im, at[n])
out = pathlib.Path(a.out) / 'Assets/_Piglings/Art/WolfTree'; out.mkdir(parents=True, exist_ok=True); sheet.save(out / 'wolftree_sheet.png')
rows = '\n'.join(f'            {at[n][0]}f, {at[n][1]}f, {im.width}f, {im.height}f, {per:g}f, {mid[n][0]:.2f}f, {mid[n][1]:.2f}f,   // {n}' for n, per, im in looks)
code = f'''namespace Piglings.Presentation
{{
    /// <summary>A piece of the wolf's tree's sheet.</summary>
    public enum TowerPiece {{ {', '.join(n for n, _, _ in looks)} }}

    /// <summary>
    /// Where each piece is in wolftree_sheet.png (#164). Written by Tools/Art/wolftree_sheet.py together with the picture, never by hand. Pixels from the top
    /// left, how many pixels one unit of the sketch is, and from the point it stands on or hangs from to its middle (units). Engine-free.
    /// </summary>
    public static class WolfTreeSheet
    {{
        public const int Wide = {WIDE}, High = {high};

        // x, y, width, height, pixels a unit, its middle from its point
        private static readonly float[] Rects =
        {{
{rows}
        }};

        public static int Count => Rects.Length / 7;
        public static (float x, float y, float wide, float high) RectOf(TowerPiece piece)
        {{
            int i = (int)piece * 7;
            return (Rects[i], Rects[i + 1], Rects[i + 2], Rects[i + 3]);
        }}
        /// <summary>A piece's own size, in the stage's units.</summary>
        public static float WideOf(TowerPiece piece) => Rects[(int)piece * 7 + 2] / Rects[(int)piece * 7 + 4];
        public static float HighOf(TowerPiece piece) => Rects[(int)piece * 7 + 3] / Rects[(int)piece * 7 + 4];
        /// <summary>From the point it is put by to its middle (units).</summary>
        public static float MiddleX(TowerPiece piece) => Rects[(int)piece * 7 + 5];
        public static float MiddleY(TowerPiece piece) => Rects[(int)piece * 7 + 6];
    }}
}}
'''
if a.code: (pathlib.Path(a.code) / 'Assets/_Piglings/Scripts/Presentation/WolfTreeSheet.cs').write_text(code)
print(f'{len(looks)} pieces, {used} used, {WIDE}x{high}, {(out / "wolftree_sheet.png").stat().st_size // 1024} KB')
