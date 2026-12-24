# Barn pickers — new strings (#107 / #108)

Voice: narrator (A) — this is UI chrome (Yam's hybrid pick, #85). Case rule from text pass 01: titles ALL CAPS, rows and
tags Sentence case, numbers bare. Every string is a field on the UI Texts asset (▸ Barn pickers, ▸ Fixed labels); these
are the code defaults, so the asset shows them until edited.

| Key | Default | Where |
|---|---|---|
| `labelNightMapTitle` | `THE NIGHTS` | night map title |
| `nightMapName` | `Night {night}` | a night's row |
| `nightMapContents` | `{hours} hours · {slices} slices · {wolfbots}` | what's in it (Tower Height = slices, the Robot's Display Name) |
| `nightMapRewardOpen` | `Dawn unlocks {rewards}` | an open night |
| `nightMapNothingNew` | `Dawn unlocks nothing new` | an open night with no unlock |
| `nightMapRewardWon` | `Dawn reached · unlocked {rewards}` | a won night |
| `nightMapWon` | `Dawn reached` | a won night with no unlock |
| `nightMapLocked` | `Locked · win night {night} first` | a locked night |
| `rewardPeg` / `rewardOneSlice` / `rewardSlices` / `rewardJoin` | `{peg}` / `1 slice` / `{count} slices` / ` + ` | the rewards, e.g. `Bomb + 2 slices` |
| `labelTonight` | `Tonight` | tag on the save's night |
| `labelPegPickerTitle` | `PEGS` | peg picker title |
| `pickerOneCopy` / `pickerCopies` | `1 copy` / `{count} copies` | an owned peg |
| `pickerLocked` | `Locked` | a locked peg / weapon |
| `pickerUnlockOn` | `Dawn on night {night} unlocks it` | a locked peg |
| `labelWeaponPickerTitle` | `WEAPONS` | weapon picker title |
| `labelEquipped` | `Equipped` | tag on the weapon the pig throws |
| (reused) `stoneCount`, `nextEvolution`, `fullyEvolved` | `{count} stones`, `next: {stones} · evolve`, `fully evolved` | a weapon's row |
| `RobotDefinition ▸ Display Name` | `wolfbots` | the night's enemy (data on the robot, not UI Texts) |
| `ThrowableDefinition ▸ Display Name` | empty → `Stone` | the weapon's name |

## Proposed terms (new to the player — Yam decides)

- **slice / slices** — the tower's floors. Until now only the drag-and-drop picker showed them, with no word on screen.
  The night map needs a word for "how tall is this night's tower" and for slice rewards. Alternatives: `floors`, `walls`.
- **Tonight** — the night the barn is getting ready for (the save's night).
- **Equipped** — the weapon the pig throws.
- **THE NIGHTS** — the map's title. The player never reads "night map" or "level".
