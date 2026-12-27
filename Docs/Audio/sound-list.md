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
- **Loudness order** (`measure_sfx.py` prints it): the boom, the bomb and the danger warning, the hour chime, the walls and the knock,
  the sting, then everything a chain does by itself. The boom and the bomb have the same hits at their own pitch on top of the low
  ones, so a small speaker plays them too. **Who steps back for whom, and the current levels: `mix.md`** (2026-12-25; the numbers in the next two points are the round before).
- **The hits stand over the music** (Yam, 2026-12-24, #123: the metal hit and the stone on the wall tell how strong a combo is).
  `Tools/Audio/measure_mix.py` mixes 200 simulated 25-robot chains (invented timing and speeds) and measures each hit against the music
  under it, without lows. Median, before → after, night tune 1: knock +1 → +11 dB, ball on ball -7 → +6, robot hit -7 → +6, stone on wall
  -10 → +11, ball on wall -11 → +7 (before: 40 chains). Four things did it: the clips (walls crack and clank, not thud; hits pressed fuller),
  the music (0.4 → 0.32, and less of it around 2 kHz), a dip of the music under hard hits (`Ducks Music`, to 60 %, back over
  1.2 s), and ordinary hits playing louder (`Strength Full At` 6 → 5, `Quietest Hit` 0.25 → 0.35).
- **Headroom:** the Web has no limiter, so the levels do it (`Sfx Volume` 0.45 then, 0.46 now). In the same 200 chains, each with a bomb, special pegs, the
  danger warning and the boom, the median peak is 0.70 of full scale; 1 chain in 200 passes it, by 1 to 5 %.
- **Hour chime and refilled stones** climb the same scale.
- **The music never stops** (Yam, 2026-12-24, #123: it stopped for some seconds and came back; it did not play before the first throw or in
  the barn). It used to be phrases with 1.5 to 10 s of silence between them. Now a tune plays through, and its next pass starts
  under the last second of the one before (`MusicDecks`). Each file ends with 1 s of its own opening, so a clip that starts late on the
  Web leaves no hole. CoreCheck plays a 13-minute evening through it, with stuck frames and late starts, and finds no silence.
  A scene load still leaves a short gap of its own: carrying the music across it needs an object that survives the load, which ARCHITECTURE rules out.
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
| `PegHit` Bouncy (the gold peg) | a springy boing | `pegBouncy` | strength, level (+2 st) | 5 | 6 | 3 / 0.03 | 1 |
| `PegBounced` (the gold peg gave its bonus) | a coin: two small bells and real coins, over the spring | `pegBonus` | level = bonus (pentatonic) | 4 | 8 | 2 / 0.06 | 1 |
| `PegHit` Gravity (#120) | cloth and a bell sliding **up**: what hit it starts falling upward | `pegGravity` | level (+2 st) | 4 | 8 | 2 / 0.15 | 1 |
| `PegHit` Splitter | a needle's metallic ting | `pegSplitter` | strength, level (+2 st) | 5 | 6 | 2 / 0.03 | 2 |
| `StoneSplit` | a crack + scatter of pebbles | `stoneSplit` | level = pieces (+2 st) | 5 | 7 | 2 / 0.03 | 2 |
| `BombExploded` | a cartoon boom: thud, splitting boards, bits of tin and gravel raining after it (0.6 s) | `bombExploded` | level (−1.5 st: bigger = deeper) | 5 | 9 | 2 / 0.05 | 1 |
| `PegRecharged` | a fuse fizz, quiet | `pegRecharged` | — | 3 | 3 | 2 / 0.03 | 3 |
| `PegThrower.Thrown` | a light whoosh (a peg flying to its socket) | `pegThrow` | — | 4 | 5 | 1 / 0.03 | 2 |
| `PegPlaced` | a wooden peg knocked into its hole | `pegPlaced` | — | 4 | 6 | 1 / 0.03 | 2 |
| `PegMerged` | the same + a rising chime | `pegMerged` | level (+3 st) | 3 | 7 | 1 / 0.03 | 2 |

## The wall and the night

| Event | What the player hears | Cue | Driven by | Var. | Pri. | Limit | P |
|---|---|---|---|---|---|---|---|
| a climber within `Urgent Below Roof` (0.7) of the roof, at most once in 15 s | **a breach is near**: two round, low wooden notes, used by nothing else. Not per wolfbot at the line (Yam, 2026-12-25; `mix.md`) | `dangerWarning` | — | 1 | 10 | 1 / 1.2 | 1 |
| `RobotKnocked` above the golden line | the prize for letting it climb: a small bell sliding down, 0.09 s after the knock | `highDrop` | — | 4 | 8 | 2 / 0.25 | 2 |
| wolfbots near or above the line, all the time | the tune's low layer swells with how many | `nightTension` (one per night tune) | how many | 1 per tune | — | — | 2 |
| `RobotBreached` | a robot clambering onto the perch, clank + grumble | `breach` | — | 4 | 8 | 2 / 0.2 | 2 |
| `StonesChanged` Stolen | a stone snatched (scrape + a cheeky pickup) | `stoneStolen` | — | 4 | 7 | 2 / 0.03 | 2 |
| `StonesChanged` Added | one stone landing on the pile per stone, rising | `stoneAdded` | level (+1 st per stone) | 5 | 5 | 4 / 0 | 2 |
| `ChainClosed`, dropped ≥ the first combo milestone (Yam's 6) | a rising sting: the chain was good | `comboMilestone` | level = tier (+4 st) | 2 | 9 | 1 / 0.03 | 1 |
| `ChainClosed`, dropped ≥ the top milestone (Yam's 10) | **the big combo boom**: one deep, round boom + sparkle tail. It grows with the chain up to `Chain End Cap Robots` (25): volume 85 % → 100 %, the sting layered under it fading in, more room cleared (`mix.md`) | `bigComboBoom` | chain size | 4 | 10 | 1 / 0.5 | 1 |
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
| button press (`ButtonSound` on every button; greyed-out ones are silent) | a small wooden latch | `uiClick` | UI | 4 | 8 | 2 |
| barn room → a corner of the barn (the tower, a picker) | a book opening, a bit of leather | `uiOpen` | UI | 3 | 6 | 2 |
| back to the barn room | a book closing | `uiBack` | UI | 3 | 6 | 2 |

## The slots (#182)

Silent until they have clips; the asset's tooltips say when each plays. **Filled** = Yam's choices on the listening page, 2026-12-27, built by `Tools/Audio/build_slots.py`
(run it after `build_sfx.py`, which writes the licence log anew).

| Group | Filled (clips) | Still empty |
|---|---|---|
| The wolf | `wolfPress` 5, `wolfThrowsRemote` 3, `treeDrop` 5 | `wolfHops`, `wolfRuns`, `wolfHowls` |
| Special wolfbots | `jumperCrouch` 3, `jumperLeap` 3, `plungerOff` 3 (instead of `bodyOnRobot`) | `dodgerLeap`, `pathfinderMark` |
| The oak's abilities | `landslide` 3, `thiefCaught` 3 (instead of `highDrop` and the returned stone's `stoneAdded`) | `windUpStretch`, `windUpReady`, `heavyThrow` (Yam: as today), `oneMore`, `pegsReady` |
| The walls | `wallBurns` 3, `wallSplinters` 3, `wallBricks` 3 | |
| The barn | | `pegPicked`, `pegTakenBack`, `pegRefused`, `tipsSign` |
| The oak's screen | `oakHung` 5 | `oakLooked`, `oakTakenBack`, `oakRefused`, `oakLanded`, `oakPlanted` (each borrows a sound until then) |

## Music

| When | What | Field | P |
|---|---|---|---|
| the barn: from load until Start night | calm: the night's tune slowed to 0.8, without its plucked attacks | `dayMusic` | 1 |
| from Start night (the camera rises) to the end of the post-run, crossfading over 2 s; 35 % after `NightEnded` | the night's own tune: night 1 `nightMusic_01`, night 2 `nightMusic_02`, night 3 the first again… After 2 passes (about 3:30) the next one takes over | `nightMusic` | 1 |
| on the way back to the barn | the night's tune plays on for 65 % of the camera's move, then fades out just before the doors, where the scene reloads. The morning is back 0.3 s after the load | — | — |
| Retry | fades out in 0.1 s; the reload waits 0.15 s for it (`NightFlow ▸ Retry Seconds`). The night's tune is back 0.3 s after the load | — | — |

All three are arrangements of one CC0 track (`Tools/Audio/build_music.py`), so they share their melodies. Really different tunes need downloads:
`sources.md`. A reload (Retry, back to the barn) starts the music again from its beginning.

## Not heard yet (decided, not missing)

- `ChainGained` per score tick, `ChainScored`: the score popups already speak; a tally sound would fight the knocks.
- `PegFollowUpGranted`, `PegSocketSet` (debug), `NightPhaseChanged`: covered by the sounds around them.
- Pig voice, wolf voice, the wolf's chimney climb: need the narrator tone decided with Yam first (and no generated voices).

## WebGL budget (the plan the local half checks)

- **Voices:** 24 SFX voices + 3 music sources (for the crossfades) + 3 for the line's layer = 30 AudioSources, all created once at scene start (no runtime allocation).
  Per-cue limits and cooldowns mean a 20-robot chain plays about 4 knocks (+ their details) + 3 ticks at once, not 40.
- **Import settings (SFX):** mono, Force To Mono on, 44.1 kHz → **Override sample rate 22 050 Hz** for hits (they are short
  and bright enough), Load Type **Decompress On Load** (low latency, needed for hits), Compression **Vorbis q 0.5** for
  desktop; Web uses AAC whatever is set. Preload Audio Data on.
- **Import settings (music):** stereo, Load Type **Compressed In Memory** (Unity's advice for Web music), quality 0.4, keep the
  source a WAV for clean loop points.
- **Import settings (exceptions):** `pegRecharged` and `pegBonus` keep **44 100 Hz** (hiss and coins live above 8 kHz). `nightAmbience`, `nightWon`, `nightLost`, `dawnReached`, `postRunAppear`, `bigComboBoom`, `hourReached`, `breach`, `comboMilestone` → **Compressed In Memory**
  (`Piglings ▸ Test build ▸ Set up open scene` sets all of this):
  they are long and a few hundredths of a second late is fine.
- **Provenance data:** the WAVs handed over carry about 6 KB of C2PA metadata each (added by the outputs folder, not by the script). Leave it.
- **Memory estimate (216 clips, 2026-12-25):** on the Web, Decompress On Load clips are decoded to **32-bit float at the AudioContext's rate (usually
  48 kHz)**: 40 s of clips ≈ **7.7 MB**. The nine long cues stay compressed (≈ 0.4 MB), and so must the five music files (≈ 4.5 MB). **Total ≈ 12.6 MB of the
  15 MB budget**, our own estimate and not a browser limit. New long clips (pig voices, #124) go on the same list, `TestBuildTool.LongCues`. If it must shrink
  further: a lower music quality. #114 measures it in the browser (its tab memory), not only in Unity's Profiler.
- **iOS Silent Mode:** Unity's Web page notes that Decompress On Load clips may be inaudible on iOS in Silent Mode
  (Compressed In Memory ones play). Matters only if the itch build is played on iPhones; then the fix is a setting per clip.
- **Browser unlock:** browsers hold back all sound until the first click / key. The music is already running then, so it comes in with
  that click (the first one is in the barn). Check it in the browser (#114).
- **Web limits (Unity 6 manual, "Audio in Web"):** the mixer works for group volume only (no effects, no snapshots) — so the
  tiers are done in code (`Tier Steps` and the rest of the asset's Mix section, `mix.md`);
  pitch must be positive (`AudioMath.Pitch` clamps to ≥ Min Pitch).
- **Volumes (#182):** the asset holds the mix. The player's two levels, everything and the music, are in the profile (`NightSession.SoundLevel`, `MusicLevel`).