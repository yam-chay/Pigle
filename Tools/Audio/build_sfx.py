#!/usr/bin/env python3
"""Builds every sound effect clip and the licence log from the untouched CC0 downloads (#114).

    python3 Tools/Audio/build_sfx.py <unzipped-packs-folder> <output-folder>

<unzipped-packs-folder> holds one folder per Kenney pack: impact-sounds, interface-sounds, music-jingles, rpg-audio, ui-audio.
Needs ffmpeg and numpy. To change a sound, change its recipe below and run again: the clip and its log row stay in step.

A recipe is a list of layers: (pack, file, semitones, volume, delay in seconds[, "boing"]). Every clip then gets the same
finish: mono, silence trimmed at both ends, cut to `max seconds`, fade out, normalized to -1 dBFS.
"""
import glob, os, subprocess, sys, wave
import numpy as np

SR = 44100
I, F, J, R, U = "impact-sounds", "interface-sounds", "music-jingles", "rpg-audio", "ui-audio"
PAGES = {p: "https://kenney.nl/assets/" + p for p in (I, F, J, R, U)}
NAMES = {I: "Kenney Impact Sounds", F: "Kenney Interface Sounds", J: "Kenney Music Jingles", R: "Kenney RPG Audio", U: "Kenney UI Audio"}
CHECKED = "2026-12-24"


def one(pack, *files, st=0):
    """One clip per file, no layering."""
    return [[(pack, f, st, 1, 0)] for f in files]


def nn(name, *numbers):
    return [f"{name}_{n:03d}" for n in numbers]


CUES = {
    # the throw and the hits
    "throwRelease": (0.30, one(R, "cloth2", "cloth3", "cloth4", st=4)),
    # the knock = hollow tin + the crack of the grip letting go
    "knock": (0.30, [[(I, f"impactMetal_{w}_{n:03d}", 0, 1, 0), (I, f"impactPlank_medium_{p:03d}", 3, .7, .008)]
                     for w, n, p in (("medium", 0, 0), ("medium", 1, 1), ("medium", 2, 2), ("medium", 3, 3), ("heavy", 1, 4), ("heavy", 2, 0))]),
    "stoneOnHold": (0.25, one(I, *nn("impactWood_light", 0, 1, 2, 3))),
    "ballOnHold": (0.12, one(I, *nn("impactGeneric_light", 0, 1, 2, 3, 4), st=3)),
    "ballOnBall": (0.25, one(I, *nn("impactMetal_light", 0, 1, 2, 3))),
    "ballOnWall": (0.25, one(I, *nn("impactPlank_medium", 0, 1, 2))),
    "stoneOnWall": (0.25, one(I, *nn("impactWood_heavy", 0, 1, 2))),
    "bodyOnRobot": (0.25, one(I, *nn("impactMetal_heavy", 3, 4), st=-3)),
    "ballLands": (0.30, one(I, *nn("impactSoft_medium", 0, 1, 2))),
    "robotSwept": (0.60, [[(I, f"impactTin_medium_{(n + k) % 5:03d}", k, 1 - k * .1, k * .07) for k in range(5)] for n in (0, 2)]),
    # pegs
    "pegPlain": (0.25, one(I, *nn("impactWood_medium", 0, 1, 2), st=4)),
    # no free spring recording: a bell note with a springy pitch wobble, on a wood hit
    "pegBouncy": (0.45, [[(I, "impactBell_heavy_000", s, 1, 0, "boing"), (I, f"impactWood_light_{k:03d}", 0, .5, 0)] for k, s in enumerate((0, 1, -1))]),
    "pegSplitter": (0.30, one(F, "glass_001", "glass_003", st=3)),
    "stoneSplit": (0.40, [[(I, f"impactMining_{n:03d}", 7, 1, 0), (I, f"impactPlate_light_{n:03d}", 2, .5, .05), (I, f"impactPlate_light_{n + 1:03d}", 4, .4, .12)] for n in (0, 1, 2)]),
    "bombExploded": (0.70, [[(I, f"impactPunch_heavy_{n:03d}", -5, 1, 0), (I, f"impactPlank_medium_{n:03d}", 0, .5, 0), (I, f"impactMining_{n:03d}", -4, .7, .02)] for n in (0, 1, 2)]),
    "pegRecharged": (0.35, one(F, "open_002", "open_003")),
    "pegThrow": (0.25, one(R, "cloth2", "cloth3", st=8)),
    "pegPlaced": (0.25, one(I, *nn("impactWood_heavy", 3, 4), st=3)),
    "pegMerged": (0.70, [[(I, f"impactWood_heavy_{n:03d}", 3, 1, 0), (F, c, 0, .6, .06)] for n, c in ((3, "confirmation_002"), (4, "confirmation_004"))]),
    # the wall and the night
    # two rising sax notes, twice: the nearest thing to a kazoo; no other cue uses the sax set
    "dangerWarning": (0.60, [[(J, "jingles_SAX08", 3, .85, 0), (J, "jingles_SAX08", 3, 1, .27)]]),
    "breach": (0.60, [[(R, f"metalPot{n + 2}", -3, 1, 0), (R, f"creak{n + 1}", -5, .8, .05)] for n in (0, 1)]),
    "stoneStolen": (0.45, [[(F, f"scratch_{n:03d}", -2, .8, 0), (F, f"back_{n:03d}", 5, .7, .12)] for n in (1, 2)]),
    "stoneAdded": (0.20, one(I, *nn("impactPlate_light", 3, 4))),
    "comboMilestone": (0.90, [[(J, "jingles_PIZZI10", 0, 1, 0)]]),
    # an octave down + a quiet steel-drum sparkle behind it
    "bigComboBoom": (1.60, [[(I, f"impactPunch_heavy_{n:03d}", -12, 1, 0), (I, f"impactMining_{n:03d}", -12, .8, 0), (I, f"impactPlank_medium_{n:03d}", -5, .4, 0),
                             (J, "jingles_STEEL02", 12, .22, .12)] for n in (1, 3)]),
    "hourReached": (1.20, [[(I, "impactBell_heavy_001", 0, 1, 0)]]),
    # no CC0 rooster could be had without an account: a warm rising jingle for now
    "dawnReached": (1.80, [[(J, "jingles_STEEL02", 0, 1, 0), (J, "jingles_PIZZI02", 0, .7, 0)]]),
    "nightWon": (1.50, [[(J, "jingles_PIZZI15", 0, 1, 0)]]),
    "nightLost": (1.50, [[(J, "jingles_PIZZI14", -3, 1, 0)]]),
    # flow and UI
    "postRunAppear": (0.45, one(R, "bookFlip1")),
    "slicePlaced": (0.35, [[(I, f"impactWood_heavy_{n:03d}", -4, 1, 0), (I, f"impactPlank_medium_{n:03d}", -4, .6, .01)] for n in (0, 1)]),
    "uiHover": (0.12, one(U, "rollover2", "rollover4")),
    "uiClick": (0.12, one(U, "click1", "click2")),
}


