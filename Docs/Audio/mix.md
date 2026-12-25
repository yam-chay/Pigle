# The mix: who is heard over whom (#123)

Yam, after test build 2 (2026-12-25): the volumes need work, sounds trample each other, and the warning line annoys, because he *wants* wolfbots high.
The values live on the `AudioDefinition` asset (Mix, The line, and each cue's `Tier`). This page says why. Every sound: `sound-list.md`.

## The table

- **Volume** = the cue's own, 0..1. **Over music** = measured in a simulated 25-robot chain, night tune 1, median dB (the high wolfbot and stolen stone: in the quiet stretch).
- **Band** = where the middle 80 % of the sound's energy lies (Hz, measured on the clips, before the game's pitch changes).
- **Position**: *where it happens* = left or right by its place in the barn, 60 % at the walls. *Middle* = always centred.

| Tier | Sound | Role | Volume | Over music | Band | Position | Who steps back |
|---|---|---|---|---|---|---|---|
| **1 Moment** | Big combo boom | the chain's payoff | 1.0 | +23 | 136–932 | middle | all tiers below, for 0.4 s: Key to 70 %, Hit 50 %, Small and Far 35 %; deeper for a bigger chain (× 0.6 at 25). Music to 35 % |
| | Bomb | the blast | 0.9 | +21 | 66–260 | where it happens | the same, never deeper |
| | Combo sting, hour, dawn, won, lost | the night's news | 0.6–1.0 | not simulated | 236–1054 | middle | the same |
| **2 Key** | Breach | a loss | 0.45 | +14 | 362–2346 | middle | for 0.08 s: Hit 70 %, Small 50 %, Far 35 % |
| | Stone stolen | a loss | 0.45 | +9 | 1150–7174 | middle | the same |
| | Breach is near | the only warning | 0.9 | +12 | 180–256 | middle | the same |
| | Gold peg, gravity peg, stone split | a prize | 0.8 | +13, –, +12 | 658–5380, 114–936, 72–404 | where it happens | the same |
| | High wolfbot knocked off | the prize for waiting | 0.7 | +8 | 506–3098 | where it happens | the same |
| **3 Hit** | Knock | the chain's melody | 1.0 | +13 | 108–1332 | where it happens | for 0.08 s, by strength: Small 70 %, Far 50 %. Music to 60 % |
| | Stone on wall | your throw's strength | 0.95 | +13 | 86–376 | where it happens | the same |
| | Ball on wall, robot hit | the chain's strength | 0.5, 0.8 | +10 | 108–1998, 68–2220 | where it happens | the same |
| | Bouncy peg, splitter | what your peg did | 1.0, 0.8 | +13, +14 | 276–840, 2170–2366 | where it happens | the same, music stays |
| | Throw | your hand | 0.6 | 0 | 112–3776 | middle | the same, music stays |
| **4 Small** | Stone on hold, ball on ball | texture | 0.9, 0.38 | +11, +8 | 162–544, 926–4592 | where it happens | Far 70 %. Ball on ball also dips the music, to 60 % |
| | Ball on hold, ball lands | texture | 0.4, 0.45 | 0, -3 | 128–1766, 70–116 | where it happens | Far 70 % |
| **5 Far** | Night creaks | the place | 0.3 | not simulated | 90–730 | middle | nobody |
| **Music** | Night tune | the bed | bus 0.32 | 0 | full, less at 2 kHz | stereo | dips under Moments and hard hits, back over 1.2 s |
| | The line's layer | tension | 0.9 of the tune's | under the tune | 90–700 | middle | dips with the tune |

Two rules inside a tier. **Equals never lower each other**, so a chain's knocks stay a melody. **A crowd gets quieter**: each further copy of a sound
that is already playing is 80 % of the last. Small and Far sounds that would come out below 0.035 are not played at all.
Buttons are outside the tiers.

## The line

| | Before | Now |
|---|---|---|
| A wolfbot reaches the line | an alarm, every time | nothing by itself |
| Several are up there | an alarm for each | a low layer of the same tune swells, over 3 s, and is full at 4 wolfbots. It starts 1.5 units below the line, so nothing jumps |
| One is 0.7 units below the roof | nothing new | two soft low wooden notes, once; again only after 6 s with nobody that close |
| You knock one off from above the line | an ordinary knock | the knock, then a small falling bell: waiting paid off |

