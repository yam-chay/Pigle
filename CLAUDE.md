# CLAUDE.md — working on Piglings

Piglings: 2D physics arcade/roguelike (Unity 6, URP 2D). A pig in the barn's roof hole throws stones at the wolf's
climbing robot-wolves; hit robots lose their grip, break into balls and knock others loose on the way down.
**Gravity is the weapon — chains are the game.**

## Start here — read little, look things up
1. This file, then your task's **card**: `Tools/card.sh get <issue>` (goal, what Yam approved and rejected, acceptance, current stage).
2. `Tools/doc.sh` lists the sections of `ARCHITECTURE.md` (it wins over this file). Read only the ones your task touches: `Tools/doc.sh "oak"`, `Tools/doc.sh "#173"`.
   **Always** read: "Layers", "Dependency rules", and every section your files belong to, before the first edit. Don't read the whole file.
3. `TASKS.md` is short: open work only. `Docs/Archive/` and `PROTOTYPE_V2.md` are history: search them when stuck, or when you are about to change something and don't know why it is that way.
Design lives in the GDD (Claude Docs).

**Reading less never means guessing.** Can't say why a thing is built as it is? Look it up. A number, colour or rule that Yam approved is never changed "while you're there".

## Stages, so a stop loses nothing
- Work in stages of one commit each; every stage compiles and passes CoreCheck. Push after each one.
- After each push update the card: what is done, what is next, anything decided on the way. Whoever continues reads the card and `git diff`, not your conversation.
- Before the PR, go over the card's acceptance list line by line and write in the PR what was checked, how, and what was not.

## Rules for all code
- Respect the layer references in ARCHITECTURE.md. If you need a forbidden reference, stop and explain why in the PR instead.
- No singletons, no static mutable state, no `Find*` lookups, no bootstrap. Scene objects get `NightSession` via `[SerializeField]`.
- One source of truth per thing. State machines: transitions only through `SetState` → `EnterState`.
- Events are immutable structs in `Piglings.Events`. Add a new event type rather than overloading an old one.
- Runtime ids are `GameId`, never `EntityId` (clashes with `UnityEngine.EntityId` in Unity 6.5).
- Every MonoBehaviour / ScriptableObject lives in its own file with the same name (Unity can't add it as a component otherwise — the old Zones.cs bug). Plain types (events, enums, structs) may share a file. CoreCheck enforces it.
- Engine-free assemblies: C# 9 max (Unity's compiler), no `UnityEngine`.
- Unity 6 API: `Rigidbody2D.linearVelocity` (not `velocity`); input via `UnityEngine.InputSystem`.
- Comments explain **why**, not what. Yam reads every change and wants to understand it — keep code plain over clever.
- Tune values in the Definition assets or Inspector, never by editing defaults in `.cs` files.

## Cloud sessions (claude.ai/code) — no Unity editor there
- ONLY touch: `*.cs`, `*.asmdef`, `*.md`, `Tools/**`.
- NEVER create or edit: `*.unity`, `*.prefab`, `*.asset`, `*.meta`, `*.anim`, `*.controller`, ProjectSettings/. Those need the editor.
- New `.cs` files are fine without `.meta` — Unity generates them when Yam pulls; he commits them afterward.
- Before opening a PR: `Tools/cc.sh` must pass (CoreCheck without NuGet; prints only the count and failures. No .NET in a fresh container? `apt-get install -y dotnet-sdk-8.0`). Add checks there for any Rules/Runtime/Events/Meta change (and the save file, `ProfileFile`).
- You can't compile Unity-side code (Simulation/Presentation/Definitions). Say so in the PR and list what Yam should verify in the editor.
- PR description: what changed, why, and what to test in play mode — in plain language.
- Delete the finished line from TASKS.md in the same PR. New knowledge goes in the matching section of ARCHITECTURE.md, replacing what it makes untrue: correct, don't append.
- A mistake that happened twice becomes a check in CoreCheck or a tool, not another paragraph.
- Before finishing a PR: merge the latest Production into the branch, then re-read in full every file that changed on both sides.

## Local sessions (VS Code + Claude Code + unity-mcp)
- Scene/prefab/import/layer work happens here.
- After merging a cloud PR: open Unity, let it import, commit the new `.meta` files.

## Reference
`Reference/CCTD/` holds read-only CCTD code to port from. Never edit it; never move it into Assets/.
