#!/usr/bin/env python3
"""Can you hear the hits over the music in a dense chain? (#123)

    python3 Tools/Audio/measure_mix.py <AudioDefinition.cs> <SFX-folder> <music-file> [chains]

Mixes simulated 25-robot chains the way AudioDirector does (volumes, strength, voice limits, both ducks, read from the .cs file)
and measures every hit that plays, in its first 80 ms:
  over music  its level minus the music's at that moment (dB, ear-weighted, without lows: what a laptop speaker plays)
  reads       share of hits that stand at least 6 dB above the music in 4 or more of 24 frequency bands
  in the mix  the same share, 0 dB against everything else that is playing (music and all other sounds)
Peaks are of the whole mix (1.00 = full scale). With no music file ("-") only the peaks mean anything.

The chain is INVENTED: contacts every 0.12 to 0.30 s per falling ball, speeds of a 1 kg ball falling from hold to hold
(1.5 to 4.5 units/s), walls hit sideways and so more softly. Use it to compare two mixes, not as a recording of the game.
Needs ffmpeg and numpy.
"""
import collections, os, re, subprocess, sys, wave
import numpy as np

SR, WIN = 44100, 3528
EDGES = np.geomspace(100, 14000, 25)
HZ = np.fft.rfftfreq(WIN, 1 / SR)
F = np.maximum(HZ, 1)
EAR = 1 / np.sqrt(1 + (38 / F) ** 4) * np.sqrt((1 + (F / 1500) ** 4 * 10 ** .4) / (1 + (F / 1500) ** 4)) / np.sqrt(1 + (200 / F) ** 8)
GROUPS = {"metal: knock": ["knock"], "metal: ball on ball": ["ballOnBall"], "metal: robot hit": ["bodyOnRobot"], "ball on hold": ["ballOnHold"],
          "stone on wall": ["stoneOnWall"], "ball on wall": ["ballOnWall"]}


class Mix:
    def __init__(self, cs):
        with open(cs, encoding="utf-8") as f: self.code = f.read()
        self.sfx, self.music = self.number("sfxVolume", 1), self.number("musicVolume", 1)

    def number(self, name, default):
        m = re.search(rf"float {name} = ([-\d.]+)f?;", self.code)
        return float(m.group(1)) if m else default

    def cue(self, name):
        m = re.search(rf"AudioCue {name} = new AudioCue \{{(.*?)\}};", self.code)
        if not m: return None
        get = lambda n, d: float((re.search(rf"\b{n} = ([-\d.]+)f?", m.group(1)) or [0, d])[1])
        return dict(volume=get("volume", .8), detail=get("detailVolume", .6), voices=int(get("maxVoices", 3)), cooldown=get("cooldown", .03),
                    strength="followsStrength = true" in m.group(1), strengthPitch=get("strengthPitch", 1), jitter=get("pitchJitterSemitones", .7),
                    ducks="ducksOthers = true" in m.group(1), musicDuck="ducksMusic = true" in m.group(1))


def read_clips(folder):
    clips = collections.defaultdict(list)
    for f in sorted(os.listdir(folder)):
        if f.endswith(".wav"):
            with wave.open(os.path.join(folder, f)) as w: clips[f.rsplit("_", 1)[0]].append(np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768)
    return clips


def events(rng, robots=25):
    """(time, cue, strength, robots dropped so far)"""
    out = [(0, "throwRelease", 0, 0)]
    starts = np.sort(np.concatenate([[.45], .45 + rng.gamma(2.2, .55, robots - 1)]))
    for n, t in enumerate(starts):
        out.append((t, "knock", rng.uniform(2.5, 7) if n == 0 else rng.uniform(1.2, 4.5), n))
        end = t + rng.uniform(.9, 1.7); at = t
        while True:
            at += rng.uniform(.12, .30)
            if at > end: break
            v = rng.uniform(1.5, 4.5) * rng.uniform(.25, 1)
            kind = rng.choice(["ballOnHold", "ballOnBall", "ballOnWall", "bodyOnRobot"], p=[.58, .17, .17, .08])
            out.append((at, str(kind), v * (.75 if kind == "ballOnWall" else 1), n))
        out.append((end + .1, "ballLands", 0, n))
    for t in rng.uniform(.5, 2.2, 4): out.append((t, "stoneOnWall" if rng.random() < .6 else "stoneOnHold", rng.uniform(1.5, 6), 0))
    out.append((max(e[0] for e in out) + .05, "bigComboBoom", 0, robots))
    return sorted(out)


