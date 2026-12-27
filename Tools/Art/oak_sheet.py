"""Draws the oak's one sheet (#164): Assets/_Piglings/Art/Oak/oak_sheet.png, and Scripts/Presentation/OakSheet.cs, which knows where each piece is in it.
Everything is drawn by the approved sketch's own code (sea-alive-studio, projects/pigle/trees-07/src: kit, icons, tree, demo), so the look is the sketch's.
  python3 Tools/Art/oak_sheet.py --sketch <trees-07/src> --out <the project's root, or an art round's folder> [--code <the project's root>]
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
js = f'const ART={json.dumps(art)},TREE={json.dumps(tree)};\n' + '\n'.join((src / f'{f}.js').read_text() for f in ('rig', 'kit', 'icons', 'tree')) + '\n' + (here / 'oak_sheet.js').read_text()
with sync_playwright() as p:
    b = p.chromium.launch(); pg = b.new_page(); errors = []; pg.on('pageerror', lambda e: errors.append(str(e)))
    pg.set_content('<canvas id="game"></canvas><script>' + js.replace('</script', '<\\/script') + '</script>')
    pg.wait_for_function('window.DONE', timeout=60000); pieces = pg.evaluate('window.DONE'); b.close()
assert not errors, errors

# Each piece goes where it lies lowest on what is already packed, the biggest first.
looks = [(n, per, Image.open(io.BytesIO(base64.b64decode(u.split(',')[1]))).convert('RGBA')) for n, per, u in pieces]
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
out = pathlib.Path(a.out) / 'Assets/_Piglings/Art/Oak'; out.mkdir(parents=True, exist_ok=True); sheet.save(out / 'oak_sheet.png')
rows = '\n'.join(f'            {at[n][0]}f, {at[n][1]}f, {im.width}f, {im.height}f, {per:g}f,   // {n}' for n, per, im in looks)
code = f'''namespace Piglings.Presentation
{{
    /// <summary>A piece of the oak's sheet.</summary>
    public enum OakPiece {{ {', '.join(n for n, _, _ in looks)} }}

    /// <summary>
    /// Where each piece is in oak_sheet.png (#164). Written by Tools/Art/oak_sheet.py together with the picture, never by hand. Pixels from the top
    /// left, and how many pixels one unit of the oak's stage (OakStage) is. Engine-free.
    /// </summary>
    public static class OakSheet
    {{
        public const int Wide = {WIDE}, High = {high};

        // x, y, width, height, pixels a unit
        private static readonly float[] Rects =
        {{
{rows}
        }};

        public static int Count => Rects.Length / 5;
        public static (float x, float y, float wide, float high) RectOf(OakPiece piece)
        {{
            int i = (int)piece * 5;
            return (Rects[i], Rects[i + 1], Rects[i + 2], Rects[i + 3]);
        }}
        /// <summary>A piece's own size, in the stage's units.</summary>
        public static float WideOf(OakPiece piece) => Rects[(int)piece * 5 + 2] / Rects[(int)piece * 5 + 4];
        public static float HighOf(OakPiece piece) => Rects[(int)piece * 5 + 3] / Rects[(int)piece * 5 + 4];
    }}
}}
'''
if a.code: (pathlib.Path(a.code) / 'Assets/_Piglings/Scripts/Presentation/OakSheet.cs').write_text(code)
print(f'{len(looks)} pieces, {used} used, {WIDE}x{high}, {(out / "oak_sheet.png").stat().st_size // 1024} KB')
