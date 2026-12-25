#!/usr/bin/env python3
"""Can you hear what matters? Mixes a dense chain and a quiet stretch the way AudioDirector does, and measures them (#123).

    python3 Tools/Audio/measure_mix.py <AudioDefinition.cs> <SFX-folder> <music-file> [tension-file or -] [chains]

Volumes, strength, voice limits, tiers, dips, crowd trim, pan and the line's layer are read from the .cs file (an older one, without tiers, works too:
that is how a before and an after are compared). For every sound that plays, in its first 80 ms:
  over music  its level minus the music's at that moment (dB, ear-weighted, without lows: what a laptop speaker plays)
  in the mix  its level minus everything else that is playing (dB, the same way): below about -6 it is mostly covered
  stands out  share of plays louder than everything else in 4 or more of 24 frequency bands
The peak is the louder ear in stereo, taking Unity's pan as equal power (it does not say). The quiet stretch is 30 s in which the player lets wolfbots climb: one reaches the line about every 1.6 s, a throw every 3 s.

Both scenes are INVENTED (contacts every 0.12 to 0.30 s per falling ball, a 1 kg ball at 1.5 to 4.5 units/s, walls hit sideways and more softly).
Use them to compare two mixes, not as a recording of the game. Needs ffmpeg and numpy.
"""
import collections, os, re, subprocess, sys, wave
import numpy as np

SR, WIN, FRAME = 44100, 3528, 735   # FRAME = one 60 Hz frame
EDGES = np.geomspace(100, 14000, 25)
F = np.maximum(np.fft.rfftfreq(WIN, 1 / SR), 1)
EAR = 1 / np.sqrt(1 + (38 / F) ** 4) * np.sqrt((1 + (F / 1500) ** 4 * 10 ** .4) / (1 + (F / 1500) ** 4)) / np.sqrt(1 + (200 / F) ** 8)
LINE_TO_BREACH, CLIMB = .77, .5     # units above the line where the roof is taken; units a second


class Mix:
    def __init__(self, cs):
        with open(cs, encoding="utf-8") as f: self.code = f.read()
        self.sfx, self.music = self.number("sfxVolume", 1), self.number("musicVolume", 1)
        m = re.search(r"enum MixTier \{ ([\w, ]+) \}", self.code)
        self.order = m.group(1).split(", ") if m else None
        m = re.search(r"tierSteps = \{ ([\d.f, ]+) \}", self.code)
        self.steps = [float(v.strip(" f")) for v in m.group(1).split(",")] if m else [1.]

    def number(self, name, default):
        m = re.search(rf"float {name} = ([-\d.]+)f?;", self.code)
        return float(m.group(1)) if m else default

    def cue(self, name):
        m = re.search(rf"AudioCue {name} = new AudioCue \{{(.*?)\}};", self.code)
        if not m: return None
        own = m.group(1)
        get = lambda n, d: float((re.search(rf"\b{n} = ([-\d.]+)f?", own) or [0, d])[1])
        tier = re.search(r"tier = MixTier\.(\w+)", own)
        # Before the tiers: a ducking cue was over all the others, and those were equal.
        rank = self.order.index(tier.group(1)) if tier else 0 if "ducksOthers = true" in own else 1
        return dict(volume=get("volume", .8), detail=get("detailVolume", .6), voices=int(get("maxVoices", 3)), cooldown=get("cooldown", .03), strength="followsStrength = true" in own,
                    strengthPitch=get("strengthPitch", 1), jitter=get("pitchJitterSemitones", .7), tier=rank, big=rank == 0, musicDuck="ducksMusic = true" in own)


def read_clips(folder):
    clips = collections.defaultdict(list)
    for f in sorted(os.listdir(folder)):
        if f.endswith(".wav"):
            with wave.open(os.path.join(folder, f)) as w: clips[f.rsplit("_", 1)[0]].append(np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768)
    return clips


def read_song(path):
    if path == "-": return None
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(float)


def fall(rng, t, n, out):
    """One robot knocked at t: the knock and what its ball touches on the way down. (time, cue, strength, robots so far, x: -1..1)"""
    x = rng.uniform(-.8, .8)
    end = t + rng.uniform(.9, 1.7); at = t
    while True:
        at += rng.uniform(.12, .30)
        if at > end: break
        v = rng.uniform(1.5, 4.5) * rng.uniform(.25, 1)
        kind = str(rng.choice(["ballOnHold", "ballOnBall", "ballOnWall", "bodyOnRobot"], p=[.58, .17, .17, .08]))
        x = float(np.clip(x + rng.uniform(-.25, .25), -1, 1))
        out.append((at, kind, v * (.75 if kind == "ballOnWall" else 1), n, np.sign(x) if kind == "ballOnWall" else x))
    out.append((end + .1, "ballLands", 0, n, x))


