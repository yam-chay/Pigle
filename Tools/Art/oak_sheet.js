// The oak's pieces (#164), drawn with the sketch's own functions (rig, kit, icons, tree) that oak_sheet.py puts before this file.
// Each one: a name, its size in the sketch's units, pixels a unit, and how it is drawn round its middle. White ones are coloured by the game.
const OUT = [];
const piece = (name, w, h, per, f) => { const o = document.createElement('canvas'); o.width = Math.ceil(w * per / 4) * 4; o.height = Math.ceil(h * per / 4) * 4; const was = c; c = o.getContext('2d'); c.imageSmoothingQuality = 'high'; c.translate(o.width / 2, o.height / 2); c.scale(per, per); f(); c = was; OUT.push([name[0].toUpperCase() + name.slice(1), per, o.toDataURL('image/png')]); };
// The sketch's clump(), at our own sharpness.
function crown(g, seed) { let s = seed * 31 + g.length; const r = () => rnd1(s++), list = [], pal = GC[g].pal; for (const [n, d, l, tone] of [[13, 58, 46, 0], [13, 46, 42, 1]]) for (let i = 0; i < n; i++) { const a = (i + r() * .5) / n * 6.283; list.push([Math.cos(a) * d, Math.sin(a) * d, l + r() * 10, 34, a + (r() - .5) * .5, tone + 1.3 - Math.sin(a) - Math.cos(a) * .7 + r() * .5]); }
  for (const [x, y, L, w, a] of list) { c.save(); c.translate(x, y); c.rotate(a); poly(c, [[0, 0], [L * .3, -w * .5], [L * .66, -w * .42], [L, 0], [L * .66, w * .42], [L * .3, w * .5]], INK, INK, 15); c.restore(); } for (const [x, y, L, w, a, t] of list) { c.save(); c.translate(x, y); c.rotate(a); const k = clamp(Math.round(t), 0, 4); leaf(c, L, w, pal[Math.min(4, k + (Math.cos(a) < 0 ? 1 : 0))], pal[k]); c.restore(); } }
