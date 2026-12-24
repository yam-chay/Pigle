# Sound sources — free / CC0 only (#109)

Rules (audio team, P-audio-001): **CC0 or equivalent only** — no attribution-required (CC-BY), no non-commercial, no
unclear terms. **No generated audio** until Yam connects a generator (Suno, later). Every file that enters the repo gets a
row in `licence-log.md` **in the same commit**. No row, no sound.

## What was verified from the cloud (2026-12-24)

The cloud session's network can't open kenney.nl, freesound.org or opengameart.org (blocked by the session's network
settings), so licences there were checked only through secondary pages and search. **The local half re-checks each
licence on the page itself before downloading** and writes what it saw in the log.

| Source | Licence | Verified how | Use |
|---|---|---|---|
| **Kenney** audio packs (kenney.nl/assets) | CC0 1.0 (public domain) | secondary: a CC0 roundup lists Impact Sounds (130), Interface Sounds (100), RPG Audio (50), Digital Audio (60), UI Audio (50), Sci-fi Sounds (70), Music Jingles — all CC0; Kenney's own pages not reachable from cloud | **first choice** — re-check the "License: Creative Commons CC0" line on each pack page |
| **Sonniss GDC bundles** (sonniss.com/gameaudiogdc) | Sonniss GDC licence: royalty-free, commercial, no attribution, unlimited projects; **no redistribution as sound files** (alone, edited, or in a pack); no AI training | read on sonniss.com/gameaudiogdc (FAQ), full licence at sonniss.com/gdc-bundle-license | allowed ("CC0 or equivalent" for shipping in the game). Because of the no-redistribution term, **only the trimmed clips we use go in the repo, never the bundle**, and the repo must stay private while it holds them — say so in the log's notes |
| **Freesound** (freesound.org) | per sound — only the **"Creative Commons 0"** badge counts | not reachable from cloud | use the CC0 filter; many popular uploaders (e.g. InspectorJ) are **CC-BY → not allowed** |
| **OpenGameArt** (opengameart.org) | per entry, often several licences | not reachable from cloud | use only entries that list **CC0**; an entry that lists CC-BY *and* CC0 may be taken under CC0 |

## Where each sound comes from (candidates, in order of preference)

Kenney file names below are the pack's naming as remembered — confirm in the download.
File names: `<cue>_NN.wav` or `.ogg` (e.g. `knock_01.wav`) in `Assets/_Piglings/Audio/SFX/`, music `nightLoop.wav` in
`Assets/_Piglings/Audio/Music/`. `Piglings ▸ Audio ▸ 3. Fill cue clips` assigns them by name.

