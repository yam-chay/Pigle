#!/usr/bin/env python3
"""Builds the clips Yam chose on the listening page (2026-12-27) for the empty slots (#182), and their rows in the licence log.

    python3 -I Tools/Audio/build_slots.py <unzipped packs> <the game's SFX folder> <output folder>

<unzipped packs> holds impact, interface, music, rpg, ui (Kenney, CC0). Recordings only, no synthesis: repitched, cut, layered.
The recipes are the page's (its "today" part is left out where the game plays that itself). The letters are the page's too.
Writes <output>/Assets/_Piglings/Audio/SFX/<slot>_NN.wav, and Docs/Audio/licence-log.md with this script's rows replaced. Run it after
build_sfx.py, which writes that log anew. It prints the cue volume at which each slot sounds as on the page.

layer: (pack, file, semitones, volume, delay s[, wobble Hz[, glide semitones]])."""
import os, sys, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.dont_write_bytecode = True
import build_sfx as B
packs, today, out = sys.argv[1:]
SR = B.SR
I, F, J, R, U = "impact", "interface", "music", "rpg", "ui"
PACK = {I: ("Kenney Impact Sounds", "impact-sounds"), F: ("Kenney Interface Sounds", "interface-sounds"), J: ("Kenney Music Jingles", "music-jingles"),
        R: ("Kenney RPG Audio", "rpg-audio"), U: ("Kenney UI Audio", "ui-audio")}
CHECKED, MARK = "2026-12-27", "`Tools/Audio/build_slots.py`"
used, own = [], []

def new(layers, longest, vol, at=0., slam=False):
    used.extend((l[0], l[1], l[2]) for l in layers)
    return B.build(packs, layers, longest, False, None, slam) * vol, at

def game(name, vol=1., st=0., at=0.):
    own.append((name, st))
    with wave.open(os.path.join(today, name + ".wav")) as w: x = np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768.
    return (B.repitch(x, st) if st else x) * vol, at

def mix(*parts, start=0.):
    """start = where the slot's own moment is on the page's clock."""
    o = np.zeros(max(int((a - start) * SR) + len(x) for x, a in parts))
    for x, a in parts:
        i = int((a - start) * SR); o[i:i + len(x)] += x
    return o

V, PENTA = range(3), [0, 2, 4, 7, 9]

# 1. The wolf presses: B (an arm of the tree groans), and two of A (a ratchet).
remote = lambda v: new([(U, f"switch{(7, 12, 15)[v]}", -3, 1, 0), (I, "impactWood_light_001", 5, .5, 0)], .2, .45)
arm = lambda v: new([(R, ("creak1", "creak2", "creak1")[v], -9 + v, 1, 0), (R, "metalPot1", -9 + v, .45, .16)], .8, .24, .12)
def ratchet(v, n=5):
    t, parts = 0., []
    for k in range(n):
        parts.append((R, "metalLatch", -5 + v + k * .8, .5 + .1 * k, t)); parts.append((I, f"impactTin_medium_{(k + v) % 5:03d}", -7 + k * .5, .35, t + .004)); t += .085 - k * .009
    return new(parts, .7, .55, .14)
# 2. The plunger one's first hit: B (the tin bonk and a pop). The bonk is in it: this plays instead of the game's.
pop = lambda v: new([(F, "bong_001", 9 + v, 1, 0, 0, 10), (F, f"drop_{v + 2:03d}", -5, .6, .01), (I, f"impactPunch_medium_{v:03d}", 6, .5, 0)], .2, .8, .02)
# 3. The jumper: A, in its two halves: winds itself up, then the spring.
wind = lambda v: new([(R, "creak2", -6 + v, 1, 0, 0, 9), (R, "metalLatch", -8, .3, .05), (R, "metalLatch", -5, .3, .2), (R, "metalLatch", -2, .3, .33)], .46, .3)
spring = lambda v: new([(I, f"impactBell_heavy_{(0, 3, 0)[v]:03d}", (5, 7.7, 3)[v], 1, 0, (24, 20, 28)[v]), (R, f"cloth{v + 1}", 5, .6, 0)], .4, .42)
# 4. The walls answer: all three, without the peg's own sound.
wood = lambda v: new([(I, f"impactPlank_medium_{v:03d}", 6, 1, 0), (R, "chop", 5 - v, .8, .02), (I, f"impactWood_light_{v:03d}", 9, .7, .12), (I, f"impactWood_light_{(v + 1) % 5:03d}", 12, .6, .22), (I, f"impactWood_light_{(v + 3) % 5:03d}", 7, .5, .36), (I, f"impactWood_light_{(v + 2) % 5:03d}", 10, .35, .47)], .7, .6, .03)
brick = lambda v: new([(I, f"impactMining_{v:03d}", 10, 1, 0), (I, f"footstep_concrete_{v:03d}", -5, .9, .01), (I, f"impactMining_{(v + 1) % 5:03d}", 16, .8, .11), (I, f"footstep_concrete_{(v + 2) % 5:03d}", -2, .7, .2), (I, f"impactMining_{(v + 3) % 5:03d}", 13, .55, .31)], .65, .75, .04)
def fire(v):
    rng, p, t = np.random.default_rng(40 + v), [(R, "clothBelt", -12, .5, 0), (R, "clothBelt2", -14, .45, .5)], 0.
    while t < 1.3: p.append((I, f"footstep_snow_{rng.integers(5):03d}", float(rng.uniform(4, 13)), float(rng.uniform(.25, .8)) * (1 - t / 1.8), t)); t += float(rng.uniform(.03, .13))
    return new(p, 1.5, .5, .25)