def chain_scene(rng, robots=25):
    out = [(0, "throwRelease", 0, 0, 0)]
    starts = np.sort(np.concatenate([[.45], .45 + rng.gamma(2.2, .55, robots - 1)]))
    for n, t in enumerate(starts):
        out.append((t, "knock", rng.uniform(2.5, 7) if n == 0 else rng.uniform(1.2, 4.5), n, rng.uniform(-.8, .8)))
        fall(rng, t, n, out)
    for t in rng.uniform(.5, 2.2, 4):
        wall = rng.random() < .6
        out.append((t, "stoneOnWall" if wall else "stoneOnHold", rng.uniform(1.5, 6), 0, rng.choice([-1, 1]) if wall else rng.uniform(-.8, .8)))
    # what else a full wall throws in: a bomb, a bouncy peg, a split, a breach
    for t, cue in ((.9, "bombExploded"), (1.2, "pegBouncy"), (1.2, "pegBonus"), (1.5, "pegSplitter"), (1.5, "stoneSplit"), (1.9, "breach")): out.append((t + rng.uniform(0, .3), cue, 3, 0, rng.uniform(-.8, .8)))
    out.append((max(e[0] for e in out) + .05, "bigComboBoom", 0, robots, 0))
    # one knock in five is up above the line: its prize sound
    out += [(t + .09, "highDrop", 0, n, rng.uniform(-.8, .8)) for n, t in enumerate(starts) if rng.random() < .2]
    return out, [(t0, t0 + 1.4) for t0 in rng.uniform(-1, 2, 3)]   # who is above the line, from when to when


def quiet_scene(rng, seconds=30):
    out, up = [], []
    t = 2.
    while t < seconds - 3:
        up.append([t, t + LINE_TO_BREACH / CLIMB]); t += rng.uniform(1.1, 2.1)
    for shot in np.arange(5, seconds - 3, 3.):
        out.append((shot - .6, "throwRelease", 0, 0, 0)); n = 0
        for u in up:
            if u[0] < shot < u[1]:
                u[1] = shot; out.append((shot, "knock", 5, n, rng.uniform(-.8, .8))); out.append((shot + .09, "highDrop", 0, n, rng.uniform(-.8, .8))); fall(rng, shot, n, out); n += 1
    for u in up:
        if u[1] - u[0] > LINE_TO_BREACH / CLIMB - .01: out.append((u[1], "breach", 0, 0, 0)); out.append((u[1] + .4, "stoneStolen", 0, 0, 0))
    return out, up


def approach(v, to, seconds, dt): return to if seconds <= 0 else min(to, v + dt / seconds) if v < to else max(to, v - dt / seconds)


