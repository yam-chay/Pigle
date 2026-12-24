#!/usr/bin/env python3
"""How different are a cue's variations from each other? (#114)

    python3 Tools/Audio/measure_sfx.py <SFX-folder>

For each cue: length and brightness (spectral centroid) range, and the distance between every two variations — the average
difference in dB over 24 frequency bands and 10 ms steps, both clips set to the same loudness. For scale, "repitch" is the
distance between a clip and itself 0.7 semitones up, i.e. what random pitch alone gives. A pair well above it is a different
sound; a pair near it is the same sound twice.
"""
import collections, itertools, os, sys, wave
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


if __name__ == "__main__":
    if len(sys.argv) != 2: sys.exit(__doc__)
    main(sys.argv[1])
