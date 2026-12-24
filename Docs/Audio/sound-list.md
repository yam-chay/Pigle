# Sound list — Piglings (audio foundation 01, #109)

Every game event that should be heard, the sound it needs, what shapes it, how many variations, and its priority.
Cue = the field on the `AudioDefinition` asset (`Piglings ▸ Audio`) and the file-name prefix (`knock_01.wav`, `knock_02.wav`…).
Every cue has clips, built by `Tools/Audio/build_sfx.py` from CC0 packs; the local half (#114) imports them. Sources and what is still a stand-in: `sources.md`.

**Tone (Yam):** a storybook narrator over chaotic physics. Wood, stone, straw, tin robots, a farm at night. Warm and
toy-like, never harsh. Hits are short and dry; the big moments (boom, dawn) are the only long, wide sounds.

**How to read the columns**
- **Driven by** — *strength*: the hit's speed along the contact × mass sets volume (louder) and pitch (lower when harder).
  *chain*: each robot plays the next note of its chain's own tune (below).
  *level*: higher per level (peg level, hour, combo tier,
  refilled stone), capped. *—*: plain variation only (±0.7 semitone, −8 % volume at random).
- **Var.** — how many clips. `13 × 8` = 13 main clips, 8 of the second layer, 104 pairs.
- **Pri.** — 0..10. When all 24 voices are busy, a sound takes the voice of a less important one. 10 is always heard.
- **Limit** — copies at once / cooldown between starts (seconds, real time).
- **P** — sourcing priority for the local half: **1** = needed for the capture (throw → chain → dawn), **2** = needed
  for a full night, **3** = nice to have.

## How it avoids sounding the same (Yam, 2026-12-24)

- **Round robin** (`ShuffleBag`): every clip of a cue plays once, in random order, before any repeats, and at least half of
  the others come between two plays of the same one, across bags too. A sound the voice limiter refused doesn't use up its clip.
- **Two layers, two round robins:** a hit = the main clip (it carries the note) + a quieter *detail* clip (the crack, the grit,
  loose pitch). Files `<cue>Detail_NN.wav`. A detail is 4 priority steps below its cue, so in a full chain it is the first to go.
- **Variations are different recordings or layerings**, not one file repitched. `Tools/Audio/measure_sfx.py <SFX folder>` compares them.
  Variations of a cue are within half a dB of each other in loudness (A-weighted; `nightAmbience` is not: far thuds are fainter than creaks), and all knocks are tuned to one note (1020 Hz or the octave below).
- **Every chain has its own tune:** one of five short contours × one of three start notes, both dealt round robin, on one
  pentatonic scale. The tune comes back every 4 to 6 robots from a higher note, so the height tells the chain's size all the way
  to `Chain End Cap Robots` (25, where the boom is full too), and every tune arrives at the same height (capped at +14 semitones).
  Past that the last phrase goes round. CoreCheck holds all 15 tunes to it.
  It follows the chain's running count: by depth it stopped climbing at robot 3 or 4. Of several robots knocked in one frame, the
  one furthest along the chain is heard, as loud as the hardest hit.
  Hit strength moves the knock's own note only a quarter as much (`Strength Pitch`): at full it bent the note by up to 3.5
  semitones, more than the step between two notes. Volume and the detail layer still take all of it.
- **Loudness order** (`measure_sfx.py` prints it): the boom and the danger warning, the hour chime, the sting, breach, the knock,
  then everything a chain does by itself. The boom has the same hits at their own pitch and a chord on top of the octave-down
  ones, so a small speaker plays it too. The hour chime ducks the rest.
- **Headroom:** the Web has no limiter, so the levels do it (`Sfx Volume` 0.6). In 80 simulated 25-robot chains (about 3 s, with music)
  the highest peak was 0.71 of full scale; in 40 storms of two overlapping big chains, a bomb, the danger warning and a chime, 0.89.
- **Hour chime and refilled stones** climb the same scale.
- **Music is phrases, not a loop:** Flowerbed Fields is cut at its own bar lines into four 16-bar phrases (A B A' B'), dealt
  round robin, never the same tune twice in a row, with a breath between them: about 8 s in hour 1, 2 s by hour 5. The breath was chosen over seamless joins
  because compressed clips start a little late on the Web, which would be heard at a seam. If the tab loses focus, a phrase
  carries on where the music is and only ever ends in a short fade (simulated; test it in the browser, #114).
- **Night ambience:** a distant creak, door, tin or cloth every 5 to 13 s, quiet, lowest priority, only while the night runs.

Every number above is on the `AudioDefinition` asset. A simulated 7-minute night (about 2,900 sounds) peaked at 11 of 24 voices.

## The throw and the hits

| Event (code) | What the player hears | Cue | Driven by | Var. | Pri. | Limit | P |
|---|---|---|---|---|---|---|---|
| `ThrowReleased` | a short whoosh of the stone leaving the pig's hand | `throwRelease` | — | 8 × 4 | 6 | 2 / — | 1 |
| `RobotLostGrip` (any cause) | **the knock**: stone/ball on tin robot, a hollow metallic clonk + a crack of the grip letting go | `knock` | strength, chain (pentatonic) | 13 × 8 | 7 | 4 / 0.02 | 1 |
| `BodyImpact` stone → empty hold | stone tapping wood | `stoneOnHold` | strength | 8 × 5 | 4 | 3 / 0.03 | 1 |
| `BodyImpact` ball → empty hold | small tin ball on a wooden peg (light tick; volume 0.5 — a bed under the knocks) | `ballOnHold` | strength | 12 | 2 | 3 / 0.04 | 1 |
| `BodyImpact` ball ↔ ball, stone → ball | two tin balls clacking | `ballOnBall` | strength | 8 × 4 | 3 | 3 / 0.04 | 2 |
| `BodyImpact` ball → barn wall | tin on planks, duller (volume 0.4) | `ballOnWall` | strength | 8 | 2 | 2 / 0.05 | 2 |
| `BodyImpact` stone → wall / ground | stone on wood / dirt | `stoneOnWall` | strength | 6 | 3 | 2 / 0.03 | 2 |
| `BodyImpact` → robot not knocked | a dull tin bonk (robot already losing grip) | `bodyOnRobot` | strength | 5 | 3 | 2 / 0.03 | 3 |
| `RobotRemoved` (HitGround) | a ball landing in the dirt / hay, soft thud | `ballLands` | — | 8 | 1 | 3 / 0.05 | 2 |
| `RobotSwept` (end of night) | robots letting go en masse, a quick rattle | `robotSwept` | — | 4 | 2 | 2 / 0.08 | 3 |

## Pegs

| Event | What the player hears | Cue | Driven by | Var. | Pri. | Limit | P |
|---|---|---|---|---|---|---|---|
| `PegHit` Plain (or a Bomb's body) | a placed wooden peg, brighter than an empty hold | `pegPlain` | strength, level (+2 st) | 5 × 4 | 4 | 3 / 0.03 | 2 |
| `PegHit` Bouncy | a springy boing | `pegBouncy` | strength, level (+2 st) | 5 | 6 | 3 / 0.03 | 1 |
| `PegHit` Splitter | a needle's metallic ting | `pegSplitter` | strength, level (+2 st) | 5 | 6 | 2 / 0.03 | 2 |
| `StoneSplit` | a crack + scatter of pebbles | `stoneSplit` | level = pieces (+2 st) | 5 | 7 | 2 / 0.03 | 2 |
| `BombExploded` | a cartoon boom, short tail | `bombExploded` | level (−1.5 st: bigger = deeper) | 5 | 9 | 2 / 0.05 | 1 |
| `PegRecharged` | a fuse fizz, quiet | `pegRecharged` | — | 3 | 3 | 2 / 0.03 | 3 |
| `PegThrower.Thrown` | a light whoosh (a peg flying to its socket) | `pegThrow` | — | 4 | 5 | 1 / 0.03 | 2 |
| `PegPlaced` | a wooden peg knocked into its hole | `pegPlaced` | — | 4 | 6 | 1 / 0.03 | 2 |
| `PegMerged` | the same + a rising chime | `pegMerged` | level (+3 st) | 3 | 7 | 1 / 0.03 | 2 |

## The wall and the night

| Event | What the player hears | Cue | Driven by | Var. | Pri. | Limit | P |
|---|---|---|---|---|---|---|---|
| `RobotEnteredDangerZone` | **the danger cue**: a short two-note toy alarm (kazoo / tin whistle / hand bell), used by nothing else; **ducks** every other sound effect to 60 % for 0.4 s | `dangerWarning` | — | 1 | 10 | 1 / 1.2 | 1 |
| `RobotBreached` | a robot clambering onto the perch, clank + grumble | `breach` | — | 4 | 8 | 2 / 0.2 | 2 |
| `StonesChanged` Stolen | a stone snatched (scrape + a cheeky pickup) | `stoneStolen` | — | 4 | 7 | 2 / 0.03 | 2 |
| `StonesChanged` Added | one stone landing on the pile per stone, rising | `stoneAdded` | level (+1 st per stone) | 5 | 5 | 4 / 0 | 2 |
| `ChainClosed`, dropped ≥ the first combo milestone (Yam's 6) | a rising sting: the chain was good | `comboMilestone` | level = tier (+4 st) | 2 | 9 | 1 / 0.03 | 1 |
| `ChainClosed`, dropped ≥ the top milestone (Yam's 10) | **the big combo boom**: one deep, round boom + sparkle tail. It grows with the chain up to `Chain End Cap Robots` (25): volume 85 % → 100 %, the sting layered under it fading in, the duck deepening 60 % → 35 % | `bigComboBoom` | chain size | 4 | 10 | 1 / 0.5 | 1 |
| `HourReached` | a clock chime, one step higher each hour | `hourReached` | level = hour (+2 st) | 2 | 9 | 1 / 0.03 | 1 |
| `DawnReached` | the rooster + a warm swell | `dawnReached` | — | 1 | 10 | 1 / 0.03 | 1 |
| `NightEnded` Won | a short victory jingle | `nightWon` | — | 2 | 10 | 1 / 0.03 | 2 |
| `NightEnded` Lost | a short sad jingle (the wolf wins) | `nightLost` | — | 3 | 10 | 1 / 0.03 | 2 |
| now and then, while the night runs | the barn at night, far away: old wood, a door, tin, cloth (volume 0.3) | `nightAmbience` | — | 12 | 0 | 2 / 0.03 | 3 |

**The chain's big moment is once, at its end** (Yam, 2026-12-24): never at every milestone mid-chain. During the chain only
the knocks climb their ladder. The milestones are the night lighting asset's combo milestones (the same "big" as the light),
or the audio asset's `Fallback Milestones` (6, 10) without one. Like the chain-close camera shake, it escalates gradually
with the chain's size and so can happen often without wearing out.

## Flow and UI

| Event | What the player hears | Cue | Bus | Var. | Pri. | P |
|---|---|---|---|---|---|---|
| `NightFlow` → PostRun | a paper whoosh, the panel arriving | `postRunAppear` | UI | 2 | 8 | 2 |
| `SlicePicker.SliceChanged` | a heavy wooden block set in place | `slicePlaced` | UI | 4 | 6 | 3 |
| `BarnInteraction.HoverStarted`, button hover | a soft tick | `uiHover` | UI | 4 | 4 | 3 |
| button click (UnityEvent → `AudioDirector.PlayUiClick`) | a wooden click | `uiClick` | UI | 4 | 8 | 2 |

## Music

| When | What | Field | P |
|---|---|---|---|
| fades in over 2 s from the **first throw** (or a UI click) — the browser's first click, until the title scene exists (M11.T8-c); down to 35 % at `NightEnded` | phrases of one CC0 track, with a breath between them (above); more tracks = `nightLoop_02`, `_03`… | `nightLoop` | 1 |

By hour only the breaths change; real dynamic music is later.

## Not heard yet (decided, not missing)

- `ChainGained` per score tick, `ChainScored`: the score popups already speak; a tally sound would fight the knocks.
- `PegFollowUpGranted`, `PegSocketSet` (debug), `NightPhaseChanged`: covered by the sounds around them.
- Pig voice, wolf voice, the wolf's chimney climb: need the narrator tone decided with Yam first (and no generated voices).

## WebGL budget (the plan the local half checks)

- **Voices:** 24 SFX voices + 1 music source = 25 AudioSources, all created once at scene start (no runtime allocation).
  Per-cue limits and cooldowns mean a 20-robot chain plays about 4 knocks (+ their details) + 3 ticks at once, not 40.
- **Import settings (SFX):** mono, Force To Mono on, 44.1 kHz → **Override sample rate 22 050 Hz** for hits (they are short
  and bright enough), Load Type **Decompress On Load** (low latency, needed for hits), Compression **Vorbis q 0.5** for
  desktop; Web uses AAC whatever is set. Preload Audio Data on.
- **Import settings (music):** stereo, Load Type **Compressed In Memory** (Unity's advice for Web music), quality 0.4, keep the
  source a WAV for clean loop points.
- **Import settings (exceptions):** `pegRecharged` keeps **44 100 Hz** (it lives at 8 to 13 kHz). `nightAmbience`, `nightWon`, `nightLost`, `dawnReached`, `postRunAppear` → **Compressed In Memory**:
  they are long and a few hundredths of a second late is fine.
- **Provenance data:** the WAVs handed over carry about 6 KB of C2PA metadata each (added by the outputs folder, not by the script). Leave it.
- **Memory estimate (198 clips, 2026-12-24):** on the Web, Decompress On Load clips are decoded to **32-bit float at the
  AudioContext's rate (usually 48 kHz)**: 43 s of clips ≈ **8.3 MB**. The five cues above stay compressed (≈ 0.3 MB; decoded they
  would add 3.7 MB). The music **must stay Compressed In Memory** (≈ 1.7 MB; decoded ~40 MB). **Total ≈ 10.5 MB in memory (budget 11), ≈ 2.5 MB
  download.** #114 measures it in the browser (its tab memory), not only in Unity's Profiler.
- **iOS Silent Mode:** Unity's Web page notes that Decompress On Load clips may be inaudible on iOS in Silent Mode
  (Compressed In Memory ones play). Matters only if the itch build is played on iPhones; then the fix is a setting per clip.
- **Browser unlock:** browsers block sound until the first click / key. Until the title scene exists (M11.T8-c) the first
  click in TestNight is a throw, so the music's fade-in starts on the first throw (`Music Starts On First Throw`), never
  silently before it.
- **Web limits (Unity 6 manual, "Audio in Web"):** the mixer works for group volume only (no effects, no snapshots) — so the
  danger cue's and the boom's duck is done in code (`Duck To` / `Duck Seconds` / `Duck Release Seconds` on the asset);
  pitch must be positive (`AudioMath.Pitch` clamps to ≥ Min Pitch).
- **Volumes and the settings menu (#111):** the asset holds the defaults. The player's volumes must live in the profile (the
  save) and be applied at load — in the editor's Play mode, writing the asset would change it for good.