function pieces() {
  const W = '#ffffff';
  for (const g of BRS) for (const s of [0, 1]) piece('crown_' + g + s, 250, 250, 1.2, () => crown(g, s * 2 + 1));
  // wood: its outline apart, so all the outlines can lie under all the wood. The trunk stands on its picture's middle line, 60 over its foot.
  const TR = { t: 0, kick: { v: 0 } }, w = 64, stem = () => { const P = []; for (let i = 0; i <= 7; i++) { const u = i / 7; P.push([Math.sin(u * 4 + 1) * w * .16, i ? -99 * u : 8, w * (i ? lerp(1, .62, u) : 1.4)]); } return P; }, all = [...roots(w), stem()];
  piece('trunk_ink', 196, 136, 1.5, () => { c.translate(0, 47); for (const p of all) barkLine(c, p, 10); });
  piece('trunk', 196, 136, 1.5, () => { c.translate(0, 47); all.forEach((p, i) => bark(c, p, BARK, 9 + i * 4)); });
  // one length of a limb, 100 long, 40 wide at its left end
  const seg = [[-56, 0, 38], [-50, 0, 41], [-18, 1, 38], [16, -1, 35], [50, 0, 32], [56, 0, 29]];
  piece('limb_ink', 128, 58, 1.6, () => barkLine(c, seg, 10)); piece('limb', 128, 58, 1.6, () => bark(c, seg, BARK, 23));
  piece('gon', 100, 100, 1.6, () => poly(c, ngon(0, 0, 48, 11, .3), W)); piece('disc', 72, 72, 1.8, () => disc(c, 0, 0, 34, W)); piece('square', 8, 8, 2, () => { c.fillStyle = W; c.fillRect(-4, -4, 8, 8); });
  piece('glow', 128, 128, 1, () => { const g = c.createRadialGradient(0, 0, 0, 0, 0, 63); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(.5, 'rgba(255,255,255,.42)'); g.addColorStop(1, 'rgba(255,255,255,0)'); c.fillStyle = g; c.fillRect(-64, -64, 128, 128); });
  piece('ring', 144, 144, 1, () => { c.beginPath(); c.arc(0, 0, 64, 0, 7); c.strokeStyle = W; c.lineWidth = 6; c.stroke(); });
  for (const g of BRS) { piece('flower_' + g, 104, 104, 1.6, () => flower(38, g, {})); piece('dull_' + g, 104, 104, 1.6, () => flower(38, g, { dull: 1 })); }
  piece('flower_rim', 120, 120, 1.4, () => { for (let i = 0; i < 6; i++) { c.save(); c.rotate(i * 6.283 / 6 - Math.PI / 2); poly(c, [[38 * .2, -38 * .2], [38 * .66, -38 * .46], [38 * 1.02, -38 * .34], [38 * 1.12, 0], [38 * 1.02, 38 * .34], [38 * .66, 38 * .46], [38 * .2, 38 * .2]], W, W, 19); c.restore(); } });
  piece('apple', 104, 128, 1.6, () => { c.translate(0, 8); apple(c, 40); }); piece('apple_rim', 116, 116, 1.4, () => poly(c, pts(APPLE, 40), W, W, 21));
  piece('apple_small', 34, 40, 3, () => { c.translate(0, 3); apple(c, 12); }); piece('apple_bare', 34, 40, 3, () => { c.translate(0, 3); apple(c, 12, { leaf: 0 }); });
  for (const n of ['goggles', 'windup', 'onemore', 'bag', 'wind', 'peg2', 'peg3', 'grease', 'thief', 'slide']) piece('icon_' + n, 58, 58, 2.2, () => icon(n));
  // an ability without a drawing yet
  piece('icon_none', 58, 58, 1.4, () => poly(c, [[0, -20], [7, -6], [21, 0], [7, 6], [0, 20], [-7, 6], [-21, 0], [-7, -6]], GOLD, INK, 4));
  piece('basket_back', 220, 92, 1.3, () => { c.translate(0, 44); poly(c, [[-92, -78], [92, -78], [78, -10], [-78, -10]], '#3c2733', INK, 12); });
  piece('basket', 220, 112, 1.5, () => { c.translate(0, 32); const P = [[-96, -62], [96, -62], [76, 14], [-76, 14]]; poly(c, P, '#8e5a38', INK, 13); c.save(); c.beginPath(); P.forEach(p => c.lineTo(...p)); c.clip(); for (let r = 0; r < 4; r++) for (let i = -5; i < 6; i++) { const X = i * 24 + (r % 2 ? 12 : 0), Y = -60 + r * 19; poly(c, [[X, Y], [X + 22, Y + 2], [X + 21, Y + 16], [X + 1, Y + 15]], i + r * .4 < 0 ? '#b97f48' : '#9b663c'); poly(c, [[X, Y], [X + 22, Y + 2], [X + 20, Y + 6], [X + 1, Y + 5]], i + r * .4 < 0 ? '#d9a566' : '#b97f48'); } c.restore(); poly(c, box(-102, -72, 204, 18), '#c08a5c', INK, 9); poly(c, box(-98, -70, 130, 6), '#e6bb80'); });
  // earth, turned over and waiting: nothing has been planted yet
  piece('mound', 128, 48, 1.8, () => { c.translate(0, 16); const O = [[-54, 4], [-40, -10], [-20, -21], [2, -25], [24, -19], [42, -8], [54, 4]]; poly(c, O, '#5a3530', INK, 9); poly(c, [[-54, 4], [-40, -10], [-20, -21], [2, -25], [-8, -8], [-22, 4]], '#7d4c38'); poly(c, [[-40, -10], [-20, -21], [2, -25], [-12, -14]], '#a06a45'); poly(c, [[24, -19], [42, -8], [54, 4], [30, 4]], '#38212f'); for (const [x, y, r] of [[-30, -2, 4], [10, -10, 3.4], [28, -4, 4.4], [-6, -1, 2.8]]) poly(c, ngon(x, y, r, 6), '#38212f'); });
  piece('leaf_bit', 32, 18, 2, () => poly(c, [[-12, 0], [0, -5.4], [12, 0], [0, 5.4]], W, 'rgba(42,34,51,.55)', 2));
  piece('star', 64, 64, 1.6, () => poly(c, Array.from({ length: 12 }, (_, i) => [Math.cos(i * .5236) * (i % 2 ? 13.5 : 30), Math.sin(i * .5236) * (i % 2 ? 13.5 : 30)]), W));
  // ---------- the demos: a piece of the barn's wall, the pegs, a stone, a wolfbot in two steps and as a ball ----------
  piece('wall', 320, 240, 1.25, () => { c.translate(-160, -120); for (let i = 0; i < 3; i++) { const m = IMG.slice; c.drawImage(m, m.width * .148, 0, m.width * .704, m.height, 0, i * 80, 320, 81); } c.fillStyle = 'rgba(40,24,64,.2)'; c.fillRect(0, 0, 320, 240); });
  for (const k of ['plain', 'bouncy', 'bomb', 'splitter', 'gravity']) piece('peg_' + k, 44, 44, 2, () => drawPeg(c, k, 0, 0, 40));
  piece('stone', 44, 44, 2.4, () => c.drawImage(IMG.stone, -21, -21, 42, 42));
  const bot = o => { c.scale(.1, .1); c.translate(0, 0); drawBot(c, { x: 0, y: 0, s: 1, a: 0, eyes: 'red', ...o }); };
  piece('bot_a', 74, 90, 2, () => bot({ t: .262 })); piece('bot_b', 74, 90, 2, () => bot({ t: .785 })); piece('bot_ball', 60, 60, 2, () => bot({ ball: 1 }));
}
load().then(() => { pieces(); window.DONE = OUT; });
