#!/usr/bin/env python3
"""Builds the night and morning music from one CC0 track, Flowerbed Fields [Loop] by Zane Little Music (#123).

    python3 Tools/Audio/build_music.py <flowerbed_fields.ogg> <unzipped-packs-folder> <output-folder>

Until more CC0 tracks can be downloaded, one track makes three arrangements. They are edits: nothing is generated, no new melody is written.
  nightMusic_01  the track as it is, with room made around 2 kHz, where the hits live
  nightMusic_02  darker: second tune first, two semitones down, the plucked attacks softened, low war drums (Kenney hits) under it
  nightTension_01, _02  the low layer of each night tune, for the warning line (#123): its own held notes an octave down, no attacks,
                 only 90 to 700 Hz. The game plays it along with the tune and swells it with how many wolfbots are up there
  dayMusic_01    the morning: played at 0.8 speed, so slower and lower, like a tape, attacks taken out, soft highs, a little room

Every file ends with TAIL seconds of its own opening. The game starts the next pass when the tail begins and fades across it, so a clip that
starts a little late (compressed clips do on the Web) leaves no hole. AudioDefinition's Music Tail Seconds must be the same number.
Needs ffmpeg with rubberband, numpy and scipy.
"""
import os, subprocess, sys
import numpy as np
from scipy.ndimage import median_filter
from scipy.signal import istft, stft
from build_sfx import I, load, repitch, trim

SR, TAIL = 44100, 1.0
BEAT = 60 / 145
BAR = 4 * BEAT
NIGHT_LUFS, DAY_LUFS, TENSION_LUFS = -19, -22, -19


def ffmpeg(x, *args):
    return subprocess.run(["ffmpeg", "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", *args], input=x.T.astype("<f4").tobytes(), capture_output=True, check=True)


def read(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "2", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, "<f4").astype(float).reshape(-1, 2).T


def around(x, work, pad=SR):
    """Runs an effect on the loop with its own end before it and its own start after it, so the seam stays seamless."""
    return work(np.concatenate([x[:, -pad:], x, x[:, :pad]], 1))[:, pad:pad + x.shape[1]]


def held_notes(x):
    """The sustained notes without their attacks (median filters over time and over frequency)."""
    def one(ch):
        _, _, s = stft(ch, SR, nperseg=4096, noverlap=3072)
        p = np.abs(s)
        held, struck = median_filter(p, (1, 21)) ** 2, median_filter(p, (31, 1)) ** 2
        mask = held / (held + struck + 1e-12)
        return istft(s * mask, SR, nperseg=4096, noverlap=3072)[1][:len(ch)]
    return np.array([one(ch) for ch in x])


def shape(x, curve):
    """A tone control: `curve` gives the gain (ratio) at each frequency. Done on the whole loop at once, so it wraps around too."""
    hz = np.fft.rfftfreq(x.shape[1], 1 / SR)
    return np.fft.irfft(np.fft.rfft(x) * curve(np.maximum(hz, 1)), x.shape[1])


def dip(hz, at, octaves, db):
    return 10 ** (db / 20 * np.exp(-.5 * (np.log2(hz / at) / octaves) ** 2))


def drums(packs, bars):
    """Low hits only (under 300 Hz), so they never cover the tin, wood and stone of the game."""
    n = int(round(bars * BAR * SR))
    out = np.zeros(n)
    kit = {}
    for drum, name, st in (("low", "impactPunch_heavy_000", -9), ("mid", "impactSoft_heavy_001", -4), ("high", "impactSoft_heavy_003", 1)):
        x = trim(load(packs, I, name))
        kit[drum] = repitch(x / np.abs(x).max(), st)
    pattern = [(0, "low", 1), (1.5, "low", .6), (2, "mid", .7), (3, "high", .5), (3.5, "high", .7)], [(0, "low", 1), (1, "mid", .4), (2, "mid", .8), (2.5, "low", .6), (3, "high", .6), (3.25, "high", .4), (3.5, "high", .8)]
    for bar in range(bars):
        for beat, drum, vol in pattern[bar % 2 if bar % 8 != 7 else 1]:
            at, x = int((bar * 4 + beat) * BEAT * SR), kit[drum] * vol
            idx = (at + np.arange(len(x))) % n
            np.add.at(out, idx, x)
    out = np.fft.irfft(np.fft.rfft(out) / np.sqrt(1 + (np.maximum(np.fft.rfftfreq(n, 1 / SR), 1) / 260) ** 6), n)
    return out / np.abs(out).max()


