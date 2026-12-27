// The wolf's tree's pieces (#164), drawn with the approved sketch's own functions, which wolftree_sheet.py puts before this file.
// Each one is drawn round the point it stands on or hangs from; the script cuts the empty part away and remembers where that point was.
const OUT = [];
const piece = (name, half, per, f) => { const o = document.createElement('canvas'); o.width = o.height = Math.ceil(half * per) * 2; const was = c; c = o.getContext('2d'); c.imageSmoothingQuality = 'high'; c.translate(o.width / 2, o.height / 2); c.scale(per, per); f(); c = was; OUT.push([name, per, o.toDataURL('image/png')]); };
const KINDS = ['basic', 'jumper', 'dodger', 'plungers', 'path'];
function pieces() {
  V = { tall: false };
  const none = () => {}, B = { h: 498, legs: 1, arms: {} }, was = { arm, gear, wolfHead, tyres, bin, bot_, disc }, full = k => ({ h: 498, legs: 1, arms: { [k]: { v: 1 } } });
  arm = gear = wolfHead = tyres = bin = bot_ = disc = none; piece('Tower', 420, 1.6, () => robotTree(B)); ({ arm, gear, wolfHead, tyres, bin, bot_, disc } = was);
  piece('Head', 160, 2, () => wolfHead(c, 0, 0, .45, 1));
  piece('Arm_low_left', 420, 1.6, () => was.arm(full('wolfbot_basic'), 'wolfbot_basic')); piece('Arm_palm', 420, 1.6, () => was.arm(full('wolfbot_jumper'), 'wolfbot_jumper'));
  piece('Arm_high_right', 420, 1.6, () => was.arm(full('wolfbot_dodger'), 'wolfbot_dodger')); piece('Arm_high_left', 420, 1.6, () => was.arm(full('wolfbot_antenna'), 'wolfbot_antenna'));
  piece('Gear_brass', 40, 2, () => gear(c, 0, 0, 17, BRASS[3], BRASS[1], 0, 6)); piece('Gear_steel', 40, 2, () => gear(c, 0, 0, 19, STEEL[3], STEEL[2], 0, 6)); piece('Gear_rust', 40, 2, () => gear(c, 0, 0, 18, RUST[3], RUST[1], 0, 6));
  piece('Cage_back', 80, 1.6, () => cage(0, 0, 'wolfbot_fuse')); piece('Cage_front', 80, 1.6, () => cageFront(0, 0, 'wolfbot_fuse'));
  piece('Seat_side', 40, 2, () => poly(c, box(-15, -4.5, 30, 9), RUST[2], INK, 5)); piece('Seat_top', 60, 2, () => poly(c, [[-26, 0], [26, 0], [18, 9], [-18, 9]], BRASS[3], INK, 6));
  const ring = (from, to, rim) => { for (const [w, s] of [[30, rim], [23, INK], [17, '#3d3852'], [6, '#5f5880']]) { c.beginPath(); c.arc(0, 0, 29, from, to); c.lineCap = 'butt'; c.strokeStyle = s; c.lineWidth = w; c.stroke(); } };
  const tyreAll = rim => { ring(0, 6.3, rim); for (let q = 0; q < 12; q++) { const r = q * .5236; line(c, [[Math.cos(r) * 34, Math.sin(r) * 34], [Math.cos(r) * 38, Math.sin(r) * 38]], 3, '#25203a'); } };
  piece('Tyre', 60, 2.4, () => tyreAll(INK)); piece('Tyre_gold', 60, 2.4, () => tyreAll(GOLD));
  piece('Tyre_front', 60, 2.4, () => { c.beginPath(); c.rect(-50, 13, 100, 40); c.clip(); ring(.3, 2.84, INK); });
  piece('Tyre_dash', 60, 2, () => { c.setLineDash([7, 6]); c.beginPath(); c.arc(0, 0, 47, 0, 7); c.strokeStyle = GOLD; c.lineWidth = 3.5; c.stroke(); });
  piece('Flag', 70, 2.4, () => flag(0, 0));
  for (const k of KINDS) { const id = 'wolfbot_' + k, name = k == 'path' ? 'pathfinder' : k, bot = eyes => drawBot(c, { x: 0, y: 0, s: BS_, kind: KID[id].rig, t: .4, still: 1, flat: 1, side: 1, eyes });
    piece('Bot_' + name, 90, 2.6, () => bot('')); piece('Lead_' + name, 90, 2.6, () => bot('red'));
    // His shape a little bigger, white: gold round who is looked at, and dark for who wasn't met.
    piece('Rim_' + name, 90, 1.6, () => { const o = document.createElement('canvas'); o.width = o.height = 600; const q = o.getContext('2d'); drawBot(q, { x: 300, y: 300, s: BS_ * 3, kind: KID[id].rig, t: .4, still: 1, flat: 1, side: 1, eyes: '' }); q.globalCompositeOperation = 'source-in'; q.fillStyle = '#fff'; q.fillRect(0, 0, 600, 600); for (let i = 0; i < 24; i++) c.drawImage(o, -100 + Math.cos(i * .2618) * 3.5, -100 + Math.sin(i * .2618) * 3.5, 200, 200); }); }
}
load().then(() => { pieces(); window.DONE = OUT; });
