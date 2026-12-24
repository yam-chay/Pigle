# Settings menu — backlog (do not build yet)

Yam, 2026-12-24: "Save these things for a settings menu we'll build later, so we'll have exactly what's needed already in.
We don't build settings for a game that changes daily."

This is a list, not a design. When the settings menu is built, start from here. Add a row whenever a task leaves
something a player may want to turn down; don't build the toggle in that task. Issue: #111.

| Setting | What it does | Drives today (where a value exists) | Source |
|---|---|---|---|
| Reduce flashing | Caps every full-screen flash; can switch the screen flash off entirely | `NightLightingDefinition` ▸ Combo Flash On, Combo Screen Flash Alpha (director's values 0 / 1); bomb impact frame (`BlastFlash`, #101) | #105, #110 |
| Screen shake intensity | Scales camera shake, 0 = off | `VisualsDefinition` ▸ big-chain camera shake (`CameraShake`) | — |
| Hit-stop on / off | Turns the short freeze on hits off | Feel values for hit-stop (PR #99, not merged yet); Combo Freeze On (off by default) | #99, #105 |
| Lighting quality | Normal maps fast / accurate / off | URP 2D Renderer ▸ Normal Map Quality (set in `NightLightingTools`: 0 Fast, 1 Accurate, 2 Disabled) | #92, #105 |
| Audio volumes | Music, SFX, UI — one slider per mixer group | Mixer groups from the audio foundation | #109 |
| Colour-blind-safe danger colour | Swaps the danger line / warning red for a safe alternative | `NightLightingDefinition` ▸ Danger Warning Colour; danger line colour | #105 |

Not on the list on purpose: anything about balance or content. Those change daily.
