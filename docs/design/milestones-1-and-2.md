# Milestones 1 and 2: Feel and Swarm

Paul Snow · version 0.0.0 · 23 December 2026

Implements the first two milestones of the [PRD](../prd/Radish_Rampage_PRD.md). Milestone 3 is planned once the milestone 2 numbers from a real phone are in.

## Gates ledger

A gate is only marked passed with evidence. Gates that need people or devices we do not have stay pending.

| Milestone | Gate | State | Evidence |
| --- | --- | --- | --- |
| 1 Feel | The kids happily run, jump and slide for 5 minutes | Pending: needs the kids | Touch controls checked on the phone with synthetic touches only |
| 2 Swarm | Oldest-phone class: 30 fps with 150 enemies | **Measured: met on Android** | 60 fps on a Galaxy S9+ (2018, Android 10, 6 GB). The floor is 4 GB, so a weaker phone is still worth a try |
| 2 Swarm | Mid-range phone: 60 fps with 300 enemies | Pending: no mid-range phone | Encouraging: the S9+ already holds 60 fps with 300 |
| 2 Swarm | iPhone 11 class: 30 fps with 150 enemies | Pending: no signing identity or iPhone | |
| 3 First real run | Both kids start a second run without being asked | Pending: needs the kids | Playable on the phone, see [milestone-3.md](milestone-3.md) |
| 4 Family factory | One idea card goes from paper to playable in one sitting | Pending: needs the kids. Every tool is built | See [milestone-4.md](milestone-4.md) |
| 5 Everything else | Every Must requirement passes, along with the network traffic check | Pending: G9 needs the youngest tester, and the traffic must be recorded | See [what is left](what-is-left.md) |

### Measurements, 23 December 2026

Galaxy S9+, Vulkan, release build, 80 seconds each, half running and half surrounded. The phone was set to 1480x720, so render scale 1.25 stands in for a 1080p phone at the shipping scale of 0.8.

| Enemies | Render scale | Average fps | Frames over 16.9 ms, of about 4,800 |
| --- | --- | --- | --- |
| 150 | 0.8 | 60.0 | 13 |
| 300 | 0.8 | 60.1 | 11 |
| 150 | 1.25 | 60.1 | 18 |
| 300 | 1.25 | 60.0 | 16 |

- **Heat:** 22 minutes with 400 enemies while charging averaged 59.9 fps. The worst 10 seconds averaged 53.7 fps. The battery went from 30.8 to 33.0 °C, with no thermal throttling reported.
- **On screen:** 200 to 290 of the 300 were in view at any moment, not all 300.
- **Network:** the phone's own counters show no traffic for the app after about 25 minutes online. The same query shows traffic for 43 other apps, so the check does work. The full traffic recording in the PRD's release check is still to do on the final build.
- **Removed packages:** `com.unity.ai.inference` and `com.unity.modules.unityanalytics`. Neither was used, and both were shipping inside the game. Two small engine modules, `UnityAnalyticsCommon` and `UnityConsent`, are still included by Unity itself.

## Approaches considered

| Decision | Chosen | Rejected, and why |
| --- | --- | --- |
| Ground | One height grid, read by the mesh, Radish and the enemies | Mesh colliders with raycasts: 300 raycasts a frame, and a second copy of the truth |
| Movement | Maths in a plain struct with a thin MonoBehaviour around it | Rigidbody or CharacterController: harder to test, and slope speed fights the solver |
| Obstacles | Ground that is too steep to climb | Separate collision shapes: not needed yet |
| Camera | Small follow camera over the height grid | Cinemachine: another package for one simple rig |
| Enemy drawing | `Graphics.RenderMeshInstanced` from a native array | Entities package: far larger than the problem |

## How it fits together

- `RadishRampage.Rules` has no engine reference. It holds the integer-only random generator, and later damage, level-ups and unlocks.
- `RadishRampage.Runtime` holds the world, Radish, the camera, touch input and the swarm.
- `RadishRampage.Editor` builds the scenes and the phone builds.
- Ground, flow field and enemies share one coordinate system: metres, with the map centred on the origin.

**One-button rule.** On the ground, a short tap is a binky and a hold is a slide. The slide starts at once, and the binky happens when the thumb lifts within 0.2 seconds. In the air, a press twists at once. Holding through a landing goes straight into a slide.

## To do

- [x] Project settings, packages and assemblies
- [x] Milestone 1: random generator, height grid, movement, touch, camera, scene
- [x] Milestone 1: build and run on the Android phone
- [x] Milestone 2: flow field, swarm jobs, instanced drawing
- [x] Milestone 2: benchmark at 150 and 300, and a 20-minute soak
- [x] Milestone 3 built, gate pending: see [milestone-3.md](milestone-3.md)

## Placeholders for the family to settle

- The application ID is `com.example.radishrampage`. Both stores reject `com.example`, so it cannot ship by accident.
- The company name is `Radish Rampage`.