# 5. LANDSLIDE: A, the three he takes with him, one after another up the scale. His own knock is the game's.
slide = lambda v: [game(f"knock_{1 + (v + 3 + k) % 9:02d}", .9, PENTA[k + 1], .16 + .1 * k) for k in range(3)]
# 6. STOP THIEF: B, the stone snatched back and put down, and a small tune. The knock is the game's.
def thief(v):
    return [new([(F, f"scratch_00{(4, 5, 4)[v]}", 0, .6, 0, 0, 6), (R, f"cloth{v + 1}", 4, 1, 0, 0, 5)], .3, .45, .2),
            new([(I, f"impactPlate_light_{v:03d}", 0, 1, 0), (I, f"impactMining_{v:03d}", 14, .7, 0)], .25, .75, .5), new([(J, "jingles_PIZZI10", 5, 1, 0)], .55, .38, .56)]
# 7. The remote: B, thrown, lands, bounces, and three stamps. From the moment it leaves his hand (0.86 s on the page).
def remote_flies(v):
    return [new([(R, f"cloth{1 + v}", -3, 1, 0)], .35, .4, .86),
            new([(I, f"impactPlate_medium_{v:03d}", 2, 1, 0), (R, "metalLatch", -4, .8, 0), (I, f"impactGeneric_light_{v:03d}", 0, .6, .003)], .3, .5, 1.42),
            new([(I, f"impactPlate_light_{v + 1:03d}", 4, 1, 0), (R, "metalClick", 3, .5, 0)], .2, .32, 1.72), new([(I, f"impactPlate_light_{v:03d}", 7, 1, 0)], .15, .2, 1.88),
            *[new([(I, f"impactSoft_heavy_{(v + k) % 5:03d}", 5, 1, 0), (I, f"footstep_wood_{(v + k) % 5:03d}", -4, .5, 0)], .25, .42 - .05 * k, 1.05 + k * .37) for k in range(3)]]
# 9. One drops from the tree and walks off: A, and two of B (three in a row).
def steps(v, n, vol, at):
    return [new([(I, f"footstep_grass_{(k + v) % 5:03d}", -1, 1, 0), (I, f"impactTin_medium_{(k * 2 + v) % 5:03d}", 5, .35, .006)], .14, vol * .84 ** k, at + k * .21) for k in range(n)]
land = lambda v, vol, at: new([(I, f"impactSoft_medium_{v:03d}", 2, 1, 0), (I, f"impactTin_medium_{(v + 2) % 5:03d}", -4, .5, .004)], .3, vol, at)
walk_a = lambda v: [new([(R, "metalLatch", -2 + v, 1, 0)], .15, .22), land(v, .45, .36), *steps(v, 5, .28, .72)]
walk_b = lambda v: [*[p for k in range(3) for p in (new([(R, "metalLatch", -2 + v + k, 1, 0)], .15, .2 - .03 * k, k * .44), land((v + k) % 3, .34 - .05 * k, .36 + k * .44))], *steps(v, 7, .15, 1.6)]
# 10. An apple is hung: A (a small wooden bell), and two of B (a string).
bough = lambda v: new([(R, "clothBelt2", 2 + v, 1, 0), (I, f"footstep_grass_{(1, 2, 1)[v]:03d}", 3, .8, .05), (R, ("creak3", "creak2", "creak3")[v], -10, .4, .05)], .5, .4)
apple_a = lambda v: [bough(v), new([(I, f"impactWood_medium_{v:03d}", 5, 1, 0), (I, "impactBell_heavy_001", 19 + PENTA[v], .5, .01)], .8, .55, .16)]
apple_b = lambda v: [bough(v), new([(J, "jingles_PIZZI10", PENTA[v] % 5, 1, 0)], .8, .5, .16)]

