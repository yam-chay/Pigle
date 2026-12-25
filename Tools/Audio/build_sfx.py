#!/usr/bin/env python3
"""Builds every sound effect clip and the licence log from the untouched CC0 downloads (#114).

    python3 Tools/Audio/build_sfx.py <unzipped-packs-folder> <output-folder>

<unzipped-packs-folder> holds one folder per Kenney pack: impact-sounds, interface-sounds, music-jingles, rpg-audio, ui-audio.
Needs ffmpeg and numpy. To change a sound, change its recipe below and run again: the clip and its log row stay in step.
Writes <output>/SFX/*.wav (and deletes clips there that no recipe makes any more) and <output>/licence-log.md.

A recipe is a list of layers: (pack, file, semitones, volume, delay in seconds[, wobble Hz[, glide semitones]]). Every clip then gets the same
finish: mono, silence trimmed at both ends, cut to `max seconds`, fade out, peak at -1 dBFS or lower, so that the variations
of a cue are close in loudness (otherwise the round robin is heard as a volume pattern).

<cue>Detail clips are a cue's second layer: the game plays one next to the main clip, from its own round robin
(AudioCue.detailClips), so 13 knocks and 8 cracks make 104 pairs. The main clip carries the note, the detail the texture.
Check the result with Tools/Audio/measure_sfx.py.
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


def tuned(to, *partials):
    """Semitones that move each file's strongest partial (measured, Hz) onto one note. Without this the variations of a knock
    are up to 6 semitones apart and the chain's melody drowns in them."""
    return [round(12 * np.log2(to / p), 2) for p in partials]


KNOCK_HZ = 1020
MEDIUM = tuned(KNOCK_HZ, 994, 1044, 1023, 1091, 1007)
HEAVY = tuned(KNOCK_HZ, 1056, 1064, 1163, 1231, 1177)
TIN = tuned(KNOCK_HZ / 2, 549, 654, 610, 626, 671)
WOOD = tuned(200, 152, 161, 190, 185, 156)

