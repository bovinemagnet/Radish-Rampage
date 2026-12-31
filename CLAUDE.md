# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Radish Rampage (working title) is a 3D survival roguelike for Android and iOS, made by a family with their children. `docs/prd/Radish_Rampage_PRD.md` is the source of truth for scope, requirement IDs (G1–G15), milestones and gates. Read it before designing any feature.

**Current state:** milestones 1 to 3 are built and playable on Android, and milestone 4 is under way; `docs/design` records the design, the measurements and which gates still need people or devices. All game code is in `Assets/RadishRampage`. `Assets/TutorialInfo` and `Assets/Readme.asset` are template leftovers.

## Commands

Use the `unity` CLI. It picks the editor version from `ProjectSettings/ProjectVersion.txt`. The `.csproj` and `.slnx` files are generated and git-ignored, so `dotnet build` and `dotnet test` are not a route.

```bash
unity open .                                    # open in the correct editor
unity status                                    # is an editor connected, or in Safe Mode?
unity recompile .                               # compile check, needs the editor open

# Tests, with the editor closed
unity test . --mode EditMode --output Logs/editmode.xml
unity test . --mode PlayMode --output Logs/playmode.xml
unity test . --mode EditMode --filter "Namespace.Class.Method" --output Logs/one.xml   # single test
```

- Always pass `--output`: the default writes `test-results.xml` to the repository root, which is not ignored. `Logs/` is.
- Exit 8 means tests failed. Exit 6 means the run never completed, usually because of compile errors; look for `error CS` in `~/Library/Logs/Unity/Editor.log`.
- `unity test` refuses to run while the project is open in an editor.
- Tests need an assembly definition, and an assembly definition cannot reference the default `Assembly-CSharp`. Code that is to be tested therefore needs its own `.asmdef` too.
- Balance is checked by a bot (`Runtime/Diagnostics/RunBot.cs`) that plays whole runs in `RunTests`. After changing a number, read its report in `Logs/editmode.xml`.

```bash
# Android build, with the editor closed. Other methods: AndroidFeel, AndroidSwarm, AndroidBenchmark, AndroidRunBenchmark
unity run . -- -buildTarget Android -executeMethod RadishRampage.EditorTools.PhoneBuild.AndroidRun -logFile Logs/build.log
adb install -r Builds/radish-run.apk
```

- Every APK has the same application ID, so installing one replaces the last.
- For the family's Mac, use `-buildTarget OSXUniversal` and `MacBuild.Together`, which writes `Builds/mac/Radish Rampage.app`. The words and buttons that differ from a phone go through `Desk.Is`.
- For an iPhone, use `-buildTarget iOS` and `PhoneBuild.IPhoneRun`, which writes an Xcode project. Always name the target: `NoDiagnostics.cs` refuses a build for a platform that is not the active one.
- Scenes, meshes, materials and icons are generated: change `SceneBuilder.cs` or `GardenArt.cs` and use the *Radish Rampage* menu, or the change is lost at the next rebuild. Files in `Assets/RadishRampage/Content` are never overwritten, so tune numbers there.

## Architecture

- **A run is a plain class.** `Run.Step` plays the whole game with no scene. `RunDriver` steps it in real time and the views in `Runtime/View` only draw it.
- **Enemies are data, not GameObjects.** Positions and health live in arrays, updated by Burst-compiled jobs and drawn with GPU instancing. Only bosses are full GameObjects.
- **One shared flow field** steers the whole crowd towards Radish. Do not use a path or NavMesh agent per enemy, even though the AI Navigation package is installed.
- **Game rules are plain C#**, separate from scenes and MonoBehaviours: damage, level-up choices, unlocks and seeds, all covered by fast EditMode tests.
- **Content is ScriptableObjects.** A new enemy that reuses a known trick must need only a data file and a mesh, with no code. Weapon behaviours (throw, orbit, trail, plant, roll) mix and match. An automated check fails the build on a missing mesh, sound or number.
- **Seeds use an integer-only random generator**, so the same seed gives the same map and upgrade choices on Android and iOS. Never use `UnityEngine.Random` or floating point for these. Physics is not expected to match.

## Constraints that shape code

- **Performance:** 60 fps with 300 enemies on a mid-range phone, and 30 fps with 150 on the oldest supported (proposed: iPhone 11, Android 10 with 4 GB).
- **Child safety:** no analytics, ads, accounts, chat or data collection. The game is fully playable offline. The only permitted network traffic is the store purchase and playing together: after a player chooses it on one Wi-Fi network, and through the relay only once a grown-up has switched that on. Check any new package or SDK against this.
- **Purchases:** the single unlock, and any outside link, appears only on the gated "For grown-ups" page, never during or straight after a run. Clover is earned, never sold.
- **Saves:** on the device, versioned and crash-safe. A force-quit loses no more than 10 seconds of a run.
- **Controls:** landscape, two thumbs, at most two on-screen buttons. Weapons fire on their own. The project uses the Input System package only, so the legacy `UnityEngine.Input` API does not work.
- **Tone and naming:** slapstick, with no blood, guns or corpses. Radish flops over; she never dies. Keep "Megabonk" and "bonk" out of the title, icon and store text.

## Unity specifics

- Commit every asset together with its `.meta` file, and move or rename them as a pair, or references break.
- Prefer changing scenes, prefabs and assets through the editor over editing their YAML by hand.
- `Assets/Settings` holds separate Mobile and PC render pipeline assets. Mobile is the one that ships.
