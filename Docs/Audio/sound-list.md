# Sound list — Piglings (audio foundation 01, #109)

Every game event that should be heard, the sound it needs, what shapes it, how many variations, and its priority.
Cue = the field on the `AudioDefinition` asset (`Piglings ▸ Audio`) and the file-name prefix (`knock_01.wav`, `knock_02.wav`…).
Nothing is sourced yet: the local half (#114) downloads, logs and imports the clips. Candidates per sound: `sources.md`.

**Tone (Yam):** a storybook narrator over chaotic physics. Wood, stone, straw, tin robots, a farm at night. Warm and
toy-like, never harsh. Hits are short and dry; the big moments (boom, dawn) are the only long, wide sounds.

**How to read the columns**
- **Driven by** — *strength*: the hit's speed along the contact × mass sets volume (louder) and pitch (lower when harder).
  *chain*: one note higher per chain step (depth) on a pentatonic ladder — 0, 2, 4, 7 semitones — capped at +7 (a fifth);
  whole-tone or free steps are a setting (`Chain Scale`).
  Knock random pitch is only ±0.2 semitone, so the ladder reads as notes. *level*: higher per level (peg level, hour, combo tier,
  refilled stone), capped. *—*: plain variation only (±0.7 semitone, −8 % volume at random).
- **Var.** — how many different clips to source. Never the same clip twice in a row.
- **Pri.** — 0..10. When all 24 voices are busy, a sound takes the voice of a less important one. 10 is always heard.
- **Limit** — copies at once / cooldown between starts (seconds, real time).
- **P** — sourcing priority for the local half: **1** = needed for the capture (throw → chain → dawn), **2** = needed
  for a full night, **3** = nice to have.

## The throw and the hits

| Event (code) | What the player hears | Cue | Driven by | Var. | Pri. | Limit | P |
|---|---|---|---|---|---|---|---|
| `ThrowReleased` | a short whoosh of the stone leaving the pig's hand | `throwRelease` | — | 3 | 6 | 2 / — | 1 |
| `RobotLostGrip` (any cause) | **the knock**: stone/ball on tin robot, a hollow metallic clonk + a crack of the grip letting go | `knock` | strength, chain (pentatonic) | 6 | 7 | 4 / 0.02 | 1 |
| `BodyImpact` stone → empty hold | stone tapping wood | `stoneOnHold` | strength | 4 | 4 | 3 / 0.03 | 1 |
| `BodyImpact` ball → empty hold | small tin ball on a wooden peg (light tick; starts at volume 0.5 — a bed under the knocks) | `ballOnHold` | strength | 5 | 2 | 3 / 0.04 | 1 |
| `BodyImpact` ball ↔ ball, stone → ball | two tin balls clacking | `ballOnBall` | strength | 4 | 3 | 3 / 0.04 | 2 |
| `BodyImpact` ball → barn wall | tin on planks, duller (volume 0.5) | `ballOnWall` | strength | 3 | 2 | 2 / 0.05 | 2 |
| `BodyImpact` stone → wall / ground | stone on wood / dirt | `stoneOnWall` | strength | 3 | 3 | 2 / 0.03 | 2 |
| `BodyImpact` → robot not knocked | a dull tin bonk (robot already losing grip) | `bodyOnRobot` | strength | 2 | 3 | 2 / 0.03 | 3 |
| `RobotRemoved` (HitGround) | a ball landing in the dirt / hay, soft thud | `ballLands` | — | 3 | 1 | 3 / 0.05 | 2 |
| `RobotSwept` (end of night) | robots letting go en masse, a quick rattle | `robotSwept` | — | 2 | 2 | 2 / 0.08 | 3 |

## Pegs

| Event | What the player hears | Cue | Driven by | Var. | Pri. | Limit | P |
|---|---|---|---|---|---|---|---|
| `PegHit` Plain (or a Bomb's body) | a placed wooden peg, brighter than an empty hold | `pegPlain` | strength, level (+2 st) | 3 | 4 | 3 / 0.03 | 2 |
| `PegHit` Bouncy | a springy boing | `pegBouncy` | strength, level (+2 st) | 3 | 6 | 3 / 0.03 | 1 |
| `PegHit` Splitter | a needle's metallic ting | `pegSplitter` | strength, level (+2 st) | 2 | 6 | 2 / 0.03 | 2 |
| `StoneSplit` | a crack + scatter of pebbles | `stoneSplit` | level = pieces (+2 st) | 3 | 7 | 2 / 0.03 | 2 |
| `BombExploded` | a cartoon boom, short tail | `bombExploded` | level (−1.5 st: bigger = deeper) | 3 | 9 | 2 / 0.05 | 1 |
| `PegRecharged` | a fuse fizz, quiet | `pegRecharged` | — | 2 | 3 | 2 / 0.03 | 3 |
| `PegThrower.Thrown` | a light whoosh (a peg flying to its socket) | `pegThrow` | — | 2 | 5 | 1 / 0.03 | 2 |
| `PegPlaced` | a wooden peg knocked into its hole | `pegPlaced` | — | 2 | 6 | 1 / 0.03 | 2 |
| `PegMerged` | the same + a rising chime | `pegMerged` | level (+3 st) | 2 | 7 | 1 / 0.03 | 2 |

## The wall and the night

| Event | What the player hears | Cue | Driven by | Var. | Pri. | Limit | P |
|---|---|---|---|---|---|---|---|
| `RobotEnteredDangerZone` | **the danger cue**: a short two-note toy alarm (kazoo / tin whistle / hand bell), used by nothing else; **ducks** every other sound effect to 60 % for 0.4 s | `dangerWarning` | — | 1 | 10 | 1 / 1.2 | 1 |
| `RobotBreached` | a robot clambering onto the perch, clank + grumble | `breach` | — | 2 | 8 | 2 / 0.2 | 2 |
| `StonesChanged` Stolen | a stone snatched (scrape + a cheeky pickup) | `stoneStolen` | — | 2 | 7 | 2 / 0.03 | 2 |
| `StonesChanged` Added | one stone landing on the pile per stone, rising | `stoneAdded` | level (+1 st per stone) | 2 | 5 | 4 / 0 | 2 |
| `ChainClosed`, dropped ≥ the first combo milestone (Yam's 6) | a rising sting: the chain was good | `comboMilestone` | level = tier (+4 st) | 1 | 9 | 1 / 0.03 | 1 |
| `ChainClosed`, dropped ≥ the top milestone (Yam's 10) | **the big combo boom**: one deep, round boom + sparkle tail. It grows with the chain up to `Chain End Cap Robots` (25): volume 75 % → 100 %, the sting layered under it fading in, the duck deepening 60 % → 35 % | `bigComboBoom` | chain size | 2 | 10 | 1 / 0.5 | 1 |

**The chain's big moment is once, at its end** (Yam, 2026-12-24): never at every milestone mid-chain. During the chain only
the knocks climb their ladder. The milestones are the night lighting asset's combo milestones (the same "big" as the light),
or the audio asset's `Fallback Milestones` (6, 10) without one. Like the chain-close camera shake, it escalates gradually
with the chain's size and so can happen often without wearing out.
| `HourReached` | a clock chime, one step higher each hour | `hourReached` | level = hour (+2 st) | 1 | 9 | 1 / 0.03 | 1 |
| `DawnReached` | the rooster + a warm swell | `dawnReached` | — | 1 | 10 | 1 / 0.03 | 1 |
| `NightEnded` Won | a short victory jingle | `nightWon` | — | 1 | 10 | 1 / 0.03 | 2 |
| `NightEnded` Lost | a short sad jingle (the wolf wins) | `nightLost` | — | 1 | 10 | 1 / 0.03 | 2 |

## Flow and UI

| Event | What the player hears | Cue | Bus | Var. | Pri. | P |
|---|---|---|---|---|---|---|
| `NightFlow` → PostRun | a paper whoosh, the panel arriving | `postRunAppear` | UI | 1 | 8 | 2 |
| `SlicePicker.SliceChanged` | a heavy wooden block set in place | `slicePlaced` | UI | 2 | 6 | 3 |
| `BarnInteraction.HoverStarted`, button hover | a soft tick | `uiHover` | UI | 2 | 4 | 3 |
| button click (UnityEvent → `AudioDirector.PlayUiClick`) | a wooden click | `uiClick` | UI | 2 | 8 | 2 |

## Music

| When | What | Field | P |
|---|---|---|---|
| fades in over 2 s from the **first throw** (or a UI click) — the browser's first click, until the title scene exists (M11.T8-c); down to 35 % at `NightEnded` | one free placeholder loop, calm farm-at-night (banjo / guitar / soft percussion), 60–120 s, seamless | `nightLoop` | 1 |

Dynamic music by hour is out of scope (later).

## Not heard yet (decided, not missing)

- `ChainGained` per score tick, `ChainScored`: the score popups already speak; a tally sound would fight the knocks.
- `PegFollowUpGranted`, `PegSocketSet` (debug), `NightPhaseChanged`: covered by the sounds around them.
- Pig voice, wolf voice, the wolf's chimney climb: need the narrator tone decided with Yam first (and no generated voices).

## WebGL budget (the plan the local half checks)

- **Voices:** 24 SFX voices + 1 music source = 25 AudioSources, all created once at scene start (no runtime allocation).
  Per-cue limits and cooldowns mean a 20-robot chain plays about 4 knocks + 3 ticks at once, not 40.
- **Import settings (SFX):** mono, Force To Mono on, 44.1 kHz → **Override sample rate 22 050 Hz** for hits (they are short
  and bright enough), Load Type **Decompress On Load** (low latency, needed for hits), Compression **Vorbis q 0.5** for
  desktop; Web uses AAC whatever is set. Preload Audio Data on.
- **Import settings (music):** stereo, Load Type **Compressed In Memory** (Unity's advice for Web music), quality 0.4, keep the
  source a WAV for clean loop points.
- **Memory estimate (corrected after review):** on the Web, Decompress On Load clips are decoded by the browser to
  **32-bit float at the AudioContext's rate (usually 48 kHz)** — the 22 kHz override and 16-bit don't hold there. So ~75 SFX
  clips × ~0.4 s × 48 000 × 4 bytes ≈ **5–6 MB**, jingles and the boom (~8 clips, ≤ 3 s) ≈ **4 MB**. The music **must stay
  Compressed In Memory** (≈ 1.5 MB): decoded, a 90 s stereo loop would be ~35 MB. **Total ≈ 11 MB in memory, ≈ 2–3 MB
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