SFX_BUS, UI_BUS = .46, .8
SLOTS = {   # slot: (clips, the bus it plays on)
    "wolfPress": ([lambda v=v: mix(remote(v), arm(v)) for v in V] + [lambda v=v: mix(remote(v), ratchet(v)) for v in (0, 1)], SFX_BUS),
    "plungerOff": ([lambda v=v: mix(game(f"bodyOnRobot_0{1 + v}", .64), pop(v)) for v in V], SFX_BUS),
    "jumperCrouch": ([lambda v=v: mix(wind(v)) for v in V], SFX_BUS),
    "jumperLeap": ([lambda v=v: mix(spring(v)) for v in V], SFX_BUS),
    "wallSplinters": ([lambda v=v: mix(wood(v)) for v in V], SFX_BUS),
    "wallBricks": ([lambda v=v: mix(brick(v)) for v in V], SFX_BUS),
    "wallBurns": ([lambda v=v: mix(fire(v)) for v in V], SFX_BUS),
    "landslide": ([lambda v=v: mix(*slide(v)) for v in V], SFX_BUS),
    "thiefCaught": ([lambda v=v: mix(*thief(v)) for v in V], SFX_BUS),
    "wolfThrowsRemote": ([lambda v=v: mix(*remote_flies(v), start=.86) for v in V], SFX_BUS),
    "treeDrop": ([lambda v=v: mix(*walk_a(v)) for v in V] + [lambda v=v: mix(*walk_b(v)) for v in (0, 1)], SFX_BUS),
    "oakHung": ([lambda v=v: mix(*apple_a(v)) for v in V] + [lambda v=v: mix(*apple_b(v)) for v in (0, 1)], UI_BUS),
}

folder = os.path.join(out, "Assets", "_Piglings", "Audio", "SFX"); os.makedirs(folder, exist_ok=True)
log = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Docs", "Audio", "licence-log.md")
with open(log, encoding="utf-8") as f: old = [l for l in f.read().splitlines() if MARK not in l]
sources = {}
for l in old:
    q = [c.strip() for c in l.split("|")]
    if len(q) > 4 and q[1].startswith("`SFX/"): sources.setdefault(q[1][5:-5], []).append(q)
rows, total = [], 0
for slot, (makes, bus) in SLOTS.items():
    clips = []
    for make in makes:
        used.clear(); own.clear(); clips.append((make(), list(used), list(own)))
    loud = [B.loudness(x) for x, _, _ in clips]; middle = np.median(loud)
    level = [x * min(1, middle / l) for (x, _, _), l in zip(clips, loud)]      # as build_sfx does: the louder ones come down to the middle
    up = 10 ** (-1 / 20) / max(np.abs(x).max() for x in level)
    for i, (x, (_, layers, mine)) in enumerate(zip(level, clips), 1):
        name = f"{slot}_{i:02d}"; total += len(x) / SR
        with wave.open(os.path.join(folder, name + ".wav"), "wb") as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * up * 32767).round().astype("<i2").tobytes())
        by = {}
        for p, f, st in dict.fromkeys(layers): by.setdefault(p, []).append(f + (f" ({st:+.3g} st)" if st else ""))
        for p, files in by.items(): rows.append(f"| `SFX/{name}.wav` | {slot} | {PACK[p][0]} — {' + '.join(files)} | https://kenney.nl/assets/{PACK[p][1]} | Kenney | CC0 1.0 | {CHECKED} | {MARK} |")
        for clip, st in dict.fromkeys(mine):       # made from a clip the game has: that clip's own sources
            for q in sources[clip]: rows.append(f"| `SFX/{name}.wav` | {slot} | {q[3]}, as {clip}{f' ({st:+g} st)' if st else ''} | {q[4]} | {q[5]} | {q[6]} | {q[7]} | {MARK} |")
    print(f"{slot}: {len(clips)} clips, {min(len(x) for x in level) / SR:.2f} to {max(len(x) for x in level) / SR:.2f} s, cue volume as on the page {SFX_BUS / bus / up:.2f}")
at = next(i for i, l in enumerate(old) if l.startswith("| `Music/"))
for path in (log, os.path.join(out, "licence-log.md")):
    with open(path, "w", encoding="utf-8") as f: f.write("\n".join(old[:at] + rows + old[at:]) + "\n")
print(f"{sum(len(m) for m, _ in SLOTS.values())} clips, {len(rows)} rows, {total:.1f} s = {total * 48000 * 4 / 1e6:.1f} MB if a browser decodes them all")
