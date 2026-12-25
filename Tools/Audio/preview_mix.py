#!/usr/bin/env python3
"""A listening file: the same simulated scenes with an old mix and a new one, one after the other (#123).

    python3 Tools/Audio/preview_mix.py <old AudioDefinition.cs> <old SFX> <new AudioDefinition.cs> <new SFX> <Music-folder> <out.mp3>

One soft click = before, two = after. Both halves use the same events and the same place in the tune, at the volumes the game plays them;
only the whole file is raised, by one number. The scenes are measure_mix.py's: invented, not a recording of the game. Prints the list of times.
"""
import subprocess, sys
import numpy as np
from measure_mix import Mix, SR, chain_scene, mixdown, play, quiet_scene, read_clips, read_song


def main(oldCs, oldSfx, newCs, newSfx, music, target):
    sides = [("before", Mix(oldCs), read_clips(oldSfx)), ("after", Mix(newCs), read_clips(newSfx))]
    parts, marks = [], []

    def add(x, name):
        if name: marks.append((sum(p.shape[1] for p in parts) / SR, name))
        parts.append(x)

    def scene(title, make, seed, seconds, tune, start):
        song, layer = read_song(f"{music}/nightMusic_0{tune}.ogg"), read_song(f"{music}/nightTension_0{tune}.ogg")
        for n, (label, mix, clips) in enumerate(sides, 1):
            tick = np.zeros((2, int(.9 * SR))); c = sides[1][2]["uiClick"][0] * .25
            for k in range(n): tick[:, int((.35 + k * .18) * SR):][:, :len(c)] += c
            add(tick, None)
            voices, bed, *_ = play(mix, clips, make(np.random.default_rng(seed)), np.random.default_rng(seed + 1), seconds, song, layer, int(start * SR))
            x = mixdown(mix, voices, bed, stereo=True)
            fade = int(.5 * SR); x[:, :int(.05 * SR)] *= np.linspace(0, 1, int(.05 * SR)); x[:, -fade:] *= np.linspace(1, 0, fade)
            add(x, f"{title}, {label}")

    scene("letting them climb to the line", lambda r: quiet_scene(r, 19), 1003, 19, 1, 8)
    scene("a chain of 25", chain_scene, 3, 7.5, 1, 30)
    scene("a chain of 25, night tune 2", chain_scene, 8, 7.5, 2, 30)
    _, mix, clips = sides[1]
    show = np.zeros((2, int(8 * SR)))
    for at, name in ((.3, "dangerWarning"), (2.3, "highDrop"), (3.6, "highDrop"), (5, "pegBouncy"), (6.3, "bombExploded")):
        y = clips[name][int(at) % len(clips[name])] * mix.cue(name)["volume"] * mix.sfx; i = int(at * SR); y = y[:show.shape[1] - i]; show[:, i:i + len(y)] += y
    add(show, "alone: the breach warning, a high wolfbot knocked off (twice), the bouncy peg, the bomb")
    whole = np.concatenate(parts, 1); up = .95 / np.abs(whole).max()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-", "-metadata", "title=Piglings mix, before and after: a simulation", "-b:a", "160k", target],
                   input=(whole * up).T.astype("<f4").tobytes(), check=True)
    for t, name in marks: print(f"{int(t // 60)}:{t % 60:04.1f}  {name}")
    print(f"{whole.shape[1] / SR:.1f} s, raised by {20 * np.log10(up):.1f} dB")


if __name__ == "__main__":
    if len(sys.argv) != 7: sys.exit(__doc__)
    main(*sys.argv[1:])
