# Text pass 01 — every player-facing string, a glossary, a voice

Issue #85 (cloud half). Local half: #86. Branch `studio/85-text-pass-01`.

**Status: waiting for Yam to pick a voice (§3).** Nothing on screen changes in this PR: the code only gives every
string one home (§5). After the pick, the chosen column of §4 becomes the proposal, and #86 types it into the UI Texts
asset and the scene.

How to read the length column: `len` = characters as written today (a `{token}` counts as typed). Limit = `len` + 20 %
(rounded up), for layout safety. A proposal over the limit is marked † with **+N = characters over the limit** and says why
in its row; #86's screenshots are the real check.

---

## 1. Audit — every string the player can read

Sources read: `UiTextsDefinition.cs` (defaults), the UI Texts asset on TestNight (`Tests/DebugScenerio/UiTexts.asset` —
**what the player actually sees** when it differs from the default), every `.cs` in Presentation / Simulation, every
TMP text in `TestNight.unity` and `Prefabs/*.prefab`, the Peg definition assets.

Not found in the repo: **the Title scene and its tip cards** (M11.T8-c is deferred; TitleScreen.cs exists, its scene
doesn't). Their words can't be audited yet; §5 gives them a home with the wording from TitleScreen's tooltips.

Debug-only text (Debug Panel, context-menu previews, console logs, the save log) is not player-facing and is out of scope.

### 1a. UI Texts asset — the code fills these

`Where` = the view that writes it. `When` = when the player sees it. **Bold current** = the asset differs from the `.cs`
default; the asset wins.

| Key | Where | When | Current | len |
|---|---|---|---|---|
| `nothing` | post-run panels | a record or stat with no value yet | `—` | 1 |
| `oneWolf` | post-run (biggest chain, longest chain) | a chain of exactly one | `1 wolf` | 6 |
| `manyWolves` | same | a chain of 2+ | `{count} wolves` | 14 |
| `hourTitle` | NightScoreboard | top of the chalkboard, whole hour | **`HOUR {hour} · ×{mult} mult`** (default `HOUR {hour} · ×{mult}`) | 26 |
| `dawnTitle` | NightScoreboard | chalkboard title once dawn is reached | `DAWN` | 4 |
| `hourGap` | NightScoreboard | under the bar: the hour's score range | **`H{hour} goal: {from} to {to}`** (default `hour {hour} gap: {from} -> {to}`) | 27 |
| `scoreLine` | NightScoreboard | the score / next threshold | `{score} / {target}` | 18 |
| `scoreAtDawn` | NightScoreboard | the score after dawn | `{score}` | 7 |
| `throwRow` | NightScoreboard ▸ LAST THROWS | each chain's row, live and after | `{score} × {mult} × H{hour}` | 26 |
| `throwResult` | same | the row's result when the chain closes | `+{total}` | 8 |
| `bestRow` | NightScoreboard ▸ BEST TONIGHT | the night's best chain | `{score} × {mult} × H{hour} =` | 28 |
| `bestResult` | same | its result | `+{total}` | 8 |
| `popupRobot` | ScorePopupSpawner | at each wolf knocked loose | `{score} ×{mult}` | 15 |
| `popupPegMult` | same | at a Bouncy peg | `+{mult} mult` | 12 |
| `popupPegScore` | same | at a special peg that triggers | `+{score}` (not in the asset: default) | 8 |
| `popupPlainHold` | same | at a plain hold | `+{score}` | 8 |
| `popupChain` | same | the chain's close, above the pig | `{score} ×{mult} ×H{hour} = {total}` | 34 |
| `nightSign` | NightSignView | the barn room sign before the night | `NIGHT {night} · {hours} HOURS` | 29 |
| `nightTitle` | PostRunNightPanel | post-run, left panel title | `NIGHT {night}` | 13 |
| `resultDawn` | same | post-run headline after a win | `DAWN` | 4 |
| `resultOutOfStones` | same | post-run headline after a loss | `OUT OF STONES` | 13 |
| `hourDot` | same | the hour dots | `{hour}` | 6 |
| `hoursReached` | same | hours reached / hours in the night | `{reached} / {hours}` | 19 |
| `totalScore` | same | the night's score | `Total Score: {score}` | 20 |
| `hourRow` | same ▸ best throw each hour | row label | `H{hour}` | 7 |
| `biggestChain` | same | the night's biggest chain | `{wolves} · depth {depth}` | 24 |
| `stones` | same | stones thrown · stolen | `{thrown} · {stolen}` | 19 |
| `recordDepth` | PostRunRecordsPanel | deepest chain record | `depth {depth}` | 13 |
| `wolvesTonight` | PostRunProgressPanel | wolves dropped tonight | `+{count}` | 8 |
| `wolvesTotal` | same | wolves dropped all time | `{count} all time` | 16 |
| `stoneHits` | same | stone hits gained tonight | `+{hits} hits` | 12 |
| `stonesGrew` | same | the stone count rose tonight | `{before} → {after} stones` | 25 |
| `stoneCount` | same | the stone count stayed the same | `{count} stones` | 14 |
| `fullyEvolved` | same | the stone's last evolution reached | `fully evolved` | 13 |
| `nextEvolution` | same | the next evolution's stone count | `next: {stones} · evolve` | 23 |
| `evolutionPoint` | same ▸ evolution track | each point's label | `{stones}` | 8 |
| `copiesGrew` | same ▸ peg rows | a peg type gained copies | `{before} → {after}` | 18 |
| `copies` | same | copies owned | `{count}` | 7 |
| `pegUnlocked` | same | a peg type unlocked tonight | `unlocked by dawn on night {night}` | 33 |
| `pegNextFollowUp` | same | the next follow-up step | `{copies} = {count} in a row` | 27 |
| `pegAtMax` | same | a peg type at max copies | `max` | 3 |

### 1b. Strays — before this PR they lived outside the asset

| Was in | Where | When | Current | len | Now (§5) |
|---|---|---|---|---|---|
| PostRunView Inspector (TestNight) | post-run primary/secondary button | loss | `Retry night` | 11 | `buttonRetry` |
| same | same | loss / dawn | `To the barn` | 11 | `buttonToBarn` |
| same | same | dawn in the campaign | `Next night` (`.cs` default had `Next night ▸`; the scene's value is what shows) | 10 | `buttonNextNight` |
| DepthCardView code | DEPTH tutorial card | title / tips | `×{mult}` | 7 | `depthCardMult` |
| same | same | each row | `depth {depth}` | 13 | `depthCardDepth` |
| same | same | last row | `depth {depth}+` | 14 | `depthCardDeepest` |
| HoursCardView code | HOURS tutorial card | title / tips | `×{mult}` | 7 | `hoursCardMult` |
| same | same | each dot | `{hour}` | 6 | `hoursCardHour` |
| TestNight ▸ Canvas/StartNightButton | barn room | before each night | `Start night` | 11 | `labelStartNight` |
| TestNight ▸ Canvas/BackButton | barn room | before each night | `Back to Barn` | 12 | `labelBackToBarn` |
| TestNight ▸ Scoreboard/Frame/LastTitle | chalkboard | whole night | `LAST THROWS` | 11 | `labelLastThrows` |
| TestNight ▸ Scoreboard/BestTitle | chalkboard | whole night | `BEST TONIGHT` | 12 | `labelBestTonight` |
| TestNight ▸ RecordPanel/Title | post-run | always | `ALL-TIME RECORDS` | 16 | `labelRecordsTitle` |
| TestNight ▸ BestThrowRow/Label | post-run records | always | `best throw` | 10 | `labelBestThrow` |
| TestNight ▸ LongestChainRow/Label | same | always | `longest chain` | 13 | `labelLongestChain` |
| TestNight ▸ DeepestChainRow/Label | same | always | `deepest chain` | 13 | `labelDeepestChain` |
| TestNight ▸ BestNightScore/Label | same | always | `Best Night` | 10 | `labelBestNight` |
| TestNight ▸ each records row Badge (×4) | same | a record broken tonight | `NEW RECORD` | 10 | `labelNewRecord` |
| TestNight ▸ ProgressPanel/Title | post-run | always | `PROGRESS` | 8 | `labelProgressTitle` |
| TestNight ▸ ProgressPanel/StoneTitle | post-run | always | `Stones` | 6 | `labelStones` |
| TestNight ▸ ProgressPanel/Footer | post-run | always | `Upgrades are waiting in the barn` | 32 | `labelBarnFooter` |
| TestNight ▸ NightPanel/BestHourlyScore | post-run | always | `Best Score Per Hour` | 19 | `labelBestPerHour` |
| TestNight ▸ NightPanel/Hours/HoursReached | post-run | always | `Hours Reached` | 13 | `labelHoursReached` |
| ProgressBar prefab ▸ ReadyTag | any bar that fills to ready | a peg ready to level | `Ready` | 5 | `labelReady` |
| TestNight ▸ PegRow/PegBar (ProgressBar override) | post-run peg rows | a peg's bar fills | `Level Up` | 8 | `labelLevelUp` |
| TestNight ▸ ProgressPanel/StoneBar (ProgressBar override) | post-run stone hits bar | the stone's bar fills (+1 stone) | `Level Up` | 8 | `labelStoneGained` (own key since round 2, default `Level Up`; see §2) |
| TestNight ▸ ProgressPanel/EvoBar (ProgressBar override) | post-run evolution track | the stone evolved | `Evolved` | 7 | `labelEvolved` |
| Title scene (not built) | title | launch | `Play` · `Continue` · `Reset save` · `Start over? Your progress is lost.` · `Reset` · `Cancel` · `Next` | — | `title*` |

Peg names stay where they are — `PegDefinition ▸ Display Name` (the peg owns its name, ARCHITECTURE "who owns a
tunable value"): `Plain`, `Bouncy`, `Splitter`, `Bomb` (Bouncy is typed; the other three come from their ids).

Scene placeholders the code overwrites before the player sees them (not counted): NightSignLabel / GapText / ScoreText
`New Text`, the row mocks `9 wolves · depth 2`, `-620`, `104564`, `48,545`, `NIGHT 2`, `DAWN`, `Level 5 → 6`,
`+1 throw per hour on level 6`, `14 → 15 stones`, `+52 hits`, `Next Evolve: level 23`, `+141`, `1,204 all time`,
`14,140`, the button texts `REtry night` / `To the Barn`, the popup prefab's `10`. Their only risk: a broken wire shows
a mock. #86 can blank them.

---

## 2. Glossary — one term per thing

| Thing | Term (proposed) | Used today | Conflict |
|---|---|---|---|
| One run, dusk to dawn | **night** | night | — |
| A step of the night (a threshold crossed) | **hour** | `HOUR 2`, `H2`, `hour 2`, `Hours Reached` | **`H2` vs `HOUR 2` vs `hour`.** Proposal: the word `hour` everywhere; `H{n}` nowhere (see decision D2). |
| Winning the night | **dawn** | `DAWN` | — |
| Losing the night | **out of stones** | `OUT OF STONES` | Matches the rule (losses end at 0 stones). Breaches only steal. Both voices keep these exact words on the loss screen. |
| What the pig throws | **stone** | stone, stones | — |
| The act | **throw** | `best throw`, `LAST THROWS` | `best throw` and `LAST THROWS` show **chains** (a throw's whole result). Fine: one throw = one chain. Keep. |
| The stones on the perch | **the pile** | not shown in UI today | Code/docs term only. **Neither voice shows it** — the player is never taught it; the UI says **stones**. |
| Stones back at each hour | **refill** | not shown in UI today | — |
| A stone bar filling (+1 stone) | **+1 stone** | `Level Up` (StoneBar tag) | **Conflict:** the stone bar says "Level Up" but a full bar gives a stone. Fixed in code: the StoneBar tag now has its own key `labelStoneGained` (`UiLabel.StoneGained`, default still `Level Up`); both voices propose `+1 stone`. |
| Stone getting better | **evolve** | `evolve`, `Evolved`, `fully evolved` (+ the mock `Next Evolve: level 23`) | Stones **evolve**; pegs **level up**. Never "level" — and never "grow" — for a stone (players read stones, not levels — PostRunProgressPanel). |
| (not a term) | **grow** — not used | `stonesGrew`, `copiesGrew` are key names only; the player reads `14 → 15` | Round 1 used "grow" for both evolving and progress. Neither voice uses it now. |
| The enemy | **wolf / wolves** today | `1 wolf`, `wolves`, `wolves all time`; code, docs, asset: robot / WolfBot | **wolves vs robots** — see decision D1. |
| The villain | **the Big Bad Wolf** | not in UI | Needed once D1 is decided, so "wolf" doesn't mean two things. |
| A throw's falling cascade | **chain** | `longest chain`, `deepest chain`, biggest chain | — |
| Wolves in a chain | **chain length** (`{count} wolves`) | `longest chain` | — |
| Falls removed from the stone | **depth** | `depth 2` | 0 = hit by the stone. Not explained anywhere but the DEPTH card. Keep the word; the card teaches it. |
| A multiplier | **×** (and the word **mult** only for a peg's `+1 mult`) | `×2`, `×2 mult`, `+1 mult` | **The asset's `×{mult} mult` says it twice.** Proposal: `×{mult}` alone. |
| A placed special | **peg** | peg rows, `Level Up` | — |
| An empty socket / the plain one | **hold** | `plain hold` (popup tooltip), Peg name `Plain` | Plain pegs and holds are the same to the player. Keep `Plain` as the name; never show "hold". |
| Peg names | **Bouncy, Splitter, Bomb, Plain** | same | Names are fine; their voice could follow §3 (decision D4). |
| A peg type picked for the coming night (#107, proposed) | **in** | tag `In`; `pick 2 for the night` | Not "on the shelf": the player is looking at the board on the wall, the shelf is up on the roof. |
| Owning several of a peg | **copies** | `{count}`, `{before} → {after}` | — |
| A peg's follow-ups (placing it brings more of the same peg, one after another; one per few copies — `followUpEveryCopies`) | **in a row** | `6 = 2 in a row` | Opaque: says neither what "6" is nor what is in a row. Both voices now name both: copies, and pegs placed in a row (§4). |
| The night's points | **score** | `Total Score`, `Best Night`, `best throw` | `Best Night` = best night score. Keep `score` for the number, `night` for the record name. |

Case rule (proposed, both voices): panel titles and headlines **ALL CAPS** (this includes the chalkboard's hour title);
buttons, tags and row labels **Sentence case**; numbers bare. Conflicts today: `Back to Barn` vs `To the barn`; `Best Night` vs `best throw`; `Total Score:`.

---

## 3. Voice — two samples, same six lines

Same six lines, held to the same rules so they compare like with like: both follow the glossary (§2) and the case rule,
and every line sits at about the same length in A and B. Tokens kept.

**A — The farmyard narrator.** Dry, storybook, third person. Says what happened like an old fable told straight.
Numbers do the bragging; the narrator never shouts: **no `!` anywhere**. (Closest to PvZ's almanac and Balatro's deadpan.)

**B — The pig talking.** First person, cheeky, a little panicked, proud of himself. **One `!` (or `?!`), only on result
headlines**: the night's result (`resultDawn`, `resultOutOfStones`, the chalkboard's `dawnTitle`) and the new-record
badge. Nowhere else — not on tags, rows, buttons or the hour title. (Closest to Crazy Dave.)

| # | Line | Current | len → limit | **A — narrator** | len | **B — the pig** | len |
|---|---|---|---|---|---|---|---|
| 1 | Dawn result (`resultDawn`) | `DAWN` | 4 → 5 | `DAWN BREAKS` ¹ | 11 † +6 | `I SEE DAWN!` ¹ | 11 † +6 |
| 2 | Out-of-stones result | `OUT OF STONES` | 13 → 16 | `OUT OF STONES.` | 14 | `OUT OF STONES?!` | 15 |
| 3 | Hour reached (`hourTitle`) | `HOUR {hour} · ×{mult} mult` | 26 → 32 | `HOUR {hour} STRIKES · ×{mult}` | 29 | `HOUR {hour} · MY THROWS ×{mult}` | 31 |
| 4 | New record (badge) | `NEW RECORD` | 10 → 12 | `NEW BARN RECORD` | 15 † +3 | `NEW BEST EVER!` | 14 † +2 |
| 5 | Stone evolved (tag) | `Evolved` | 7 → 9 | `It evolved` | 10 † +1 | `Evolved it` | 10 † +1 |
| 6 | Peg unlocked | `unlocked by dawn on night {night}` | 33 → 40 | `earned at dawn, night {night}` | 29 | `mine since dawn, night {night}` | 30 |

¹ Over the limit in both, by the same amount: a 4-letter result can't carry any voice. It's the post-run headline (one
line, the biggest text). #86's screenshot decides; fallback A `DAWN.` / B `DAWN!`. Both keep the glossary word **dawn**.
Row 4 keeps **new** in both: the panel is all records, so the badge must say *this one is new tonight*.

My read, once (the pick is Yam's), re-read after the two voices were evened out: with B held to its own rule it no
longer shouts, so "B tires fast" (round 1) no longer holds — that was the extra `!`s, not the pig. The real difference
now is **who speaks**:
- **A** keeps the fable's frame — the hour *strikes*, dawn *breaks*, the records are the *barn's* — in the fewest
  words, and its flat tone sits quietly next to busy numbers on screens the player sees every night.
- **B** gives the game a face: every line is the pig's own (`MY THROWS`, `Evolved it`, `I SEE DAWN!`). It's the
  stronger voice for clips and posts (the checker's marketing read on PR #90), but `MY` / `I` on the always-on chalkboard and
  records costs 2-3 characters a line and makes the whole UI about him.

I still lean **A** for the UI, but it's close now. The hybrid is the cheapest way to get both: A for the chrome, B only for
the three result moments (`I SEE DAWN!`, `OUT OF STONES?!`, `NEW BEST EVER!`) — where the pig's reaction *is* the
news. Say if you want it.

---

## 4. Old → new, every string, both voices

After the pick, only the chosen column ships. `=` means keep as it is (numbers carry the meaning). Rows marked †
go over the limit (+N = characters over); the reason is in the row. Both columns follow §2 and §3's rules.

### Night — chalkboard and popups

| Key | Current | A — narrator | B — the pig |
|---|---|---|---|
| `hourTitle` | `HOUR {hour} · ×{mult} mult` | `HOUR {hour} STRIKES · ×{mult}` | `HOUR {hour} · MY THROWS ×{mult}` |
| `dawnTitle` | `DAWN` | `DAWN` = | `DAWN!` (a result headline: B's one `!`) |
| `hourGap` | `H{hour} goal: {from} to {to}` | `hour {hour}: {from} to {to}` | `hour {hour}: {from} to {to}` |
| `scoreLine` | `{score} / {target}` | = | = |
| `scoreAtDawn` | `{score}` | = | = |
| `throwRow` | `{score} × {mult} × H{hour}` | `{score} × {mult} × {hourMult}` (D2) | same as A |
| `throwResult` | `+{total}` | = | = |
| `bestRow` | `{score} × {mult} × H{hour} =` | `{score} × {mult} × {hourMult} =` (D2) | same as A |
| `bestResult` | `+{total}` | = | = |
| `popupRobot` | `{score} ×{mult}` | = | = |
| `popupPegMult` | `+{mult} mult` | = | = |
| `popupPegScore` | `+{score}` | = | = |
| `popupPlainHold` | `+{score}` | = | = |
| `popupChain` | `{score} ×{mult} ×H{hour} = {total}` | `{score} ×{mult} ×{hourMult} = {total}` (D2) | same as A |
| `labelLastThrows` | `LAST THROWS` | `LAST THROWS` = | `MY LAST THROWS` (14, at the limit) |
| `labelBestTonight` | `BEST TONIGHT` | = | `MY BEST TONIGHT` (15, at the limit) |

### Barn room

| Key | Current | A — narrator | B — the pig |
|---|---|---|---|
| `nightSign` | `NIGHT {night} · {hours} HOURS` | `NIGHT {night} · {hours} HOURS TILL DAWN` † (+4: the sign is the one place that tells the goal) | `NIGHT {night} · {hours} HOURS TO GO` (35, at the limit) |
| `labelStartNight` | `Start night` | `Let night fall` | `Bring it on` |
| `labelBackToBarn` | `Back to Barn` | `Back to the barn` † (+1: case rule + matches the post-run button) | `Back to the barn` † (same) |

### Post-run — the night

| Key | Current | A — narrator | B — the pig |
|---|---|---|---|
| `nightTitle` | `NIGHT {night}` | = | = |
| `resultDawn` | `DAWN` | `DAWN BREAKS` † +6 (see §3) | `I SEE DAWN!` † +6 |
| `resultOutOfStones` | `OUT OF STONES` | `OUT OF STONES.` | `OUT OF STONES?!` |
| `hourDot` | `{hour}` | = | = |
| `labelHoursReached` | `Hours Reached` | `Hours held` | `Hours I held` |
| `hoursReached` | `{reached} / {hours}` | = | = |
| `totalScore` | `Total Score: {score}` | `Score: {score}` | `Score: {score}` |
| `labelBestPerHour` | `Best Score Per Hour` | `Best throw each hour` | `Best throw each hour` |
| `hourRow` | `H{hour}` | `Hour {hour}` † (+2: D2, the H goes; the column has room — check in #86) | same as A |
| `biggestChain` | `{wolves} · depth {depth}` | = | = |
| `stones` | `{thrown} · {stolen}` | `{thrown} thrown · {stolen} stolen` † (+10: today the two numbers have no names; the row label doesn't exist) | same as A |

### Post-run — records

| Key | Current | A — narrator | B — the pig |
|---|---|---|---|
| `labelRecordsTitle` | `ALL-TIME RECORDS` | `BARN RECORDS` | `MY RECORDS` |
| `labelBestThrow` | `best throw` | `Best throw` | `Best throw` |
| `labelLongestChain` | `longest chain` | `Longest chain` | `Longest chain` |
| `labelDeepestChain` | `deepest chain` | `Deepest chain` | `Deepest chain` |
| `labelBestNight` | `Best Night` | `Best night` | `Best night` |
| `labelNewRecord` | `NEW RECORD` | `NEW BARN RECORD` † +3 (keeps **new**: every row here is a record; the badge says this one is tonight's) | `NEW BEST EVER!` † +2 (same) |
| `recordDepth` | `depth {depth}` | = | = |
| `oneWolf` / `manyWolves` | `1 wolf` / `{count} wolves` | per D1 | per D1 |
| `nothing` | `—` | = | = |

### Post-run — progress

| Key | Current | A — narrator | B — the pig |
|---|---|---|---|
| `labelProgressTitle` | `PROGRESS` | `THE HARVEST` † (+1: a farm word for what the night brought in; never "grow", §2) | `LOOT` |
| `wolvesTonight` | `+{count}` | = | = |
| `wolvesTotal` | `{count} all time` | `{count} in all` | `{count} so far` |
| `labelStones` | `Stones` | = | `My stones` † (+1) |
| `stoneHits` | `+{hits} hits` | = | = |
| `stonesGrew` | `{before} → {after} stones` | = | = |
| `stoneCount` | `{count} stones` | = | = |
| `fullyEvolved` | `fully evolved` | `as good as stones get` † (+5: the end state deserves a line) | `can't get any better` † (+4, same) |
| `nextEvolution` | `next: {stones} · evolve` | `evolves at {stones}` | same as A (keeps **evolve**) |
| `evolutionPoint` | `{stones}` | = | = |
| `labelEvolved` | `Evolved` | `It evolved` † (+1) | `Evolved it` † (+1) |
| `labelReady` | `Ready` | = | = |
| `labelLevelUp` | `Level Up` | `Level up` | `Level up` |
| `labelStoneGained` (new key, StoneBar) | `Level Up` | `+1 stone` | `+1 stone` |
| `copiesGrew` / `copies` | `{before} → {after}` / `{count}` | = | = |
| `pegUnlocked` | `unlocked by dawn on night {night}` | `earned at dawn, night {night}` | `mine since dawn, night {night}` |
| `pegNextFollowUp` | `{copies} = {count} in a row` | `{copies} copies: {count} pegs in a row` † (+5: names both numbers — copies owned, pegs placed in a row) | `at {copies}, I place {count} in a row` † (+4, same) |
| `pegAtMax` | `max` | `full` | `maxed` † (+1) |
| `labelBarnFooter` | `Upgrades are waiting in the barn` | `Upgrades wait in the barn` | `My upgrades wait in the barn` |
| `buttonRetry` | `Retry night` | `Try the night again` † (+5: a button has room; check in #86) | `Let me try again` † (+2, same) |
| `buttonToBarn` | `To the barn` | = | `Back to the barn` † (+2) |
| `buttonNextNight` | `Next night` | `On to night {night}`? — **no token there today; keep `Next night`** | = |

### Tutorial cards and title (title scene not built — wording waits for M11.T8-c)

| Key | Current | A — narrator | B — the pig |
|---|---|---|---|
| `depthCardMult` / `hoursCardMult` | `×{mult}` | = | = |
| `depthCardDepth` / `depthCardDeepest` | `depth {depth}` / `depth {depth}+` | = | = |
| `hoursCardHour` | `{hour}` | = | = |
| `titlePlay` | `Play` | `Begin` | `Let's go` |
| `titleContinue` | `Continue` | = | `Back to it` |
| `titleResetSave` | `Reset save` | `Start over` | `Start over` |
| `titleResetQuestion` | `Start over? Your progress is lost.` | `Start over? The barn forgets everything.` | `Start over? I'll forget everything.` |
| `titleResetConfirm` / `titleResetCancel` | `Reset` / `Cancel` | `Start over` / `Keep it` | `Do it` / `No way` |
| `titleNextTip` | `Next` | = | `Got it` |

---

## 5. Code in this PR (cloud)

- `UiTextsDefinition` gains every stray of §1b: post-run buttons, the two tutorial cards' templates, 18 fixed labels,
  7 title-screen texts, `labelStoneGained` (round 2: the stone bar's own tag, default `Level Up`), and `Label(UiLabel)`. **Defaults = today's text**, so nothing changes until the asset does.
- `UiLabel` enum (append-only, it's saved in scenes as a number; `StoneGained` was appended last) + `UiTextLabel` component: put it on a fixed TMP text,
  pick the key, assign the UI Texts asset; it writes once at Start. Not attached = the scene's text stays (so this PR
  changes nothing on screen).
- `PostRunView` reads its button words from the asset; its three Inspector strings are gone. The scene's values were
  `Retry night` / `To the barn` / `Next night` — the new defaults, so nothing to re-enter.
- `DepthCardView` / `HoursCardView` read their templates from the asset. Their `×` numbers now go through
  `Numbers.Mult` (invariant culture) like every other mult — the same text on any machine whose decimal point is `.`.

## 6. Decisions for Yam

- **D0 — the voice:** A (narrator), B (the pig), or the hybrid.
- **D1 — wolves or robots?** The UI says `wolves`; the code, the assets and the story say robots built by the Big Bad
  Wolf. Options: keep `wolf / wolves` (short, already learnt); `wolfbot / wolfbots` (says what they are, +3 letters);
  `bot / bots`. Recommendation: `wolfbot` — then "the Wolf" can mean the boss without confusion.
- **D2 — the hour in the score rows:** today `× H2` shows the hour's *number*; the row means the hour's *multiplier*.
  Proposal: show the multiplier itself (`× 1.5`, the `{hourMult}` token the code already fills). Same math, different
  number on screen — that's why it's your call (the Issue rules out changing what a number means).
- **D3 — length overruns:** the † rows. OK to try them in #86 and cut only what overflows?
- **D4 — peg names in the voice?** Out of this pass unless you say so (they live in each peg's asset).

## 7. For #86 (local), after the pick

1. Type the chosen column into `UiTexts.asset` (TestNight ▸ NightSession ▸ Ui Texts). Unchanged rows need nothing.
2. Add a `UiTextLabel` to each fixed label of §1b (key + the same asset). The ProgressBar prefab's ReadyText gets
   `Ready`; in TestNight, PegBar gets `LevelUp`, StoneBar gets `StoneGained`, EvoBar gets `Evolved` (as overrides on those instances).
3. Blank the placeholder mocks listed in §1 if you like (optional).
4. Screenshots at 1280×720 per the Issue; list overflow there instead of shortening silently.