def mix_chain(mix, clips, music, rng):
    seq = events(rng)
    # what else a full wall throws in: a bomb, a bouncy peg, a split, the danger warning
    for t, cue in ((.9, "bombExploded"), (1.2, "pegBouncy"), (1.2, "pegBonus"), (1.5, "pegSplitter"), (1.5, "stoneSplit"), (2.1, "dangerWarning")):
        seq.append((t + rng.uniform(0, .3), cue, 3, 0))
    seq.sort()
    total = int((seq[-1][0] + 2.2) * SR)
    voices, playing, last, ducks, musicDucks = [], [], {}, [], []
    silent, full = mix.number("strengthSilentBelow", .4), mix.number("strengthFullAt", 6)
    quiet, weak, strong = mix.number("quietestHit", .25), mix.number("semitonesAtWeak", 1.5), mix.number("semitonesAtStrong", -2)
    for t, name, strength, n in seq:
        c = mix.cue(name)
        if c is None or name not in clips: continue
        if t - last.get(name, -9) < c["cooldown"] or sum(1 for e, m in playing if m == name and e > t) >= c["voices"]: continue
        if c["strength"] and strength < silent: continue
        share = np.clip((strength - silent) / (full - silent), 0, 1) if c["strength"] else 1
        bend = weak + (strong - weak) * share if c["strength"] else 0
        vol = c["volume"] * mix.sfx * ((quiet + (1 - quiet) * share) if c["strength"] else 1)
        rise = min(14, [0, 2, 4, 7, 9, 12, 14][min(6, n // 4)]) if name == "knock" else 0
        layers = [(name, vol, rise + bend * c["strengthPitch"] + rng.uniform(-1, 1) * c["jitter"])]
        if name + "Detail" in clips: layers.append((name + "Detail", vol * c["detail"], bend + rng.uniform(-1, 1) * 1.5))
        sound = np.zeros(0)
        for clip, v, st in layers:
            x = clips[clip][rng.integers(len(clips[clip]))]
            y = np.interp(np.arange(0, len(x) - 1, 2 ** (st / 12)), np.arange(len(x)), x) * v
            if len(y) > len(sound): sound = np.pad(sound, (0, len(y) - len(sound)))
            sound[:len(y)] += y
        last[name] = t; playing.append((t + len(sound) / SR, name))
        if c["ducks"]: ducks.append(t)
        if c["musicDuck"] or c["ducks"]: musicDucks.append((t, mix.number("musicDuckToBig", mix.number("musicDuckTo", 1)) if c["ducks"] else 1 - (1 - mix.number("musicDuckTo", 1)) * share))
        voices.append([int(t * SR), name, sound, c["ducks"]])
    sfx, time = np.zeros(total), np.arange(total) / SR
    duck = np.ones(total)
    for t in ducks:
        hold, release, to = mix.number("duckSeconds", .4), mix.number("duckReleaseSeconds", .25), mix.number("duckTo", .6)
        duck = np.minimum(duck, np.where(time < t, 1, np.where(time < t + hold, to, np.minimum(1, to + (1 - to) * (time - t - hold) / release))))
    for v in voices:
        at = v[0]; x = v[2][:total - at]
        if not v[3]: x = x * duck[at:at + len(x)]
        v[2] = x; sfx[at:at + len(x)] += x
    bed = np.zeros(total)
    if music is not None:
        want = np.ones(total)
        for t, to in musicDucks: want[int(t * SR):int((t + mix.number("musicDuckSeconds", 0)) * SR)] = np.minimum(want[int(t * SR):int((t + mix.number("musicDuckSeconds", 0)) * SR)], to)
        level, out, step = 1., np.ones(total), 735   # one 60 Hz frame
        down, up = mix.number("musicDuckAttackSeconds", .05), mix.number("musicDuckReleaseSeconds", 1)
        for i in range(0, total, step):
            level = max(want[i], level - step / SR / down) if want[i] < level else min(want[i], level + step / SR / up)
            out[i:i + step] = level
        start = rng.integers(0, len(music) - total)
        bed = music[start:start + total] * mix.music * out
    return voices, sfx, bed


def bands(x):
    p = np.abs(np.fft.rfft(np.pad(x[:WIN], (0, max(0, WIN - len(x)))))) ** 2
    return np.array([p[(HZ >= a) & (HZ < b)].sum() + 1e-9 for a, b in zip(EDGES, EDGES[1:])]), 10 * np.log10((p * EAR ** 2).sum() + 1e-9)


def main(cs, folder, song, chains=40):
    mix, clips, music = Mix(cs), read_clips(folder), None
    if song != "-":
        raw = subprocess.run(["ffmpeg", "-v", "error", "-i", song, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
        music = np.frombuffer(raw, np.float32).astype(float)
    rows, peaks, sfxPeaks = collections.defaultdict(list), [], []
    for seed in range(int(chains)):
        voices, sfx, bed = mix_chain(mix, clips, music, np.random.default_rng(seed))
        peaks.append(np.abs(sfx + bed).max()); sfxPeaks.append(np.abs(sfx).max())
        for at, name, x, _ in voices:
            if at + WIN > len(sfx): continue
            hit, level = bands(x)
            under, floor = bands(bed[at:at + WIN])
            rest = (sfx + bed)[at:at + WIN].copy(); rest[:len(x[:WIN])] -= x[:WIN]
            rows[name].append((level - floor, (hit > under * 4).sum() >= 4, (hit > bands(rest)[0]).sum() >= 4))
    print(f"music {mix.music:g}, sfx {mix.sfx:g}, {chains} chains\n{'':22}{'hits':>6}{'over music: median':>20}{'weakest 10%':>13}{'reads':>8}{'in the mix':>12}")
    extra = {n: [n] for n in ("bombExploded", "pegBouncy", "pegBonus", "pegSplitter", "stoneSplit", "dangerWarning", "bigComboBoom")}
    for label, names in {**GROUPS, **extra}.items():
        r = np.array([x for n in names for x in rows[n]], float)
        if len(r): print(f"{label:22}{len(r):6}{np.median(r[:, 0]):20.1f}{np.percentile(r[:, 0], 10):13.1f}{r[:, 1].mean():8.0%}{r[:, 2].mean():12.0%}")
    print(f"peak: median {np.median(peaks):.2f}, worst {max(peaks):.2f}; sounds alone worst {max(sfxPeaks):.2f}; chains over full scale {sum(p > 1 for p in peaks)}/{len(peaks)}")


if __name__ == "__main__":
    if len(sys.argv) not in (4, 5): sys.exit(__doc__)
    main(*sys.argv[1:])
