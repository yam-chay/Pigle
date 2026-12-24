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
| **Sonniss GDC bundles** (sonniss.com/gameaudiogdc) | Sonniss GDC licence — **not CC0**: royalty-free, commercial, no attribution, unlimited projects; **no redistribution as sound files** (alone, edited, or in a pack); **no AI / ML training** | read on sonniss.com/gameaudiogdc (FAQ), full licence at sonniss.com/gdc-bundle-license | **do not use: this repo is PUBLIC** (checked 2026-12-24), so committing even a trimmed Sonniss clip would redistribute it. Use CC0 sources only. `Source~/sonniss/` stays in `.gitignore` as a safety net. **Never feed a Sonniss clip to Suno** or any generator later — that counts as training |
| **Freesound** (freesound.org) | per sound — only the **"Creative Commons 0"** badge counts | not reachable from cloud | use the CC0 filter; many popular uploaders (e.g. InspectorJ) are **CC-BY → not allowed** |
| **OpenGameArt** (opengameart.org) | per entry, often several licences | not reachable from cloud | use only entries that list **CC0**; an entry that lists CC-BY *and* CC0 may be taken under CC0 |

## Where each sound comes from (candidates, in order of preference)

**Tone first (checker's note):** a storybook narrator over chaotic physics — prefer **organic and toy** sounds (wood block,
tin bell, spring, kazoo-ish two-note, real stone and plank) over synthetic ones. Synthetic packs (Kenney Sci-fi, Digital
Audio) are fallbacks only.

Kenney file names below are the pack's naming as remembered — confirm in the download.
File names: `<cue>_NN.wav` or `.ogg` (e.g. `knock_01.wav`; a second layer is `knockDetail_01.wav`) in `Assets/_Piglings/Audio/SFX/`, music `nightMusic_NN.ogg` / `dayMusic_NN.ogg` in
`Assets/_Piglings/Audio/Music/`. `Piglings ▸ Audio ▸ 3. Fill cue clips` assigns them by name.