CUES = {
    # the throw and the hits
    "throwRelease": (0.30, one(R, "cloth1", "cloth2", "cloth3", "cloth4", st=4) + one(R, "clothBelt", "clothBelt2", st=-5) +
                           [[(R, "knifeSlice", -7, .6, 0), (R, "cloth2", 2, 1, .02)], [(R, "bookFlip3", -4, .6, 0), (R, "cloth4", 6, 1, 0)]]),
    "throwReleaseDetail": (0.18, one(R, "handleSmallLeather", "handleSmallLeather2", "dropLeather", "beltHandle1", st=-2)),
    # the knock = hollow tin (this layer, tuned to one note) + the crack of the grip letting go (the detail layer)
    "knock": (0.30, [[(I, f"impactMetal_medium_{n:03d}", MEDIUM[n], 1, 0)] for n in range(4)] +
                    [[(I, f"impactMetal_heavy_{n:03d}", HEAVY[n], 1, 0)] for n in range(5)] +
                    [[(I, f"impactTin_medium_{n:03d}", TIN[n], 1, 0), (I, f"impactMetal_medium_{m:03d}", MEDIUM[m], .45, .004)] for n, m in ((0, 3), (1, 0), (4, 2), (3, 4))]),
    "knockDetail": (0.16, one(I, *nn("impactPlank_medium", 0, 1, 2, 3, 4), st=3) + one(R, "chop", st=-2) + one(R, "bookPlace3", st=3) + one(I, "impactWood_medium_002", st=8)),
    "stoneOnHold": (0.25, one(I, *nn("impactWood_light", 0, 1, 3, 4)) + one(I, *nn("impactWood_medium", 3, 4), st=5) + one(R, "bookPlace1", "chop", st=2)),
    "stoneOnHoldDetail": (0.12, one(I, *nn("impactMining", 0, 1, 3), st=15) + one(I, *nn("footstep_concrete", 1, 3), st=4)),
    # a ball ticks hundreds of times a night: three families (dull tin, bright tin, wood with a little ring)
    "ballOnHold": (0.12, one(I, *nn("impactGeneric_light", 0, 1, 2), st=3) + one(I, "impactGeneric_light_004", st=8) + one(I, *nn("impactTin_medium", 0, 2, 3, 4), st=7) +
                         [[(I, f"impactWood_light_{n:03d}", 4, 1, 0), (I, f"impactMetal_light_{n:03d}", -7, .3, 0)] for n in range(4)]),
    "ballOnBall": (0.25, one(I, *nn("impactMetal_light", 0, 1, 2, 3, 4)) + one(I, *nn("impactMetal_medium", 0, 3), st=9) + one(R, "metalLatch", st=-7)),
    "ballOnBallDetail": (0.10, one(I, *nn("impactTin_medium", 1, 3), st=5) + one(I, *nn("impactGlass_light", 1, 4), st=-3)),
    # the walls (#123): the old ones were dull thuds that sat under the music. A board's crack and a ring of tin on top of the thud
    # carry them on any speaker: tin robots clank, the stone cracks.
    "ballOnWall": (0.25, [[(I, f"impactPlank_medium_{n:03d}", 5, .7, 0), (I, f"impactTin_medium_{t:03d}", st, 1, 0)] for n, t, st in ((0, 0, 4), (2, 3, 1), (4, 4, 9))] +
                         [[(R, "chop", -2, .8, 0), (I, f"impactMetal_light_{t:03d}", st, .7, .002)] for t, st in ((1, -9), (3, -5))] +
                         [[(R, b, 3, .8, 0), (I, f"impactMetal_medium_{t:03d}", st, .6, 0)] for b, t, st in (("bookPlace2", 0, -7), ("footstep03", 3, -4), ("bookPlace1", 2, -10))]),
    "stoneOnWall": (0.30, [[(I, f"impactWood_heavy_{n:03d}", st, .7, 0), (I, f"impactPlank_medium_{p:03d}", st + 1, 1, 0), (I, f"impactMining_{m:03d}", 11, 1, .003)]
                           for n, p, m, st in ((0, 2, 3, 2), (2, 0, 1, 5), (3, 4, 0, 0), (4, 1, 4, 7))] +
                          [[(R, "doorClose_4", 3, 1, 0), (I, "impactMining_002", 9, 1, 0)], [(R, "chop", -5, 1, 0), (I, "impactPlank_medium_003", 0, .7, 0), (I, "impactMining_001", 14, .8, 0)]]),
    "bodyOnRobot": (0.25, one(I, *nn("impactMetal_heavy", 0, 3, 4), st=-5) + one(I, *nn("impactPlate_heavy", 0, 2))),
    # straw under the thud on half of them
    "ballLands": (0.30, one(I, *nn("impactSoft_medium", 0, 1, 2, 3)) + [[(I, f"impactSoft_medium_{(n + 2) % 5:03d}", 1, 1, 0), (I, f"footstep_{ground}_{n:03d}", 2, .6, .01)] for n, ground in ((0, "snow"), (1, "grass"), (3, "snow"), (4, "carpet"))]),
    "robotSwept": (0.60, [[(I, f"impactTin_medium_{(n + k * step) % 5:03d}", k * up, 1 - k * .1, k * gap) for k in range(5)] for n, step, up, gap in ((0, 1, 1, .07), (2, 2, -1, .06), (4, 3, 2, .08), (1, 4, 0, .05))]),
    # pegs
    "pegPlain": (0.25, [[(I, f"impactWood_medium_{n:03d}", WOOD[n], 1, 0)] for n in range(5)]),
    "pegPlainDetail": (0.10, one(I, *nn("impactWood_light", 1, 3, 4), st=6) + one(I, "impactGeneric_light_001", st=5)),
    # no free spring recording: a bell note with a springy pitch wobble, on a wood hit
    "pegBouncy": (0.45, [[(I, f"impactBell_heavy_{b:03d}", st, 1, 0, hz), (I, f"impactWood_light_{k:03d}", 0, .5, 0)]
                         for k, (b, st, hz) in enumerate(((0, 0, 17), (3, 2.7, 14), (0, 0, 22), (2, 8.9, 17), (3, 2.7, 19)))]),
    "pegSplitter": (0.30, [[(F, f, st, 1, 0)] for f, st in zip(("glass_001", "glass_002", "glass_003", "glass_005", "glass_006"), tuned(2280, 1913, 2018, 1977, 2202, 1452))]),
    "stoneSplit": (0.40, [[(I, f"impactMining_{n:03d}", 7, 1, 0), (I, f"impactPlate_light_{n:03d}", 2, .5, a), (I, f"impactPlate_light_{(n + 1) % 5:03d}", 4, .4, b)]
                          for n, a, b in ((0, .05, .12), (1, .04, .09), (2, .06, .15), (3, .03, .11), (4, .07, .13))]),
    # the thud, the same thud at its own pitch for small speakers, splitting boards, and bits of tin and gravel raining after it
    "bombExploded": (1.20, [[(I, f"impactPunch_heavy_{n:03d}", -8, .7, 0), (I, f"impactPunch_heavy_{(n + 2) % 5:03d}", 3, .7, 0), (I, f"impactPlank_medium_{p:03d}", (n % 3) * 3 - 3, 1, 0),
                             (I, f"impactMining_{m:03d}", 2, 1, .015), (I, f"impactMining_{n:03d}", 9, .9, .05 + (n % 2) * .03), (I, f"impactGlass_heavy_{p:03d}", -9, .35, .03),
                             (I, f"impactTin_medium_{m:03d}", 4, .22, .26), (I, f"impactPlate_light_{n:03d}", 3, .25, .38), (I, f"impactTin_medium_{n:03d}", 7, .14, .52)]
                            for n, p, m in ((0, 0, 0), (1, 1, 1), (2, 2, 2), (3, 4, 3), (4, 3, 4))]),
    # the gold peg's bonus: a coin, two small bells a fifth apart, a clink of plate and a handful of real coins. Plays with pegBouncy
    "pegBonus": (0.60, [[(I, f"impactBell_heavy_{b:03d}", st, .8, 0), (I, f"impactBell_heavy_{b:03d}", st + 7, 1, .075), (I, f"impactPlate_light_{k:03d}", 12, .35, 0), (R, c, 3, .45, .05)]
                        for k, (b, st, c) in enumerate(((1, 24, "handleCoins"), (0, 24, "handleCoins2"), (3, 26.7, "handleCoins"), (1, 22, "handleCoins2")))]),
    # the gravity peg (#120): cloth and a bell sliding upward, the opposite of everything else here, which falls
    "pegGravity": (0.70, [[(I, f"impactBell_heavy_{b:03d}", st, .8, 0, 0, 14), (R, c, -4, 1, .02, 0, 10), (I, f"impactWood_light_{k:03d}", 0, .6, 0)]
                          for k, (b, st, c) in enumerate(((0, 0, "cloth1"), (3, 2.7, "cloth3"), (1, 0, "cloth4"), (0, 2, "cloth2")))]),
    "pegRecharged": (0.35, one(F, "open_002", "open_003", "open_004")),
    "pegThrow": (0.25, one(R, "cloth1", "cloth2", "cloth3", "cloth4", st=8)),
    "pegPlaced": (0.25, one(I, *nn("impactWood_heavy", 1, 3, 4), st=3) + [[(I, "impactWood_medium_002", -2, 1, 0), (I, "impactPlank_medium_004", 2, .5, 0)]]),
    "pegMerged": (0.70, [[(I, f"impactWood_heavy_{n:03d}", 3, 1, 0), (F, c, 0, .6, .06)] for n, c in ((3, "confirmation_002"), (4, "confirmation_004"), (1, "confirmation_001"))]),
    # the wall and the night
    # The one real warning, a breach about to happen (#123, Yam: the old one, two sax notes for every wolfbot at the line, annoyed him). Two round, low
    # wooden bongs rising a third: soft in the attack, no other cue uses them. One clip on purpose: it must be recognised
    "dangerWarning": (0.70, [[(F, "bong_001", -3, .8, 0), (I, "impactWood_medium_002", -5, .25, 0), (F, "bong_001", 1, 1, .2), (I, "impactWood_medium_002", -1, .25, .2)]]),
    # a wolfbot knocked off from above the line: a small bell sliding down as it starts its long fall
    "highDrop": (0.55, [[(I, f"impactBell_heavy_{b:03d}", st, 1, 0, 0, -9), (I, f"impactMetal_light_{k:03d}", 5, .25, 0)] for k, (b, st) in enumerate(((0, 17), (3, 19.7), (0, 14), (3, 16.7)))]),
    "breach": (0.60, [[(R, f"metalPot{p}", -3, 1, 0), (R, f"creak{c}", -5, .8, .05)] for p, c in ((2, 1), (3, 2), (1, 3))] + [[(I, "impactPlate_heavy_004", -2, 1, 0), (R, "creak2", -8, .8, .05)]]),
    "stoneStolen": (0.45, [[(F, f"scratch_{n:03d}", -2, .8, 0), (F, f"back_{b:03d}", 5, .7, .12)] for n, b in ((1, 1), (2, 2), (4, 3), (5, 4))]),
    "stoneAdded": (0.20, one(I, *nn("impactPlate_light", 0, 1, 2, 3, 4))),
    # one rising tune, played by plucked strings, by steel drums
    "comboMilestone": (0.90, [[(J, "jingles_PIZZI10", 0, 1, 0)], [(J, "jingles_STEEL10", 0, 1, 0)]]),
    # an octave down for the chest, the same hits at their own pitch for small speakers, and a steel-drum or plucked chord
    # that lands with it and rings on
    "bigComboBoom": (1.60, [[(I, f"impactPunch_heavy_{n:03d}", -12, 1, 0), (I, f"impactMining_{m:03d}", -12, .8, 0), (I, f"impactPlank_medium_{n:03d}", -2, .8, 0), (I, f"impactMetal_heavy_{n:03d}", -9, .6, 0),
                             (I, f"impactMining_{n:03d}", 7, .6, .01), (J, j, 0, .8, .02), (J, j, 12, .4, .1)]
                            for n, m, j in ((1, 1, "jingles_STEEL02"), (3, 3, "jingles_STEEL10"), (0, 4, "jingles_PIZZI02"), (4, 2, "jingles_PIZZI10"))]),
    # two bells, one note (240 Hz): the hour's own pitch step stays readable
    "hourReached": (1.20, [[(I, "impactBell_heavy_001", 0, 1, 0)], [(I, "impactBell_heavy_000", -8, 1, 0), (I, "impactBell_heavy_001", 0, .5, 0)]]),
    # no CC0 rooster could be had without an account: a warm rising jingle for now
    "dawnReached": (1.80, [[(J, "jingles_STEEL02", 0, 1, 0), (J, "jingles_PIZZI02", 0, .7, 0)]]),
    "nightWon": (1.50, [[(J, "jingles_PIZZI15", 0, 1, 0)], [(J, "jingles_STEEL15", 0, 1, 0)]]),
    "nightLost": (1.50, [[(J, "jingles_PIZZI14", -3, 1, 0)], [(J, "jingles_STEEL14", -3, 1, 0)], [(J, "jingles_PIZZI07", -3, 1, 0)]]),
    # the barn at night, heard now and then between the music's phrases: old wood, a door, tin and cloth, all far away (FAR)
    "nightAmbience": (1.10, one(R, "creak1", "creak2", "creak3", st=-7) + one(R, "doorClose_2", "doorClose_4", "doorOpen_1", st=-4) + one(R, "metalPot1", "metalPot3", st=-6) +
                            one(R, "clothBelt", "cloth1", st=-3) + [[(I, "impactWood_heavy_002", 0, 1, 0), (I, "impactWood_heavy_004", -2, .5, .32)], [(R, "doorOpen_2", -7, 1, 0)]]),
    # flow and UI
    "postRunAppear": (0.45, one(R, "bookFlip1", "bookFlip2")),
    "slicePlaced": (0.35, [[(I, f"impactWood_heavy_{n:03d}", -4, 1, 0), (I, f"impactPlank_medium_{n:03d}", -4, .6, .01)] for n in (0, 1, 3, 4)]),
    "uiHover": (0.12, one(U, "rollover2", "rollover3", "rollover4", "rollover5")),
    # a small wooden latch: the pack's click on its own is 0.03 s long and was easy to miss
    "uiClick": (0.14, [[(I, f"impactWood_light_{n:03d}", 7, 1, .004), (U, c, 0, .8, 0)] for n, c in ((0, "click1"), (1, "click2"), (3, "click4"), (4, "click5"))]),
    # walking to a corner of the barn and back
    "uiOpen": (0.45, [[(R, "bookOpen", 2, 1, 0), (I, "impactWood_light_001", 0, .5, 0)], [(R, "bookFlip2", 0, 1, 0), (I, "impactWood_light_003", 0, .5, 0)], [(R, "bookFlip1", 1, 1, 0), (I, "impactWood_light_000", 0, .5, 0)]]),
    "uiBack": (0.40, [[(R, "bookClose", 0, 1, 0)], [(R, "bookPlace1", 0, 1, 0), (R, "cloth1", 2, .5, 0)], [(R, "bookPlace3", -2, 1, 0), (R, "cloth3", 2, .5, 0)]]),
}
FAR = {"nightAmbience"}
DRIVE = {"bigComboBoom": 3, "hourReached": 2, "bombExploded": 4, "knock": 2.5, "ballOnWall": 2.5, "stoneOnWall": 2.5, "ballOnBall": 1.8, "bodyOnRobot": 2.2, "ballOnHold": 1.5, "stoneOnHold": 1.8, "pegBouncy": 2.5, "dangerWarning": 2}   # pushed into a soft ceiling: louder on every speaker at the same peak
SQUASH_MOST = 3
# Each layer starts at its own slam: a door or a book moves before it lands, and that made some of these up to 90 ms late (#123)
ON_THE_HIT = {"stoneOnWall", "ballOnWall", "ballOnBall"}
FLOWERBED = "Flowerbed Fields [Loop] | https://opengameart.org/content/flowerbed-fields-loop | Zane Little Music | CC0 1.0 | 2026-12-24 | `Tools/Audio/build_music.py`"
MUSIC_ROWS = [f"| `Music/{name}.ogg` | {name[:-3]} | {FLOWERBED}: {edit} |" for name, edit in (
    ("nightMusic_01", "less around 2 kHz, 1 s tail"),
    ("nightMusic_02", "tunes in another order, 2 semitones down, softer attacks, drums under it, 1 s tail"),
    ("dayMusic_01", "slowed to 0.8 like a tape, attacks taken out, softer highs, a little echo, 1 s tail"),
    ("nightTension_01", "the held notes an octave down, 90 to 700 Hz, evened out, mono, 1 s tail"),
    ("nightTension_02", "the same for nightMusic_02, two semitones lower"))] + [
    f"| `Music/nightMusic_02.ogg` | nightMusic | {NAMES[I]} — impactPunch_heavy_000 + impactSoft_heavy_001 + impactSoft_heavy_003 (the drums) | {PAGES[I]} | Kenney | CC0 1.0 | {CHECKED} | `Tools/Audio/build_music.py` |"]


