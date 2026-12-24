# Licence log — every sound in the game

One row per file in `Assets/_Piglings/Audio/`, added **in the same commit as the file** (audio principle P-audio-001).
No row, no sound. A file that is an edit or a layer of several downloads lists every source, one row each, same file name.

Allowed licences: **CC0 1.0**, **Kenney (CC0)**, **Sonniss GDC** (royalty-free, no attribution; no redistribution — never
commit the original bundle files). Anything else (CC-BY, CC-BY-NC, "free for personal use", unknown) is not used.
"Checked" = the date someone opened the source page and saw the licence on it.

| File (in Assets/_Piglings/Audio) | Cue | Source (pack / sound name) | URL (the page, not the download link) | Author | Licence | Checked | Edits (commands, or "none") |
|---|---|---|---|---|---|---|---|
| *example:* `SFX/knock_01.wav` | knock | Kenney Impact Sounds — impactMetal_medium_000 + impactPlank_light_002 | https://kenney.nl/assets/impact-sounds | Kenney | CC0 1.0 | 2026-12-24 | `sox -m a.wav b.wav -c 1 knock_01.wav norm -1` |

<!-- Rows start here. Delete the example row once the first real one is in. -->