## What the choices rest on

| Choice | Published source | What it says |
|---|---|---|
| Important sounds push the rest down; importance is set apart from loudness | [Audiokinetic: Wwise HDR, best practices](https://www.audiokinetic.com/en/blog/wwise-hdr-overview-and-best-practices-for-game-mixing). The idea came to games with [DICE's Frostbite, GDC 2009](https://ea.com/frostbite/news/how-hdr-audio-makes-battlefield-bad-company-go-boom) (only the summary was read) | A louder-ranked sound lowers those ranked under it, further the lower they rank. Let the start of a sound do the pushing, not its tail |
| Rank by what the player must know | [PC Gamer on Overwatch](https://pcgamer.com/how-overwatch-uses-sound-to-pinpoint-threats-you-cant-see) | The game ranks enemies by threat and turns the lesser ones down |
| The combo is notes on a scale, and the music leaves it room | [Audiokinetic: Peggle Blast](https://blog.audiokinetic.com/en/peggle-blast-peg-hits-and-the-music-system) | Each peg hit takes the next note of a scale that fits the music at that moment. (Ours is one fixed scale, not matched to the tune's chord) |
| Tension is a layer of the tune | [Game Developer: vertical layering, GDC 2021](https://www.gamedeveloper.com/game-platforms/pure-vertical-layering-for-game-music-composers-from-spyder-to-sackboy-gdc-2021-) | Parts of one piece run in sync, and the game brings them in and out for intensity and progress |
| One warning, only when true, and soft | [Edworthy, medical alarms review](https://pmc.ncbi.nlm.nih.gov/articles/PMC3628049/) | People answer an alarm about as often as it proves right; softer ones are suggested to cut the irritation. Hospitals, not games |
| All of it done per voice, in code | [Unity 6 manual: Audio in Web](https://docs.unity3d.com/6/Documentation/Manual/webgl-audio.html) | In the browser the mixer changes volume and nothing else |

The numbers themselves (70 / 50 / 35 %, 0.08 s, 4 wolfbots) are ours: chosen by measuring, **not yet heard by anyone in the game**.

**Left and right may not work in the browser.** Unity's list for the Web leaves out stereo pan, and [developers reported it missing](https://discussions.unity.com/t/webgl-pan-stereo/735054)
between 2019 and 2023. So nothing depends on it: levels were measured in mono. Check it in the itch build.

## Before and after

`Tools/Audio/measure_mix.py`: the same invented events through both mixes, 100 chains of 25 and 20 quiet stretches of 30 s. **A simulation, not the game.**
"In the mix" = against everything else playing at that moment, dB; under about -6 a sound is mostly covered. Night tune 1:

| Dense chain | In the mix, before | after |
|---|---|---|
| Bomb | +1.7 | **+9.1** |
| Breach | -5.1 | **+2.0** |
| Gold peg | -5.0 | **-1.3** |
| Bouncy peg | -8.9 | **-1.9** |
| Stone split | -8.6 | **-3.4** |
| Stone on hold | -9.8 | **-4.3** |
| Stone on wall | -3.6 | -2.2 |
| Knock | -1.4 | -1.1 |
| Ball on wall | -3.5 | -4.3 |
| Robot hit | -5.3 | -5.8 |
| Ball on ball | -4.6 | -6.4 |
| Ball on hold | -11.6 | -14.7 |

The last four paid for the rest, on purpose. The knock is also 1.5 dB lower over the music (+14.7 → +13.2). Loudest moment: median 0.70 → 0.69 of full
scale, worst 0.96 → 0.97 (tune 2: 0.98 → 0.99), no chain over it in 100.

| Quiet stretch, 30 s, a wolfbot at the line every 1.6 s | Before | After |
|---|---|---|
| Warnings | 14.8 | 1.0 |
| Time a warning is sounding | 28 % | 1 % |
| The music's level (100 % = never pushed down) | 71 % | 92 % |
| Knock, in the mix | +12.8 | +15.2 |

To measure again, give the tool a **complete** SFX folder. A delivery folder holds only what changed.