def load(root, pack, name):
    hits = [f for f in glob.glob(os.path.join(root, pack, "**", name + ".ogg"), recursive=True)]
    if len(hits) != 1: sys.exit(f"{pack}/{name}: found {len(hits)} files")
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", hits[0], "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


def trim(x):
    on = np.flatnonzero(np.abs(x) > np.abs(x).max() * .01)
    return x[on[0]:on[-1] + 1]


def from_slam(x):
    """Cuts what comes before the hit itself: the first 10 ms with half the clip's loudest (lows left out), less 3 ms."""
    f = np.maximum(np.fft.rfftfreq(len(x), 1 / SR), 1)
    y = np.fft.irfft(np.fft.rfft(x) / np.sqrt(1 + (200 / f) ** 8), len(x)) ** 2
    loud = np.sqrt(np.convolve(y, np.ones(SR // 100))[SR // 100 - 1:])
    x = x[max(0, np.flatnonzero(loud > loud.max() / 2)[0] - SR * 3 // 1000):].copy()
    x[:44] *= np.linspace(0, 1, 44)
    return x


def repitch(x, semitones, wobble=0, glide=0):
    """Like a tape: higher is also shorter. `wobble` (Hz) adds a pitch wobble that dies out, the way a spring does.
    `glide` (semitones) slides the pitch by that much (negative = down), evenly, from start to end."""
    rate = 2 ** (semitones / 12)
    if glide:
        t = np.arange(int(len(x) / rate)) / (len(x) / rate)
        pos = np.cumsum(rate * 2 ** (glide * t / 12))
        return np.interp(pos[pos < len(x) - 1], np.arange(len(x)), x)
    if not wobble: return np.interp(np.arange(0, len(x) - 1, rate), np.arange(len(x)), x)
    t = np.arange(int(len(x) / rate)) / SR
    rates = rate * 2 ** ((7 * np.exp(-t * 7) * np.sin(2 * np.pi * wobble * t)) / 12)
    pos = np.cumsum(rates)
    return np.interp(pos[pos < len(x) - 1], np.arange(len(x)), x)


def far(x):
    """Heard from across the yard: the highs go, and two soft echoes come back from the barn wall."""
    f = np.fft.rfft(np.pad(x, (0, SR // 2)))
    hz = np.fft.rfftfreq(len(x) + SR // 2, 1 / SR)
    dull = np.fft.irfft(f / np.sqrt(1 + (hz / 900) ** 4))
    out = dull.copy()
    for delay, vol in ((.11, .35), (.19, .2)):
        d = int(delay * SR)
        out[d:] += dull[:-d] * vol
    return out


def loudness(x):
    """The loudest 50 ms, with the lows and extreme highs counted less, roughly as the ear does (A-weighting)."""
    n = max(len(x), SR // 20)
    f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 1)
    a = 12194 ** 2 * f ** 4 / ((f ** 2 + 20.6 ** 2) * np.sqrt((f ** 2 + 107.7 ** 2) * (f ** 2 + 737.9 ** 2)) * (f ** 2 + 12194 ** 2))
    y = np.fft.irfft(np.fft.rfft(x, n) * a, n) ** 2
    return np.sqrt(np.convolve(y, np.ones(SR // 20) / (SR // 20)).max())


def squash(x, drive):
    """Pushes the clip into a soft ceiling: the peaks round off, everything under them comes up."""
    return np.tanh(x / np.abs(x).max() * drive)


def build(root, layers, longest, distant, drive, slam):
    parts = []
    for pack, name, st, vol, delay, *wobble in layers:
        x = trim(load(root, pack, name))
        if slam: x = from_slam(x)
        x = repitch(x / np.abs(x).max(), st, *wobble) * vol
        parts.append((int(delay * SR), x))
    out = np.zeros(max(d + len(x) for d, x in parts))
    for d, x in parts: out[d:d + len(x)] += x
    if distant: out = far(out)
    if drive: out = squash(out, drive)
    out = trim(out)[:int(longest * SR)]
    # A clip that was cut needs a longer fade than one that ended by itself.
    fade = min(len(out) // 2, int(SR * (.08 if len(out) == int(longest * SR) else .02)))
    out[-fade:] *= np.linspace(1, 0, fade)
    return out / np.abs(out).max() * 10 ** (-1 / 20)


def main(root, out):
    folder = os.path.join(out, "SFX")
    os.makedirs(folder, exist_ok=True)
    old = set(os.listdir(folder))
    rows, made, seconds = [], set(), 0
    for cue, (longest, variations) in CUES.items():
        clips = [build(root, layers, longest, cue in FAR, DRIVE.get(cue), cue in ON_THE_HIT) for layers in variations]
        # Louder clips come down to the cue's middle loudness. Quieter ones are already at the -1 dBFS peak: they come up by
        # squashing their first spike, but no further than SQUASH_MOST, so that they still sound like a hit.
        middle = np.median([loudness(x) for x in clips])
        for i, x in enumerate(clips):
            for drive in np.arange(1, SQUASH_MOST, .25):
                if loudness(clips[i]) >= middle * .95: break
                clips[i] = squash(x, drive) / np.abs(squash(x, drive)).max() * 10 ** (-1 / 20)
        for i, (layers, x) in enumerate(zip(variations, clips), 1):
            name = f"{cue}_{i:02d}.wav"
            x = x * min(1, middle / loudness(x))
            with wave.open(os.path.join(folder, name), "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
                w.writeframes((x * 32767).round().astype("<i2").tobytes())
            made.add(name); seconds += len(x) / SR
            merged = {}
            for pack, f, st, vol, delay, *wobble in layers:
                merged.setdefault(pack, []).append(f + (f" ({st:+g} st{', wobble' if wobble and wobble[0] else ''}{f', slides {wobble[1]:+g} st' if len(wobble) > 1 else ''})" if st or wobble else ""))
            for pack, files in merged.items():
                rows.append(f"| `SFX/{name}` | {cue} | {NAMES[pack]} — {' + '.join(files)} | {PAGES[pack]} | Kenney | CC0 1.0 | {CHECKED} | `Tools/Audio/build_sfx.py` |")
    for name in old - made: os.remove(os.path.join(folder, name))
    # The log = the repo log's own heading and rules, then a row per clip.
    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Docs", "Audio", "licence-log.md"), encoding="utf-8") as f:
        text = f.read()
    head = text[:text.index("|---|")] + "|---|---|---|---|---|---|---|---|\n"
    with open(os.path.join(out, "licence-log.md"), "w", encoding="utf-8") as f: f.write(head + "\n".join(rows + MUSIC_ROWS) + "\n")
    print(f"{len(made)} clips, {len(rows)} log rows, {seconds:.1f} s = {seconds * 48000 * 4 / 1e6:.1f} MB once a browser decodes them")
    print("removed:", ", ".join(sorted(old - made)) or "none")


if __name__ == "__main__":
    if len(sys.argv) != 3: sys.exit(__doc__)
    main(*sys.argv[1:])