def lufs(x):
    info = subprocess.run(["ffmpeg", "-hide_banner", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", "-af", "ebur128", "-f", "null", "-"], input=x.T.astype("<f4").tobytes(), capture_output=True, check=True).stderr.decode()
    return float(info.rsplit("I:", 1)[1].split("LUFS")[0])


def write(out, name, x, level, mono=False):
    x = x * 10 ** ((level - lufs(x)) / 20)
    peak = np.abs(x).max()
    if peak > .9: x = np.tanh(x / .9) * .9   # rounds the few peaks, never a hard clip
    x = np.concatenate([x, x[:, :int(TAIL * SR)]], 1)
    path = os.path.join(out, "Music", name + ".ogg")
    # -bitexact: no encoder tag, and the same bytes from the same input
    ffmpeg(x, *(["-ac", "1"] if mono else []), "-c:a", "libvorbis", "-q:a", "1" if mono else "3", "-bitexact", "-map_metadata", "-1", "-y", path)
    print(f"{name}: {x.shape[1] / SR:.2f} s with its tail, {lufs(x):.1f} LUFS, peak {np.abs(x).max():.2f}, {os.path.getsize(path) / 1e6:.2f} MB")


def main(song, packs, out):
    os.makedirs(os.path.join(out, "Music"), exist_ok=True)
    x = read(song)
    n = int(round(64 * BAR * SR))
    if abs(x.shape[1] - n) > 200: sys.exit(f"expected 64 bars at 145 BPM ({n} samples), got {x.shape[1]}")
    x = np.pad(x, ((0, 0), (0, max(0, n - x.shape[1]))))[:, :n]
    held = around(x, held_notes)
    struck = x - held
    room = lambda hz: dip(hz, 2200, 1.0, -5)

    write(out, "nightMusic_01", shape(x, room), NIGHT_LUFS)

    part = n // 4
    soft = held + struck * .45
    order = np.concatenate([soft[:, k * part:(k + 1) * part] for k in (1, 0, 3, 2)], 1)
    order = np.pad(order, ((0, 0), (0, n - order.shape[1])))
    def lower(y, semitones=-2):
        raw = ffmpeg(y, "-af", f"rubberband=pitch={2 ** (semitones / 12)}:pitchq=quality", "-f", "f32le", "-").stdout
        z = np.frombuffer(raw, "<f4").astype(float).reshape(-1, 2).T
        return np.pad(z, ((0, 0), (0, max(0, y.shape[1] - z.shape[1]))))[:, :y.shape[1]]
    dark = shape(around(order, lower), lambda hz: room(hz) / np.sqrt(1 + (hz / 5000) ** 2))
    beat = drums(packs, 64)
    write(out, "nightMusic_02", dark / np.abs(dark).max() + beat * .55, NIGHT_LUFS)

    order_held = np.pad(np.concatenate([held[:, k * part:(k + 1) * part] for k in (1, 0, 3, 2)], 1), ((0, 0), (0, n - 4 * part)))
    low = lambda hz: 1 / np.sqrt(1 + (hz / 550) ** 6) / np.sqrt(1 + (90 / hz) ** 8)
    for name, notes, down in (("nightTension_01", held, -12), ("nightTension_02", order_held, -14)):
        # squashed gently, so it is an even bed and not a second melody
        x = shape(around(shape(around(notes, lambda y: lower(y, down)), low), lambda y: y), low)
        size = np.sqrt(np.convolve((x ** 2).mean(0), np.ones(SR // 2) / (SR // 2), "same")) + 1e-3 * np.abs(x).max()
        write(out, name, np.repeat((x / size ** .6).mean(0, keepdims=True), 2, 0), TENSION_LUFS, mono=True)

    calm = held + struck * .12
    slow = .8   # tape speed: 116 BPM, 3.9 semitones down
    m = int(round(n / slow))
    at = np.arange(m) * slow
    calm = np.array([np.interp(at, np.arange(n + 1), np.append(ch, ch[0])) for ch in calm])
    calm = shape(calm, lambda hz: 1 / np.sqrt(1 + (hz / 1800) ** 2))
    for delay, vol in ((.13, .30), (.29, .20), (.47, .12)): calm = calm + np.roll(calm, int(delay * SR), 1)[::-1] * vol   # a small room, left and right swapped
    write(out, "dayMusic_01", calm, DAY_LUFS)


if __name__ == "__main__":
    if len(sys.argv) != 4: sys.exit(__doc__)
    main(*sys.argv[1:])
