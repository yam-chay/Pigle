"""The little wooden tag and the TIPS sign (#162), drawn from the approved sketch (sea-alive-studio, tooltips-01).
   python3 Tools/Art/tips.py <out>   writes <out>/Assets/_Piglings/Art/UI/Tips/*.png. Needs Pillow. The files stay outside git."""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(sys.argv[1], 'Assets/_Piglings/Art/UI/Tips')
INK, ROPE, GOLD = (42, 34, 51), (199, 154, 98), (255, 212, 94)
S, A = 4, 4      # pixels for one of the sketch's, and drawn this much bigger


class Sheet:
    def __init__(self, w, h):
        self.w, self.h, self.k = w, h, S * A
        self.im = Image.new('RGBA', (w * self.k, h * self.k), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)

    def p(self, *v): return [x * self.k for x in v]
    def plate(self, x, y, w, h, r, fill): self.d.rounded_rectangle(self.p(x, y, x + w, y + h), r * self.k, fill=fill)
    def disc(self, x, y, r, fill): self.d.ellipse(self.p(x - r, y - r, x + r, y + r), fill=fill)

    def line(self, pts, w, fill):
        self.d.line(self.p(*[c for q in pts for c in q]), fill=fill, width=round(w * self.k), joint='curve')
        for x, y in (pts[0], pts[-1]): self.disc(x, y, w / 2, fill)

    def save(self, name):
        # Shrunk with the alpha multiplied in, and the ink's colour under what is empty: no pale edge when it is made small.
        small = self.im.convert('RGBa').resize((self.w * S, self.h * S), Image.LANCZOS).convert('RGBA')
        a = small.getchannel('A')
        base = Image.new('RGB', small.size, INK)
        base.paste(small.convert('RGB'), mask=a.point(lambda v: 255 if v else 0))
        base.putalpha(a)
        base.save(os.path.join(OUT, name + '.png'))


def grain(sheet, x, y, w, h, colour, width, lines, wave):
    """The wood's lines on their own sheet, so they stay inside the board."""
    over = Sheet(sheet.w, sheet.h)
    for i in range(1, lines + 1):
        at = y + h * i / (lines + 1)
        over.line([(x + w * t / 24, at + 3 * math.cos(t / 24 * math.pi * 2 + i * wave) - 1) for t in range(25)], width, colour)
    mask = Sheet(sheet.w, sheet.h); mask.plate(x, y, w, h, 7, (0, 0, 0, 255))
    clear = Image.new('RGBA', over.im.size, (0, 0, 0, 0))
    sheet.im.alpha_composite(Image.composite(over.im, clear, mask.im.getchannel('A')))
    sheet.d = ImageDraw.Draw(sheet.im)


os.makedirs(OUT, exist_ok=True)

# The tag: 64 x 48, its borders 12 on every side (48 pixels). The middle is stretched, so its lines run along it.
t = Sheet(64, 48)
t.plate(0, 0, 64, 48, 9.5, INK + (255,))
t.plate(3.4, 3.4, 57.2, 41.2, 6.8, (111, 64, 35, 255))
lit = Sheet(64, 48); lit.plate(3.4, 3.4, 57.2, 41.2, 6.8, (168, 106, 60, 255)); lit.d.rectangle(lit.p(0, 6.4, 64, 48), fill=(0, 0, 0, 0))
t.im.alpha_composite(lit.im); t.d = ImageDraw.Draw(t.im)
grain(t, 3.4, 3.4, 57.2, 41.2, (48, 24, 14, 74), 1.3, 3, 2.1)
t.save('tip_tag')

# A bit of rope, upright, stretched to the length it needs: only its edges and one light strand, so stretching doesn't show.
t = Sheet(7, 20)
t.d.rectangle(t.p(0, 0, 7, 20), fill=INK + (255,)); t.d.rectangle(t.p(1.7, 0, 5.3, 20), fill=ROPE + (255,)); t.d.rectangle(t.p(2.4, 0, 3.4, 20), fill=(226, 188, 134, 255))
t.save('tip_cord')
t = Sheet(14, 20)
t.d.rectangle(t.p(0, 0, 14, 20), fill=INK + (255,)); t.d.rectangle(t.p(3, 0, 11, 20), fill=(183, 122, 72, 255)); t.d.rectangle(t.p(3, 0, 5.2, 20), fill=(208, 150, 98, 255))
t.save('tip_post')
t = Sheet(12, 12); t.disc(6, 6, 5.8, INK + (255,)); t.disc(6, 6, 3.4, GOLD + (255,)); t.disc(5, 5, 1.1, (255, 240, 190, 255)); t.save('tip_pin')

# The sign: 90 x 66 with the board 86 x 62 in it.
for name, face, light, line in (('tips_on', (255, 212, 94), (255, 230, 150), (200, 140, 40, 120)), ('tips_off', (125, 106, 92), (150, 130, 114), (60, 46, 40, 110))):
    t = Sheet(90, 66)
    t.plate(2, 2, 86, 62, 11, INK + (255,))
    t.plate(6, 6, 78, 54, 7.5, light + (255,))
    t.plate(6, 9, 78, 51, 7.5, face + (255,))
    grain(t, 6, 6, 78, 54, line, 1.2, 3, 1.7)
    t.save(name)
t = Sheet(48, 40)
for w, c in ((6.5, INK), (3, ROPE)): t.line([(7, 31), (24, 8), (41, 31)], w, c + (255,))
t.disc(24, 8, 5.4, INK + (255,)); t.disc(24, 8, 3, (190, 190, 200, 255)); t.disc(23, 7, 1, (240, 240, 245, 255))
t.save('tips_cord')

glow = Image.new('L', (640, 540), 0)
ImageDraw.Draw(glow).rounded_rectangle((150, 148, 490, 392), 60, fill=215)
glow = glow.filter(ImageFilter.GaussianBlur(46))
out = Image.new('RGBA', glow.size, (255, 214, 110, 0)); out.putalpha(glow); out.save(os.path.join(OUT, 'tips_glow.png'))
print('\n'.join(sorted(os.listdir(OUT))))
