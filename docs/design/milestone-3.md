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

## Result

**Built and playable on the Android phone.** The gate, both kids starting a second run without being asked, is **pending: it needs the kids**.

| Check | Result |
| --- | --- |
| G1: a stick-only player clears the first wave | Passes with a bot on 3 seeds |
| G2: nothing moves while a card is open | Passes |
| G3: with every slot full, only upgrades are offered | Passes with stand-in content, since there are only 3 weapons and 3 charms so far |
| G5: the gate can be reached | Passes on 1,000 seeds, but on this one map. Generated maps come later |
| G6: nothing survives the Stampede past 15:00 | Passes for the bot: 6 whole runs, and 3 with the fullest build from the start |
| Controls on the phone | Stick, Thump, cards, menus, Android back, and a controller's A button on Play all respond to synthetic input |
| Frame rate on the phone | 60 fps with up to 300 enemies, 36 projectiles and 400 crumbs. 23 of 5,409 frames were late, and none took longer than 33.6 ms |

Of the six whole runs the bot plays, every one lasts beyond 6 minutes and some beat the boss. That shows the numbers are not broken, not that the game is fun or fair for a child.

**The frame-rate run was 90 seconds, not a soak.** The phone was at 1480x720 with the shipping render scale of 0.8, so it compares with the 0.8 rows in the [milestone 2 table](milestones-1-and-2.md), not the 1.25 ones. It includes the second or so that each card stays open. Heat was measured later, [below](#a-20-minute-session).

A test also adds a made-up third enemy from data alone and checks that it appears and gets splatted, which is the part of milestone 4's gate a machine can check.

## Things a person should judge

- **Pausing** uses a tap on the clock, Android back, a controller's Start button, or leaving the app. There is no third button on screen, because the PRD allows only two. Whether the clock is the right place is one of the [choices for the family](what-is-left.md#choices-for-the-family).
- **How often cards appear.** The bot reaches level 8 in the first minute.
- **The art is all placeholder**, built from simple shapes by `GardenArt.cs`.

## How to change it

- **Numbers:** edit the files in `Assets/RadishRampage/Content`. The menu item *Radish Rampage > Create missing content* never overwrites them.
- **A new enemy that reuses a trick:** see [How to add a vegetable](milestone-4.md#how-to-add-a-vegetable). No code is needed.
- **A missing mesh, picture, name or number** fails the build and names the file.
- **Fonts:** Lilita One for names, buttons and banners, Nunito SemiBold for reading, and Nunito Black for numbers and small words that must stand out. All are under the open font licence beside them. The two Nunito files are single weights cut from the family's one variable file. If the game needs a letter outside plain English, add it in `SceneBuilder.BuildFont` and choose *Rebuild fonts*.

## To do

- [x] Run logic, content files and the playing bot
- [x] Meshes, icons, menus, HUD and arrows
- [x] Phone build, input checks and a short frame-rate run
- [ ] Play it with the kids

## A 20-minute session

On 24 December 2026 a bot played the benchmark build on the Galaxy S9+ for 21 minutes without a break. It was the Stampede from the start, on the Midnight Greenhouse, zoomed out to 12 m. That is about as busy as the game gets, and harder than ordinary play. The phone was charging over USB.

The rule was set beforehand: every 10 seconds must average at least 59.5 fps. **It failed.** 94 of the 125 stretches were slower.

| | First 5 minutes | Last 5 minutes | All of it |
| --- | --- | --- | --- |
| Average fps | 55.0 | 58.7 | 57.1 |
| Slowest 10 seconds, fps | 40.6 | 54.1 | 38.6 |
| Graphics chip, ms a frame | 16.4 | 14.9 | 15.6 |
| Main processor, ms a frame | 8.5 | 8.6 | 8.6 |

- **Heat was not the reason.** The battery went from 23.8 to 29.9 °C, the phone never reported throttling, and the game was faster at the end than at the start.
- **The graphics chip has no time to spare.** A frame has 16.7 ms, and drawing takes most of it before anything goes wrong. The main processor is only half busy. [A later session](#again-with-the-chip-speeds-written-down) found that the chip is seldom running at full speed.
- It was one run on one phone, so it does not say how a mid-range phone would do.

### Again, with the chip speeds written down

The same evening the same phone played for 41 minutes, on the cable, with the music in. The phone's own record of its graphics chip was kept every 2 seconds. **It failed the same rule**, with 128 of 246 stretches below 59.5 fps and an average of 58.3.

| | Smooth stretches | Slow stretches | The slowest, below 56 fps |
| --- | --- | --- | --- |
| How many | 118 | 127 | 29 |
| Graphics chip speed | 288 MHz | 330 MHz | 373 MHz |
| How busy it was | 68% | 69% | 74% |
| Vegetables on the field | 267 | 283 | 296 |

- The first stretch is left out of the table, because the game was still starting.
- **There is more to draw in a slow stretch.** Speed times how busy it was comes to about 40% more in the slowest ones.
- **The chip is seldom at full speed.** Its top speed is 572 MHz. Even in the slowest stretches it was there about an eighth of the time. So it does have time to spare, but the phone does not hand it over soon enough. That last part is a guess, and still needs a test.
- Heat was not the reason this time either. The battery went from 23.9 to 32.3 °C, and the second half was faster than the first.
- It was played on the cable again on 25 December 2026, with the new fonts in and before the best runs, for 96 minutes. It failed as well: 265 of 575 stretches below 59.5 fps, and an average of 58.3. Its first 20 minutes, which are the ones to compare with, had 72 of 118 and 57.1.
- To see the chip's speed and how busy it is on this phone, read `clock` and `utilization` in `/sys/devices/platform/17500000.mali` with `adb shell cat`.

### With no cable

On the evening of 25 December 2026 the same phone played with nothing plugged in, on the version with the best runs, the vegetables that dig their heels in and the app icon. The cable came out a minute after the game started, and these are the 20 minutes that followed. **It failed the same rule**, with 72 of 121 stretches below 59.5 fps.

| | On the cable, first 20 minutes | No cable, 20 minutes |
| --- | --- | --- |
| Average fps | 57.1 | 59.0 |
| Stretches below 59.5 fps | 72 of 118 | 72 of 121 |

- **So the cable is not the reason.** It dipped just as often without one. The dips were smaller this time, but the two runs are different versions of the game and one run each, so that may be chance.
- **The dips are small.** Only 2 stretches were below 56 fps, and the slowest was 53.9. Of 71,425 frames, 795 came late (1.1%), and 362 of those were more than one frame late (0.5%).
- **It is not heat, and it does not wear down.** The battery went from 26.8 to 31.9 °C. The first 5 minutes averaged 58.9 fps and the last 5 averaged 59.0.
- The battery went from 100% to 91%.
- The game was left on for 6 minutes more, until the cable went back in. The slowest stretch of all came then, at 51.6 fps. It never stopped or crashed.
- [Drawing less sharply does not cure this](look.md#what-it-costs-on-the-phone). Fewer shadows or dark edges might, and that has not been tried.