def load(root, pack, name):
    hits = [f for f in glob.glob(os.path.join(root, pack, "**", name + ".ogg"), recursive=True)]
    if len(hits) != 1: sys.exit(f"{pack}/{name}: found {len(hits)} files")
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", hits[0], "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


def trim(x):
    on = np.flatnonzero(np.abs(x) > np.abs(x).max() * .01)
    return x[on[0]:on[-1] + 1]


def repitch(x, semitones, boing):
    """Like a tape: higher is also shorter. `boing` adds a pitch wobble that dies out, the way a spring does."""
    rate = 2 ** (semitones / 12)
    if not boing: return np.interp(np.arange(0, len(x) - 1, rate), np.arange(len(x)), x)
    t = np.arange(int(len(x) / rate)) / SR
    rates = rate * 2 ** ((7 * np.exp(-t * 7) * np.sin(2 * np.pi * 17 * t)) / 12)
    pos = np.cumsum(rates)
    return np.interp(pos[pos < len(x) - 1], np.arange(len(x)), x)


def build(root, layers, longest):
    parts = []
    for pack, name, st, vol, delay, *boing in layers:
        x = trim(load(root, pack, name))
        x = repitch(x / np.abs(x).max(), st, bool(boing)) * vol
        parts.append((int(delay * SR), x))
    out = np.zeros(max(d + len(x) for d, x in parts))
    for d, x in parts: out[d:d + len(x)] += x
    out = trim(out)[:int(longest * SR)]
    # A clip that was cut needs a longer fade than one that ended by itself.
    fade = min(len(out) // 2, int(SR * (.08 if len(out) == int(longest * SR) else .02)))
    out[-fade:] *= np.linspace(1, 0, fade)
    return out / np.abs(out).max() * 10 ** (-1 / 20)


def main(root, out):
    os.makedirs(os.path.join(out, "SFX"), exist_ok=True)
    rows = []
    for cue, (longest, variations) in CUES.items():
        for i, layers in enumerate(variations, 1):
            name = f"{cue}_{i:02d}.wav"
            x = build(root, layers, longest)
            with wave.open(os.path.join(out, "SFX", name), "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
                w.writeframes((x * 32767).round().astype("<i2").tobytes())
            merged = {}
            for pack, f, st, vol, delay, *boing in layers:
                merged.setdefault(pack, []).append(f + (f" ({st:+d} st{', wobble' if boing else ''})" if st or boing else ""))
            for pack, files in merged.items():
                rows.append(f"| `SFX/{name}` | {cue} | {NAMES[pack]} — {' + '.join(files)} | {PAGES[pack]} | Kenney | CC0 1.0 | {CHECKED} | `Tools/Audio/build_sfx.py` |")
    with open(os.path.join(out, "log-rows.md"), "w") as f: f.write("\n".join(rows) + "\n")
    print(len(os.listdir(os.path.join(out, "SFX"))), "clips,", len(rows), "log rows")


if __name__ == "__main__":
    if len(sys.argv) != 3: sys.exit(__doc__)
    main(*sys.argv[1:])