| Cue (P) | 1st choice | Fallback |
|---|---|---|
| `throwRelease` (1) | Kenney **RPG Audio** — the cloth / swing whooshes | Kenney Impact Sounds |
| `knock` (1) | Kenney **Impact Sounds** — `impactMetal_*` (light / medium / heavy) layered with `impactPlank_*` for the grip crack (sox mix, see edits) | none: CC0 only |
| `stoneOnHold` (1) | Kenney Impact Sounds — `impactWood_light_*` | Freesound CC0 search "stone on wood" |
| `ballOnHold` (1) | Kenney Impact Sounds — `impactGeneric_light_*`, high-passed and short | Kenney Interface Sounds `tick_*` |
| `ballOnBall` (2) | Kenney Impact Sounds — `impactMetal_light_*` | Kenney Digital Audio short blips (too synthetic — last resort) |
| `ballOnWall` (2) | Kenney Impact Sounds — `impactPlank_medium_*` | none: CC0 only |
| `stoneOnWall` (2) | Kenney Impact Sounds — `impactPlank_heavy_*` / `footstep_*` on wood | — |
| `bodyOnRobot` (3) | Kenney Impact Sounds — `impactMetal_heavy_*`, pitched down | — |
| `ballLands` (2) | Kenney Impact Sounds — `impactSoft_*` / `footstep_grass_*` | Kenney RPG Audio footsteps |
| `robotSwept` (3) | Kenney RPG Audio — chain / metal latch rattles | — |
| `pegPlain` (2) | Kenney Impact Sounds — `impactWood_medium_*` | — |
| `pegBouncy` (1) | a real **spring / jaw-harp boing**: Freesound CC0 "boing" / "spring" (CC0 badge only) | a wood hit layered with a short pitch-up (sox `pitch`); Kenney Digital Audio last |
| `pegSplitter` (2) | Kenney Impact Sounds — `impactBell_*` / Interface Sounds `glass_*` | — |
| `stoneSplit` (2) | Kenney Impact Sounds — `impactGlass_*` + RPG Audio pebbles | Freesound CC0 "gravel scatter" |
| `bombExploded` (1) | a **cartoon / toy boom**: Kenney Impact Sounds heavy hits layered with a wood crack and a low-passed thump (sox) | Kenney Sci-fi `explosionCrunch_*` last |
| `pegRecharged` (3) | a real **fuse / match fizz**: Freesound CC0 "fuse", "match strike" | Kenney Sci-fi short fizz |
| `pegThrow` (2) | same family as `throwRelease`, lighter | — |
| `pegPlaced` (2) | Kenney Impact Sounds — `impactWood_heavy_*` | — |
| `pegMerged` (2) | `pegPlaced` + Kenney **Music Jingles** single note / Interface Sounds `confirmation_*` | — |
| `dangerWarning` (1) | a **kazoo-ish or tin-whistle two-note** (Freesound CC0 "kazoo", "tin whistle"), or a small hand bell rung twice; must be unlike every other cue | Kenney Interface Sounds `error_*` |
| `breach` (2) | Kenney Impact Sounds metal + RPG Audio creak | — |
| `stoneStolen` (2) | Kenney RPG Audio — item pickup / cloth | — |
| `stoneAdded` (2) | Kenney Impact Sounds — `impactPlate_light_*` (stone on stones) | — |
| `comboMilestone` (1) | Kenney **Music Jingles** — the shortest rising stinger | Interface Sounds `confirmation_*` |
| `bigComboBoom` (1) | Kenney Impact Sounds heavy hit, layered an octave down (sox) + Kenney Music Jingles sparkle tail | Kenney explosion layered an octave down (sox) |
| `hourReached` (1) | Kenney Music Jingles — a single bell / chime note (one note, pitched per hour in code) | Kenney Impact Sounds `impactBell_*` |
| `dawnReached` (1) | a **CC0 rooster crow** (Freesound, CC0 badge only) + Kenney Music Jingles warm swell | none: CC0 only |
| `nightWon` / `nightLost` (2) | Kenney **Music Jingles** — one "win" and one "lose" jingle in the same instrument family | — |
| `postRunAppear` (2) | Kenney Interface Sounds — `maximize_*` / paper swish | — |
| `slicePlaced` (3) | Kenney Impact Sounds — `impactWood_heavy_*` | — |
| `uiHover` / `uiClick` (3 / 2) | Kenney **UI Audio** — `rollover*` / `click*` (or Interface Sounds `click_*`) | — |
| `nightMusic` / `dayMusic` (1) | OpenGameArt — **"Flowerbed Fields Loop"** (Zane Little Music, **CC0**, checked by the audio-checker on #119) — first choice | another OpenGameArt entry that lists **CC0** (search "farm loop", "banjo loop"). **Rejected:** "Windle Pixel and his Banjo Buddies (looping)" and "Village Life was Hard (looping)" — Eric Matyas, **CC-BY 3.0** (attribution) → not allowed. If nothing CC0 fits, leave the music empty and say so in #114 |

**Music today (#123):** `Tools/Audio/build_music.py` makes two night arrangements and a morning one from Flowerbed Fields, which has only two tunes. The CC0
sites were unreachable from the cloud again (2026-12-25), so this is what one track gives.

**Wanted, to download on Yam's PC** (check the licence on the page; add the licence row; no build step, just the name):
- **a different night tune:** "Apple Cider", Zane Little Music, https://opengameart.org/content/apple-cider — listed as CC0 only (read 2026-12-24), tagged guitar,
  flute, cozy: it may suit the morning better (`dayMusic_02.ogg`) than a battle. For the night (`nightMusic_03.ogg`), search OpenGameArt, CC0, "folk battle" or "banjo".
- **sounds that are stand-ins:** a real spring boing (`pegBouncy`), a rooster (`dawnReached`), a real explosion (`bombExploded`, now layered hits), a kazoo or
  tin whistle (`dangerWarning`), a slide whistle up (`pegGravity`). Freesound, CC0 filter only.
- a file without the 1 s tail works, but loses its last second at each pass (the next one starts there): add a tail for a clean loop.
- **"Crickets Ambient Noise"**, https://opengameart.org/content/crickets-ambient-noise-loopable — the licence could not be read from here: **check the page first**.
Others found but unread (the site refused): "Forest Charm", "Banjo_something". Check the licence on the page before using either.

## Edits (keep them redoable)

Keep the untouched downloads in `Assets/_Piglings/Audio/Source~/` (Unity ignores folders ending in `~`, so they never
reach a build). Sonniss originals must not be committed at all (no redistribution): `Source~/sonniss/` is already in
`.gitignore` (#109) — put them there before the first download. Write each edit command in the log's notes. The usual chain for a hit:

```
sox in.wav -c 1 out.wav silence 1 0.002 -60d reverse silence 1 0.002 -60d reverse fade t 0 0 0.02 norm -1
```
(mono, trim silence both ends, 20 ms fade out, normalize to −1 dBFS). Layer two hits: `sox -m a.wav b.wav out.wav norm -1`.
Lower an octave (the big boom): `sox in.wav out.wav pitch -1200`.

## Local steps (#114) — in order

1. `git status`; pull `studio/109-audio-foundation`.
2. Download the packs above (re-check each licence on its page). Edit, rename to `<cue>_NN.wav`, put in `Assets/_Piglings/Audio/SFX/` / `Music/`.
3. Add one row per file to `Docs/Audio/licence-log.md`.
4. Import settings per `sound-list.md ▸ WebGL budget` (select all SFX → mono, 22 050 Hz, Decompress On Load; `pegRecharged*` stays at 44 100 Hz; then `nightAmbience*`,
   `nightWon*`, `nightLost*`, `dawnReached*`, `postRunAppear*` and the music → Compressed In Memory).
5. Create the mixer: `Assets/_Piglings/Audio/PiglingsMixer.mixer`, groups **Music**, **SFX**, **UI** under Master; on each
   group's Volume, right-click → *Expose to script*, then rename the exposed parameters (Exposed Parameters menu, top right
   of the Audio Mixer window) to `MusicVolume`, `SfxVolume`, `UiVolume`.
6. An `Audio.asset` that already exists: `Piglings ▸ Audio ▸ 4. Reset tuning to the code's values` (it also fills the clips), then step 7. A new one: `Piglings ▸ Audio ▸ 1. Create audio asset` (finds the mixer and its groups) → `3. Fill cue clips from the Audio folder`
   (the Console lists what is still silent).
7. Open TestNight and the campaign scene: `Piglings ▸ Audio ▸ 2. Add audio to open scene` in each; save. It also puts the hover and press sounds on every button.
8. Calibrate strength: tick `AudioDirector ▸ Log Impacts`, throw soft and hard, set `Strength Silent Below` just above a
   resting ball's numbers and `Strength Full At` near a hard throw's knock. Untick.
9. WebGL build once: audio memory (Profiler ▸ Audio), any stutter in a big chain. Capture **with sound**: one chain from
   throw to dawn. Post both on #114.
