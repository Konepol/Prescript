---
name: prescript-dev
description: How to build, change, test and ship the Prescript Unity game. Use for any work in G:\GameProject\Prescript (gameplay, characters, environment, shaders, UI, playtests, builds). Read the project rules in CLAUDE.md first.
---

# Prescript development

The game's design and art rules are in the repo's `CLAUDE.md`. This skill covers how the work gets done.

## Order of work
1. **Design first.** New features or looks are agreed with the developer, then written into the design docs (with their OK on the wording).
2. **Small sample first.** New art goes into one sample in `Assets/_Prescript/Scenes/AssetSamples.unity` (Prescript ▸ Build Asset Samples). Bigger samples or a hub rollout only after the developer confirms.
3. **Build.** Change the builders and runtime scripts, keeping everything the builders make editable by hand in Unity.
4. **Test what changed.** Test only the mechanic or look the change touches, and confirm it works. Run all five nights only when the developer asks.
5. **Commit locally, one change per commit.** Never push, merge or publish unless asked. Leave `Prescript GDD.md` alone unless the developer confirmed the edit.

## Painted models (Maya)
- Texture detail by importance: important characters (Pip, Celine, Hwan, the player's hands) get the detailed painted texture; ordinary NPCs get the base painted texture; detail for buildings and props is decided with the developer piece by piece.
- Models are built by Python scripts in `Art/Maya/` and run headless: `MAYA_APP_DIR='C:\Users\HP\maya' "/c/Program Files/Autodesk/Maya2026/bin/mayapy.exe" -u <script>.py`. Without `MAYA_APP_DIR`, Maya waits on a folder dialog (the Documents path has Thai letters).
- The light, shadow and ink lines are painted into each model's texture (`paint_*.py`, numpy, `detail="hero"` or `"npc"`). In Unity the material uses ToonShade/Stylized with `_PaintedLight` 1, so the shader adds only the outline, highlights, rim and lamps.

## Where things are (`PrescriptGame/Assets/_Prescript`)
- `Scripts/Editor/PrescriptHubBuilder.cs`: builds the hub scene (`Prescript ▸ Build Graybox Hub`).
- `Scripts/Editor/LowPoly.cs`: the low-poly kit (`Person`, `MergeBody`, `MergeStatic`, `Lathe`, `Prism`, `Ball`, `Longsword`, painted materials). A character's merged skinned mesh is named `Model`; legs hang from `HipL`/`HipR`, and `Torso`, `Head` and `LookPoint` keep their names because runtime code finds them.
- `Scripts/Editor/AssetSamples.cs`: the samples scene and its shots.
- `Scripts/Editor/HubShots.cs`: hub stills. `HubShots.Shots(only, phase)` writes `Temp/HubShots/{view}_{phase}.png`; phase is a `DayPhase` name.
- `Scripts/Editor/Playtest.cs`: scripted nights.
- `Scripts/Runtime/`: gameplay (`Prescripts/`, `World/`, `Player/`, `Core/`, `UI/`, `Audio/`).
- `Shaders/ToonShade/`: the developer's painted shader (copied from their ToonShade project), used on everything but the wet ground.
- `Art/Maya/`: the Maya build scripts (`build_character.py`, `build_backstreet.py`, `build_props.py`, `build_lamp.py`, `build_bakery.py`), run headless with mayapy; they write the models and painted textures into `Assets/_Prescript/Models`.

## Unity from the command line
Run from `PrescriptGame` (see the `unity-cli` guide in the `unity:using-unity` skill):
- Compile: `unity recompile --project-path .` (an empty error table means clean).
- Run editor code: `unity command script eval --project-path . --timeout 500 -- --code '...'`. Pipe through `grep -v "hint\|warning CS"`; the output can end with a hint line.
- Stop Play mode before building scenes.
- Never leave edit-mode changes in the open scene (such as a disabled `Camera.main`): Play mode uses the in-memory scene. Reload the hub from disk after shot scripts.
- Operate Unity without taking over the developer's mouse and keyboard; prefer the command line.

## Playtests
`bash .claude/skills/prescript-dev/run_scenario.sh <Clean|TierOne|TierTwo|Loopholes|Hunted>` enters Play mode, runs the night, waits for the end and prints the Prescript log. Console dumps go to `logs/` next to the script (or `$PRESCRIPT_LOGS`).

| Night | Expected ending |
| --- | --- |
| Clean | GRACE |
| TierOne | SEVERED |
| TierTwo | GRACE |
| Loopholes | GRACE |
| Hunted | CAUGHT |

The runner turns on auto tick and run-in-background. Afterwards restore: auto tick off, run in background off, Input `backgroundBehavior` ResetAndDisableNonBackgroundDevices, `editorInputBehaviorInPlayMode` PointersAndKeyboardsRespectGameViewFocus.

## Windows build
Output: `PrescriptGame/Builds/Windows/Prescript.exe`. A build adds `InputSystem_Actions` to `preloadedAssets` and grows the TMP font atlases; revert both afterwards:
`git checkout -- PrescriptGame/Assets/_Prescript/Fonts PrescriptGame/ProjectSettings/ProjectSettings.asset`
