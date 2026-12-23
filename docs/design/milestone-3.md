# Milestone 3: First real run

Paul Snow · version 0.0.0 · 23 December 2026

PRD scope: Radish, 3 weapons, 3 charms, 2 enemies, 1 boss and the 8-minute clock. Gate: both kids start a second run without being asked.

## What is in

| Part | Choice for this milestone |
| --- | --- |
| Weapons | Carrot Boomerang (starter), Watering Can, Muddy Paws |
| Charms | Alarm Clock, Spring Boots, Second Breakfast |
| Enemies | Peas (swarm), Leeks (wind up, then charge in a straight line) |
| Boss | The Marrow's Big Brother: a slam whose ring must be jumped, and a roll that must be sidestepped |
| Moves | Twist flings enemies, Thump stuns and recharges from defeats, Loaf heals |
| Run | Title, HUD, level-up choice, pause, win choice, flop and summary, instant rematch |
| Clock | 8:00, or 4:00 as Quick Hop, then the Stampede until Radish flops |

Requirements covered: G1, G2, G3, G6, and the walk-in boss gate of G5 on this one map. G12's damage by weapon comes nearly free, so it is in the summary.

**Left for later milestones:** chests and shrines (G7), generated maps (G4), saves (G8), assists (G9), Clover and the Burrow, sound, debug sliders.

## Shape

**The whole run is a plain class.** `Run.Step(input, dt)` moves Radish, the swarm, weapons, crumbs, the boss and the clock with no scene. `RunDriver` steps it and the views draw it. A bot can therefore play an 8-minute run in a test in seconds, which is how G1, G2 and G6 are checked and how the numbers are first balanced.

- `RadishRampage.Rules` gains the loadout and its offers, the experience curve and the difficulty curve.
- **Weapons are numbers, not code.** There are two behaviours so far, *throw* and *trail*. The Watering Can is a short throw that widens and pushes.
- **One hit list.** Weapons, Thump, Twist and the hurt shove all add circles to one list, and a single Burst job applies it to the crowd. Each pass of a projectile carries a rising serial number, so an enemy is hit once per pass and the boomerang hits twice.
- Content lives in ScriptableObjects, and a check that fails the build looks for missing meshes, names and numbers.

## Approaches considered

| Decision | Chosen | Rejected, and why |
| --- | --- | --- |
| Run logic | Plain class stepped by a driver | Logic in MonoBehaviours: cannot be simulated quickly |
| Hits | One list, one job, using the grid the crowd already has | Physics triggers: enemies have no GameObjects |
| Menus and HUD | UI Toolkit | uGUI: fine for the stick, slower to lay out cards and lists |
| Splats | One particle system, emitted by code | A pool of effect objects |