| Cue (P) | 1st choice | Fallback |
|---|---|---|
| `throwRelease` (1) | Kenney **RPG Audio** — the cloth / swing whooshes | Kenney Impact Sounds; Sonniss "whoosh" folders |
| `knock` (1) | Kenney **Impact Sounds** — `impactMetal_*` (light / medium / heavy) layered with `impactPlank_*` for the grip crack (sox mix, see edits) | Sonniss metal impact folders (tin, can, sheet metal) |
| `stoneOnHold` (1) | Kenney Impact Sounds — `impactWood_light_*` | Freesound CC0 search "stone on wood" |
| `ballOnHold` (1) | Kenney Impact Sounds — `impactGeneric_light_*`, high-passed and short | Kenney Interface Sounds `tick_*` |
| `ballOnBall` (2) | Kenney Impact Sounds — `impactMetal_light_*` | Kenney Digital Audio short blips (too synthetic — last resort) |
| `ballOnWall` (2) | Kenney Impact Sounds — `impactPlank_medium_*` | Sonniss wood knocks |
| `stoneOnWall` (2) | Kenney Impact Sounds — `impactPlank_heavy_*` / `footstep_*` on wood | — |
| `bodyOnRobot` (3) | Kenney Impact Sounds — `impactMetal_heavy_*`, pitched down | — |
| `ballLands` (2) | Kenney Impact Sounds — `impactSoft_*` / `footstep_grass_*` | Kenney RPG Audio footsteps |
| `robotSwept` (3) | Kenney RPG Audio — chain / metal latch rattles | — |
| `pegPlain` (2) | Kenney Impact Sounds — `impactWood_medium_*` | — |
| `pegBouncy` (1) | Kenney **Digital Audio** / Interface Sounds — a "boing"-like rise; or a Freesound CC0 "boing" / "spring" | layer a wood hit with a short pitch-up (sox `pitch`) |
| `pegSplitter` (2) | Kenney Impact Sounds — `impactBell_*` / Interface Sounds `glass_*` | — |
| `stoneSplit` (2) | Kenney Impact Sounds — `impactGlass_*` + RPG Audio pebbles | Freesound CC0 "gravel scatter" |
| `bombExploded` (1) | Kenney **Sci-fi Sounds** / Impact Sounds — `explosionCrunch_*`, low-passed for a cartoon boom | Sonniss explosion folders (trim ≤ 1.2 s) |
| `pegRecharged` (3) | Kenney Sci-fi Sounds — short fizz / `forceField_*` | Freesound CC0 "fuse" |
| `pegThrow` (2) | same family as `throwRelease`, lighter | — |
| `pegPlaced` (2) | Kenney Impact Sounds — `impactWood_heavy_*` | — |
| `pegMerged` (2) | `pegPlaced` + Kenney **Music Jingles** single note / Interface Sounds `confirmation_*` | — |
| `dangerWarning` (1) | Kenney Interface Sounds — `error_*` / Digital Audio two-tone; must be unlike every other cue | Sonniss alarm, very short |
| `breach` (2) | Kenney Impact Sounds metal + RPG Audio creak | — |
| `stoneStolen` (2) | Kenney RPG Audio — item pickup / cloth | — |
| `stoneAdded` (2) | Kenney Impact Sounds — `impactPlate_light_*` (stone on stones) | — |
| `comboMilestone` (1) | Kenney **Music Jingles** — the shortest rising stinger | Interface Sounds `confirmation_*` |
| `bigComboBoom` (1) | Sonniss deep boom / cinematic hit, trimmed to ~1.5 s + Kenney Music Jingles sparkle tail | Kenney explosion layered an octave down (sox) |
| `hourReached` (1) | Kenney Music Jingles — a single bell / chime note (one note, pitched per hour in code) | Kenney Impact Sounds `impactBell_*` |
| `dawnReached` (1) | a **CC0 rooster crow** (Freesound, CC0 badge only) + Kenney Music Jingles warm swell | Sonniss farm-animal folders |
| `nightWon` / `nightLost` (2) | Kenney **Music Jingles** — one "win" and one "lose" jingle in the same instrument family | — |
| `postRunAppear` (2) | Kenney Interface Sounds — `maximize_*` / paper swish | — |
| `slicePlaced` (3) | Kenney Impact Sounds — `impactWood_heavy_*` | — |
| `uiHover` / `uiClick` (3 / 2) | Kenney **UI Audio** — `rollover*` / `click*` (or Interface Sounds `click_*`) | — |
| `nightLoop` music (1) | OpenGameArt — a **CC0** farm / folk loop (search "banjo loop", "farm loop"; candidates to check: "Windle Pixel and his banjo buddies (looping)", "Village life was hard (looping)", "Flowerbed fields loop" — **take only if the entry lists CC0**) | Kenney Music Jingles can't loop; Sonniss has no music. If nothing CC0 fits, leave the music empty and say so in #114 — don't take a CC-BY track |

## Edits (keep them redoable)

Keep the untouched downloads in `Assets/_Piglings/Audio/Source~/` (Unity ignores folders ending in `~`, so they never
reach a build). Sonniss originals must not be committed at all (no redistribution): list `Source~/sonniss/` in
`.gitignore`. Write each edit command in the log's notes. The usual chain for a hit:

```
sox in.wav -c 1 out.wav silence 1 0.002 -60d reverse silence 1 0.002 -60d reverse fade t 0 0 0.02 norm -1
```
(mono, trim silence both ends, 20 ms fade out, normalize to −1 dBFS). Layer two hits: `sox -m a.wav b.wav out.wav norm -1`.
Lower an octave (the big boom): `sox in.wav out.wav pitch -1200`.

## Local steps (#114) — in order

1. `git status`; pull `studio/109-audio-foundation`.
2. Download the packs above (re-check each licence on its page). Edit, rename to `<cue>_NN.wav`, put in `Assets/_Piglings/Audio/SFX/` / `Music/`.
3. Add one row per file to `Docs/Audio/licence-log.md`.
4. Import settings per `sound-list.md ▸ WebGL budget` (select all SFX → mono, 22 050 Hz, Decompress On Load; music → Compressed In Memory).
5. Create the mixer: `Assets/_Piglings/Audio/PiglingsMixer.mixer`, groups **Music**, **SFX**, **UI** under Master; on each
   group's Volume, right-click → *Expose to script*, then rename the exposed parameters (Exposed Parameters menu, top right
   of the Audio Mixer window) to `MusicVolume`, `SfxVolume`, `UiVolume`.
6. `Piglings ▸ Audio ▸ 1. Create audio asset` (finds the mixer and its groups) → `3. Fill cue clips from the Audio folder`
   (the Console lists what is still silent).
7. Open TestNight and the campaign scene: `Piglings ▸ Audio ▸ 2. Add audio to open scene` in each; save. Wire the post-run
   and title buttons' OnClick to `Audio ▸ AudioDirector.PlayUiClick` (optional this round).
8. Calibrate strength: tick `AudioDirector ▸ Log Impacts`, throw soft and hard, set `Strength Silent Below` just above a
   resting ball's numbers and `Strength Full At` near a hard throw's knock. Untick.
9. WebGL build once: audio memory (Profiler ▸ Audio), any stutter in a big chain. Capture **with sound**: one chain from
   throw to dawn. Post both on #114.
