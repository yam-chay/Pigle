# Barn pickers — new strings (#107 / #108)

Voice: narrator (A) — this is UI chrome (Yam's hybrid pick, #85). Case rule from text pass 01: titles ALL CAPS, rows and
tags Sentence case, numbers bare. Every string is a field on the UI Texts asset (▸ Barn pickers, ▸ Fixed labels); these
are the code defaults. The new fields aren't in the UI Texts asset yet, so Unity fills them with these defaults when it
loads the asset — no asset edit is needed for them to show (#112: only open the asset and save it, so they're written in).
Reused keys show what the asset already says (marked "asset").

**Since #181** the panels' texts are gone from the code (nothing had read them since #125 and #159): `nightMap…`, `reward…`, `picker…`, `pegPickerPick`, `pegPlaceEmpty`, `pegShelfFull`, `pegLastOne`. The rows stay here as a record.

| Key | Default | Where |
|---|---|---|
| `labelNightMapTitle` | `THE NIGHTS` | night map title |
| `nightMapName` | `Night {night}` | a night's row |
| `nightMapContents` | `{hours} hours · {slices} slices · {wolfbots}` | what's in it (Tower Height = slices, the Robot's Display Name) |
| `nightMapRewardOpen` | `Dawn unlocks {rewards}` | an open night |
| `nightMapNothingNew` | `Dawn unlocks nothing new` | an open night with no unlock |
| `nightMapRewardWon` | `Dawn reached · unlocked {rewards}` | a won night |
| `nightMapWon` | `Dawn reached` | a won night with no unlock |
| `nightMapLocked` | `Locked · dawn on night {night} opens it` | a locked night (glossary: **dawn**, never "win") |
| `rewardPeg` / `rewardOneSlice` / `rewardSlices` / `rewardJoin` | `{peg}` / `1 slice` / `{count} slices` / ` + ` | the rewards, e.g. `Bomb + 2 slices` |
| `labelTonight` | `Tonight` | tag on the save's night |
| `labelPegPickerTitle` | `PEGS` | peg picker title |
| `pegPickerPick` | `{title} · pick {count} for the night` | the peg picker's title line, e.g. `PEGS · pick 2 for the night` |
| `labelPegIn` | `In` | tag on a type that goes into the night |
| `pegPlaceEmpty` | `Empty` | a place on the shelf with nothing in it (the boxes under the title) |
| `pegShelfFull` | `Take one off first` | on the row clicked, when the shelf is full |
| `pegLastOne` | `At least one goes in` | on the row clicked, when it's the only type in |
| `pegNew` | `New` | a type a dawn unlocked, until the player has been in the picker (its row, and on the barn's pegboard) |
| `pickerOneCopy` / `pickerCopies` | `1 copy` / `{count} copies` | an owned peg |
| `pickerLocked` | `Locked` | a locked peg / weapon |
| `pickerUnlockOn` | `Unlocks at dawn, night {night}` | a locked peg (same family as the approved `pegUnlocked`: "earned at dawn, night {night}") |
| `stonePieces` / `stonePoints` / `stoneSize` / `stoneWeight` / `stonePile` / `stonePerHour` | `PIECES` / `POINTS` / `SIZE` / `WEIGHT` / `PILE` / `PER HOUR` | the stone choice's six bars (#159) |
| `stoneLocked` | `?` | the sign under a locked sack (#159) |
| `labelWeaponPickerTitle` | `WEAPONS` | not shown since #159 (nor are the weapon rows' texts below) |
| `labelEquipped` | `Equipped` | tag on the weapon the pig throws |
| (reused) `stoneCount` | asset: `{count} stones` | a weapon's detail |
| (reused) `nextEvolution` | asset: `evolves at {stones}` (code default `next: {stones} · evolve`) | a weapon's note |
| (reused) `fullyEvolved` | asset: `as good as stones get` (code default `fully evolved`) | a weapon's note at the last evolution |
| `RobotDefinition ▸ Display Name` | `wolfbots` | the night's enemy (data on the robot, not UI Texts) |
| `ThrowableDefinition ▸ Display Name` | empty → `Stone` | the weapon's name |

## Proposed terms (new to the player — Yam decides)

- **slice / slices** — kept for now; Yam decides slices vs **floors** (the checker reads floors as faster for a new player).
  The tower's floors. Until now only the drag-and-drop picker showed them, with no word on screen.
  The night map needs a word for "how tall is this night's tower" and for slice rewards. Alternatives: `floors`, `walls`.
- **Tonight** — the night the barn is getting ready for (the save's night).
- **In** — a peg type picked for the coming night.
- **New** — a peg type unlocked since the player's last visit to the picker.
- **Equipped** — the weapon the pig throws.
- **THE NIGHTS** — the map's title. The player never reads "night map" or "level".
