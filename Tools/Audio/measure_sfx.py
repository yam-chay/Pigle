#!/usr/bin/env python3
"""How different are a cue's variations from each other? (#114)

    python3 Tools/Audio/measure_sfx.py <SFX-folder>

For each cue: length and brightness (spectral centroid) range, and the distance between every two variations — the average
difference in dB over 24 frequency bands and 10 ms steps, both clips set to the same loudness. For scale, "repitch" is the
distance between a clip and itself 0.7 semitones up, i.e. what random pitch alone gives. A pair well above it is a different
sound; a pair near it is the same sound twice.

Then each cue's loudness in the game (dB, K-weighted as in broadcast loudness, loudest 200 ms, full-strength hit, the volumes
seeded in AudioDefinition.cs, before the SFX bus), quietest and loudest clip, loudest cue first; and the same without
everything under 200 Hz, about what a laptop or phone speaker plays.
"""
import collections, itertools, os, re, sys, wave
import numpy as np

SR, HOP, WIN = 44100, 441, 1024
EDGES = np.geomspace(80, 16000, 25)
HZ = np.fft.rfftfreq(WIN, 1 / SR)
BANDS = np.array([(HZ >= a) & (HZ < b) if ((HZ >= a) & (HZ < b)).any() else np.abs(HZ - (a + b) / 2) == np.abs(HZ - (a + b) / 2).min() for a, b in zip(EDGES, EDGES[1:])], float)


def read(path):
    with wave.open(path) as w: return np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768


def picture(x, frames):
    x = np.pad(x / np.sqrt((x ** 2).sum()), (WIN // 2, frames * HOP + WIN))
    s = np.array([np.abs(np.fft.rfft(x[i * HOP:i * HOP + WIN] * np.hanning(WIN))) ** 2 for i in range(frames)]) @ BANDS.T
    db = 10 * np.log10(s + 1e-12)
    return np.maximum(db, db.max() - 50)   # quieter than 50 dB below the peak isn't heard


def distance(a, b):
    n = max(len(a), len(b)) // HOP + 1
    pa, pb = picture(a, n), picture(b, n)
    heard = np.maximum(pa - pa.max(), pb - pb.max()) > -40
    return np.abs((pa - pa.max()) - (pb - pb.max()))[heard].mean()


def centroid(x):
    s = np.abs(np.fft.rfft(x)) ** 2
    return (s * np.fft.rfftfreq(len(x), 1 / SR)).sum() / s.sum()


def loudness(x, lowest=0):
    n = max(len(x), SR // 5) * 2
    f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 1)
    k = 1 / np.sqrt(1 + (38 / f) ** 4) * np.sqrt((1 + (f / 1500) ** 4 * 10 ** .4) / (1 + (f / 1500) ** 4))
    if lowest: k = k / np.sqrt(1 + (lowest / f) ** 8)
    y = np.fft.irfft(np.fft.rfft(x, n) * k, n) ** 2
    return 10 * np.log10(np.convolve(y, np.ones(SR // 5) / (SR // 5)).max())


def levels(cues):
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Piglings", "Scripts", "Definitions", "AudioDefinition.cs")
    with open(path, encoding="utf-8") as f: code = f.read()
    rows = []
    for cue, clips in cues.items():
        own = re.search(rf"AudioCue {cue.replace('Detail', '')} = new AudioCue \{{(.*?)\}};", code).group(1)
        get = lambda name, default: float((re.search(rf"\b{name} = ([\d.]+)f?", own) or [0, default])[1])
        volume = 20 * np.log10(get("volume", .8) * (get("detailVolume", .6) if cue.endswith("Detail") else 1))
        full, small = [loudness(x) + volume for x in clips], [loudness(x, 200) + volume for x in clips]
        rows.append((np.median(full), f"{cue:20}{min(full):8.1f}{max(full):7.1f}{min(small):12.1f}{max(small):7.1f}"))
    print(f"\n{'cue':20}{'in the game':>15}{'no lows':>19}")
    for _, line in sorted(rows, reverse=True): print(line)


def main(folder):
    cues = collections.defaultdict(list)
    for f in sorted(os.listdir(folder)):
        if f.endswith(".wav"): cues[f.rsplit("_", 1)[0]].append(read(os.path.join(folder, f)))
    print(f"{'cue':20}{'clips':>5}{'length s':>13}{'brightness Hz':>15}{'repitch':>9}{'closest pair':>16}{'average':>9}")
    for cue, clips in cues.items():
        up = [np.interp(np.arange(0, len(x) - 1, 2 ** (.7 / 12)), np.arange(len(x)), x) for x in clips]
        base = np.mean([distance(x, y) for x, y in zip(clips, up)])
        pairs = {(i + 1, j + 1): distance(clips[i], clips[j]) for i, j in itertools.combinations(range(len(clips)), 2)}
        c, n = [centroid(x) for x in clips], [len(x) / SR for x in clips]
        low = min(pairs, key=pairs.get) if pairs else None
        print(f"{cue:20}{len(clips):5}{min(n):8.2f}-{max(n):.2f}{min(c):10.0f}-{max(c):<5.0f}{base:8.1f}" +
              (f"{pairs[low]:10.1f} {low[0]:02d}/{low[1]:02d}{np.mean(list(pairs.values())):9.1f}" if pairs else "") +
              "".join(f"  same? {a:02d}/{b:02d}" for (a, b), d in pairs.items() if d < 1.25 * base))
    levels(cues)


if __name__ == "__main__":
    if len(sys.argv) != 2: sys.exit(__doc__)
    main(sys.argv[1])