def play(mix, clips, scene, rng, seconds, music=None, tension=None, start=0):
    """Returns the voices (start sample, cue, sound at the volume it played with, pan) and the music, all mono."""
    num = mix.number
    tiered = mix.order is not None
    events, up = scene
    events = sorted(events)
    line_event = [(u[0], "dangerWarning", 0, 0, 0) for u in up if u[0] >= 0] if not tiered else []   # before: one per wolfbot crossing it
    events = sorted(events + line_event)
    frames, dt = int(seconds * 60), 1 / 60
    gain, hold = np.ones(5), [(1., -9.)] * 5
    gains, dip, level = np.ones((frames, 5)), np.ones(frames), np.zeros(frames)
    voices, playing, last, m, mhold, near_at, k = [], [], {}, 1., (1., -9.), -99., 0
    silent, full, quiet, weak, strong = num("strengthSilentBelow", .4), num("strengthFullAt", 6), num("quietestHit", .25), num("semitonesAtWeak", 1.5), num("semitonesAtStrong", -2)
    for f in range(frames):
        now = f * dt
        crowd, near = 0, False
        if tiered:
            for a, b in up:
                y = (now - a) * CLIMB
                if now < b and y > -num("tensionReach", 1.5): crowd += min(1, 1 + y / num("tensionReach", 1.5)); near |= y >= 1 - .075 - num("urgentBelowRoof", .7)
            to = min(1, crowd / num("tensionFullAt", 5))
            lev = level[f - 1] if f else 0
            level[f] = approach(lev, to, num("tensionRiseSeconds", 3) if to > lev else num("tensionFallSeconds", 4), dt)
        due = []
        while k < len(events) and events[k][0] <= now: due.append(events[k]); k += 1
        if near:
            if now - near_at >= num("urgentGapSeconds", 15):
                due.append((now, "dangerWarning", 0, 0, 0)); near_at = now
        for t, name, strength, n, x in due:
            c = mix.cue(name)
            if c is None: continue   # an older mix may not have this cue
            if name not in clips: sys.exit(f"no clips for {name}: give the complete SFX folder, a delivery holds only what changed")
            copies = sum(1 for e, other in playing if other == name and e > now)
            if now - last.get(name, -9) < c["cooldown"] or copies >= c["voices"]: continue
            if c["strength"] and strength < silent: continue
            share = float(np.clip((strength - silent) / (full - silent), 0, 1)) if c["strength"] else 1
            bend = weak + (strong - weak) * share if c["strength"] else 0
            vol = c["volume"] * mix.sfx * ((quiet + (1 - quiet) * share) if c["strength"] else 1)
            if tiered:
                vol *= num("crowdTrim", 1) ** copies
                if c["tier"] >= 3 and vol * gain[c["tier"]] < num("dropBelow", 0) * mix.sfx: continue
            rise = min(14, [0, 2, 4, 7, 9, 12, 14][min(6, n // 4)]) if name == "knock" else 0
            layers = [(name, vol, rise + bend * c["strengthPitch"] + rng.uniform(-1, 1) * c["jitter"])]
            if name + "Detail" in clips: layers.append((name + "Detail", vol * c["detail"], bend + rng.uniform(-1, 1) * 1.5))
            sound = np.zeros(0)
            for clip, v, st in layers:
                s = clips[clip][rng.integers(len(clips[clip]))]
                y = np.interp(np.arange(0, len(s) - 1, 2 ** (st / 12)), np.arange(len(s)), s) * v
                if len(y) > len(sound): sound = np.pad(sound, (0, len(y) - len(sound)))
                sound[:len(y)] += y
            last[name] = now; playing.append((now + len(sound) / SR, name))
            for u in range(c["tier"] + 1, 5):
                if tiered: to, held = 1 + (mix.steps[min(u - c["tier"], len(mix.steps)) - 1] * (num("boomDeepensTo", 1) if name == "bigComboBoom" else 1) - 1) * share, num("momentHoldSeconds", .4) if c["big"] else num("tierHoldSeconds", .08)
                elif c["big"]: to, held = num("duckTo", .6), num("duckSeconds", .4)
                else: break
                if now < hold[u][1] and hold[u][0] < to: continue
                hold[u] = (to, now + held)
            if c["big"] or c["musicDuck"]:
                to = num("musicDuckToBig", 1) if c["big"] else 1 - (1 - num("musicDuckTo", 1)) * share
                mhold = (min(mhold[0], to) if now < mhold[1] else to, now + num("musicDuckSeconds", 0))
            voices.append([f * FRAME, name, sound, x if not c["big"] else 0, c["tier"]])
        for u in range(5):
            to = hold[u][0] if now < hold[u][1] else 1
            gain[u] = approach(gain[u], to, (num("tierAttackSeconds", .001) if tiered else .001) if to < gain[u] else num("tierReleaseSeconds", .25) if tiered else num("duckReleaseSeconds", .25), dt)
        gains[f] = gain
        to = mhold[0] if now < mhold[1] else 1
        m = approach(m, to, num("musicDuckAttackSeconds", .05) if to < m else num("musicDuckReleaseSeconds", 1.2), dt)
        dip[f] = m
    total = frames * FRAME; at = np.arange(total) / FRAME; grid = np.arange(frames)
    curves = [np.interp(at, grid, gains[:, u]) for u in range(5)]
    for v in voices:
        v[2] = v[2][:total - v[0]]; v[2] = v[2] * curves[v[4]][v[0]:v[0] + len(v[2])]
    bed = np.zeros(total)
    if music is not None:
        bed = music[start:start + total] * mix.music
        if tension is not None and tiered: bed = bed + tension[start:start + total] * mix.music * num("tensionVolume", 0) * np.interp(at, grid, level)
        bed = bed * np.interp(at, grid, dip)
    return voices, bed, dip, level


def bands(x):
    p = np.abs(np.fft.rfft(np.pad(x[:WIN], (0, max(0, WIN - len(x)))))) ** 2
    return np.array([p[(F >= a) & (F < b)].sum() + 1e-9 for a, b in zip(EDGES, EDGES[1:])]), 10 * np.log10((p * EAR ** 2).sum() + 1e-9)


def mixdown(mix, voices, bed, stereo=False):
    """Everything together. In stereo each sound sits where it happened (Unity's equal-power pan)."""
    amount = mix.number("panAmount", 0) if mix.order else mix.number("panAmount", 0) * 2.2 / (4.8 * 16 / 9)   # before: by the screen's width
    out = np.zeros((2, len(bed))) + bed if stereo else bed.copy()
    for at, name, x, pan, _ in voices:
        if stereo:
            a = (pan * amount + 1) * np.pi / 4
            out[0, at:at + len(x)] += x * np.cos(a) * 2 ** .5; out[1, at:at + len(x)] += x * np.sin(a) * 2 ** .5
        else: out[at:at + len(x)] += x
    return out


def measure(mix, voices, bed, rows):
    whole = mixdown(mix, voices, bed)
    for at, name, x, *_ in voices:
        if at + WIN > len(whole): continue
        hit, level = bands(x)
        rest = whole[at:at + WIN].copy(); rest[:len(x[:WIN])] -= x[:WIN]
        others, covered = bands(rest)
        rows[name].append((level - bands(bed[at:at + WIN])[1], level - covered, (hit > others).sum() >= 4))
    return np.abs(mixdown(mix, voices, bed, stereo=True)).max()


def table(rows, per=1):
    print(f"{'':16}{'plays':>7}{'over music':>12}{'in the mix':>12}{'stands out':>12}")
    for name, r in sorted(rows.items(), key=lambda kv: -np.median([x[0] for x in kv[1]])):
        r = np.array(r, float)
        print(f"{name:16}{len(r) / per:7.1f}{np.median(r[:, 0]):12.1f}{np.median(r[:, 1]):12.1f}{r[:, 2].mean():12.0%}")


def climbers(rng, low, high, seconds=60):
    """Nobody is knocked off: one reaches the line every low to high seconds and breaches."""
    up, t = [], 2.
    while t < seconds: up.append([t, t + LINE_TO_BREACH / CLIMB]); t += rng.uniform(low, high)
    return [], up


def main(cs, folder, song, layer="-", chains=100):
    mix, clips, music, tension = Mix(cs), read_clips(folder), read_song(song), read_song(layer)
    chains = int(chains)
    rows, peaks, dips = collections.defaultdict(list), [], []
    for seed in range(chains):
        rng = np.random.default_rng(seed)
        voices, bed, dip, _ = play(mix, clips, chain_scene(rng), rng, 8, music, tension, int(rng.integers(0, 90 * SR)))
        peaks.append(measure(mix, voices, bed, rows)); dips.append(dip[:240].mean())
    print(f"A DENSE CHAIN: 25 robots, {chains} times (plays = per chain)"); table(rows, chains)
    print(f"peak: median {np.median(peaks):.2f}, worst {max(peaks):.2f}, over full scale {sum(p > 1 for p in peaks)}/{chains}; the music sits at {np.mean(dips):.0%} during the chain\n")
    rows, peaks, dips, layers, loud = collections.defaultdict(list), [], [], [], []
    many = max(1, chains // 5)
    for seed in range(many):
        rng = np.random.default_rng(1000 + seed)
        voices, bed, dip, level = play(mix, clips, quiet_scene(rng), rng, 30, music, tension, int(rng.integers(0, 70 * SR)))
        measure(mix, voices, bed, rows); dips.append(dip.mean()); layers.append(level.mean())
        warn = sum(len(v[2]) for v in voices if v[1] == "dangerWarning") / SR
        peaks.append(sum(v[1] == "dangerWarning" for v in voices)); loud.append(warn)
    print(f"A QUIET STRETCH: 30 s of letting them climb, {many} times"); table(rows, many)
    print(f"warnings in 30 s: {np.mean(peaks):.1f}, sounding {np.mean(loud) / 30:.0%} of the time; the music sits at {np.mean(dips):.0%}; the line's layer averages {np.mean(layers):.0%}")

    for low, high in ((1.1, 2.1), (4, 6), (7, 9)):
        found = [sum(v[1] == "dangerWarning" for v in play(mix, clips, climbers(np.random.default_rng(k), low, high), np.random.default_rng(k), 60)[0]) for k in range(10)]
        print(f"a breach every {low} to {high} s for a minute: {np.mean(found):.1f} warnings")
    if tension is not None:
        loud = lambda x: np.mean([10 ** (bands(x[i:i + WIN])[1] / 10) for i in range(0, 60 * SR, SR // 2)])
        print(f"the line's layer when full: {10 * np.log10(loud(tension) / loud(music)) + 20 * np.log10(mix.number('tensionVolume', 0)):.1f} dB against the tune, ear-weighted")


if __name__ == "__main__":
    if not 4 <= len(sys.argv) <= 6: sys.exit(__doc__)
    main(*sys.argv[1:])
