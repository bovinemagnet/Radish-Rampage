# Radish Rampage PRD

Dec 23, 2026 · @Paul Snow

Radish Rampage (working title) is a 3D survival roguelike for Android and iOS. A small, overconfident rabbit fights off endless waves of furious vegetables in runs of about eight minutes. It takes its genre from Megabonk, and its hero, world, names and art are original.

## Goals

Version 1 succeeds if the family finishes it, the kids can point at things in it they made, and strangers enjoy it enough to play again. Revenue is a bonus.

| Goal | How we will know |
| --- | --- |
| The kids are makers, not just testers | At least 10 shipped items (enemies, weapons, charms, sounds) began as a kid’s idea or drawing |
| Movement feels great on a phone | A first-time player jumps, slides and survives 2 minutes without help |
| Runs beg for a rematch | In playtests, at least 7 of 10 people start a second run unprompted |
| It ships on both stores | Approved on the App Store and Google Play from one codebase |
| It is safe for children | No ads, accounts, chat or data collection |

**Out of scope for v1:** multiplayer, online leaderboards, accounts, ads, consumable purchases, seasonal events, tablet-specific layouts, and PC or console versions. The family has [a version for its own Mac](../design/mac.md) since 1 January 2027, which is not for release.

## Hero and world

Radish is a very small rabbit with one ear that never stands up and complete confidence that she is the largest animal alive. She ate the prize marrow at the village show. Every vegetable in the valley has come to complain.

Her moves come from things real rabbits do, which gives the game its own identity and the kids something to research.

| Move | What real rabbits do | In the game |
| --- | --- | --- |
| Binky | Leap and twist when happy | Jump; a second tap in the air adds a twist that flings nearby enemies |
| Zoomies | Sprint in wild circles | Slide downhill to build speed, then carry it into a jump |
| Thump | Stamp to warn others | Charged ground pound that stuns; recharges as enemies are defeated |
| Dig | Bolt down a hole | Tunnel under the crowd, out of reach, and pop up somewhere else. It costs a Thump |
| Loaf | Tuck in all paws and sit | Stand still for 2 seconds to heal slowly; any hit ends it |
| Graze | Stop to chew some grass | Stand still and droppings pop out behind her. Each one bursts when an enemy touches it |

**Tone:** slapstick, with no blood, guns or corpses. Defeated vegetables burst into salad. Radish never dies: she flops over dramatically and is carried home in a wheelbarrow.

**Look:** chunky low-poly models, flat colours and big readable shapes. This suits phone performance and beginner modelling.

## Core loop

The player only moves. Weapons fire on their own, so skill lives in dodging, routing and choosing upgrades.

*Diagram: Level-ups feed the next fight, and every run feeds the next one (core loop · one run and what carries over)*

+ One run: 8 minutes on the clock
  + Explore · Find chests, shrines · and the boss gate
  + Fight · Weapons fire alone, · you do the dodging
  + Level up · Pick 1 of 3 weapons · or charms
  + Boss gate · Enter when you feel · strong enough
+ Run ends · Clover is banked, · win or lose
+ The Burrow · Spend Clover on new · weapons and charms
+ Explore → Fight
+ Fight → Level up
+ Level up → Boss gate
+ Level up → Explore: repeats all run, faster and louder each time
+ Boss gate → Run ends: win, flop, or get caught in the Stampede after 8:00
+ Run ends → The Burrow
+ The Burrow → Explore: next run

The clock is the pressure. At 8:00 the Stampede begins: endless enemies that keep getting stronger until Radish flops. Beating the boss wins the run, and the player can then stay for the Stampede to chase a high score.

[Megabonk’s runs last about 10 minutes](https://bloxodes.com/wiki/megabonk) before its own endless wave. Eight minutes suits a phone better.

## Controls and camera

Touch control of a 3D camera is the biggest design risk, so it is prototyped before anything else. The game is landscape and needs two thumbs, with no more than two buttons on screen.

| Input | Action |
| --- | --- |
| Left thumb, anywhere on the left half | Floating stick that appears where the thumb lands |
| Right button 1 | Tap to binky, tap again in the air to twist, hold on the ground to slide |
| Right button 2, when charged | Tap to thump, hold on the ground to dig and let go to come up |
| Drag on the right half | Turn the camera |
| Pinch with two fingers on the right half, or turn a mouse wheel | Zoom in and out |
| Nothing | Attacking, picking up nearby items and opening chests all happen on their own |

- The camera drifts behind Radish as she moves, so a player who never touches it can still finish a run.
- Walls and trees between the camera and Radish fade out.
- Off-screen threats show as arrows at the screen edge.
- Buttons can be resized and swapped for left-handers, in Settings.
- Bluetooth controllers work without setup.

## Gameplay requirements

The Must rows make up the smallest version worth releasing.

| ID | Requirement | Priority | Pass test |
| --- | --- | --- | --- |
| G1 | Weapons target and fire automatically | Must | A player using only the stick clears the first wave |
| G2 | Each level-up pauses the game and offers three choices | Must | No enemy moves while the choice is open |
| G3 | A run holds up to 4 weapons and 4 charms | Must | With all slots full, only upgrades are offered |
| G4 | Maps are assembled from hand-built pieces using a seed | Must | The same seed gives the same map on Android and iOS |
| G5 | Every map hides a boss gate that can be opened at any time | Must | The gate is reachable on 1,000 generated maps |
| G6 | The Stampede starts at 8:00 and grows until the run ends | Must | No tested build survives it past 15 minutes |
| G7 | Chests give items; shrines offer a reward for a risk | Must | Each map has at least 8 chests and 3 shrines |
| G8 | A run survives a phone call or a closed app | Must | Force-quit, reopen, and lose no more than 10 seconds |
| G9 | Assist options: extra hearts, slower enemies, automatic jumping | Must | The youngest tester can beat the first boss with assists on |
| G10 | Family seed: type a four-word code to play the same map | Should | Two phones with no internet get the same map and choices |
| G11 | Recipes: a maxed weapon and its matching charm combine | Should | At least 4 recipes, hinted at in the Burrow |
| G12 | The run summary shows damage by weapon and the closest unlock | Should | A player can name their best weapon afterwards |
| G13 | Hats for Radish, earned by silly achievements | Could | Hats never change stats |
| G14 | Grazing: standing still drops small bunny poos that burst when an enemy touches them | Should | A dropping defeats an enemy, never hurts Radish, and standing still for a whole run still loses |
| G15 | Pick a bunny to play as, on the title screen | Should | The choice is remembered. Each bunny has an ability of its own, and the same seed gives the same map and cards for every bunny |
| G16 | Digging: a tunnel gets Radish out of a crowd | Should | She comes up unhurt and well away from the crowd, and digging for a whole run still loses |
| G17 | Settings: one page for help, tunnels, buttons and sound | Must | Every choice counts at once, is still there after closing the game, and never changes the map or the cards of a seed |

## Launch content

Version 1 ships 10 weapons, 10 charms, 9 enemies, 6 bosses and 3 maps. Every name and idea below is a placeholder the kids can overrule.

### Weapons and charms

| Weapon | What it does | Available |
| --- | --- | --- |
| Carrot Boomerang | Flies out and back, hitting twice | Free, starter |
| Acorn Sling | One hard hit at long range | Free |
| Dandelion Puff | Drifting seeds that pop on contact | Free |
| Watering Can | Short cone that pushes enemies back | Free |
| Muddy Paws | Leaves footprints that hurt whoever follows | Free |
| Bee Escort | Bees circle Radish | Full unlock |
| Garden Gnome | Planted on the spot, throws tiny fish | Full unlock |
| Runaway Mower | Ploughs a straight line, then comes back | Full unlock |
| Grumpy Cloud | Lightning on random enemies | Full unlock |
| Wheelie Bin | Rolls downhill, stronger on steep slopes | Full unlock |

| Charm | Effect | Available |
| --- | --- | --- |
| Lucky Foot (still attached) | Better chest finds | Free |
| Big Ears | Collects items from further away | Free |
| Spring Boots | Higher binky | Free |
| Second Breakfast | More hearts | Free |
| Alarm Clock | Weapons fire faster | Free |
| Giant Seeds | Bigger attacks | Full unlock |
| Extra Helping | One more projectile per weapon | Full unlock |
| Slippery Soap | Faster slides that knock enemies over | Full unlock |
| Angry Compost | More enemies, more experience | Full unlock |
| Snooze Button | Get back up once per run | Full unlock |

### Maps and enemies

| Map | Enemies | Boss | Available |
| --- | --- | --- | --- |
| The Allotment | Peas (swarm), Sprouts (roll downhill), Leeks (charge) | The Marrow’s Big Brother. With the full unlock, sometimes the Dog | Free |
| Compost Canyon | Spuds (split in two), Onions (slowing cloud), Chillies (fire trail) | The Ferret or the Fox | Full unlock |
| The Midnight Greenhouse | Tomatoes (lob splats), Aubergine Knights (shielded in front), Runner Beans (very fast) | The Cat or the Ride-On Mower | Full unlock |

The seed decides which boss is behind the gate. The animals are not there to eat her. They want to play, and they do not know their own size.

| Boss | What makes it different |
| --- | --- |
| The Marrow’s Big Brother | Jumps and sends out rings, then rolls |
| The Dog | Fetches: charges, overshoots and skids. His bark sends out rings |
| The Ferret | Digs too. A tunnel does not hide Radish from him for long |
| The Fox | Quick zigzag dashes, and a swish of the tail |
| The Cat | Sits and stares, wiggles, then pounces |
| The Ride-On Mower | Mows up and down in straight lines, and cannot turn quickly |

## Free game and full unlock

The free game is complete in itself: one map, one boss, five weapons and five charms, with no time limit. A single purchase adds everything else, permanently.

- Buying the unlock opens the other two maps straight away. The new weapons and charms join the Burrow, where they are earned with Clover like the rest.
- Clover comes only from playing. It is never sold.
- The offer appears in one place, the “For grown-ups” page off the main menu. It never appears during or straight after a run.
- The purchase sits behind a grown-up check, and a Restore button sits beside it.
- Family Sharing is switched on for the iOS purchase.
- Buying never deletes or resets progress.

## Making it with the kids

The tools have to let a child’s idea become something playable in one sitting. That makes content tooling a core requirement, ahead of most polish.

| Job | Kids | Adult | What the tools must allow |
| --- | --- | --- | --- |
| Invent an enemy | Draw it, name it, choose its one trick | Model it or adapt a base model | New enemy from a data file and a mesh, with no code when it reuses a known trick |
| Invent a weapon | Say what it throws and what happens next | Wire it to a behaviour | Behaviours that mix and match: throw, orbit, trail, plant, roll |
| Make the noises | Record squeaks, splats and boss roars | Trim and level them | Drop in an audio file and hear it on the next play |
| Build map pieces | Place hills, ramps and hiding spots | Check nothing traps the player | Snap-together pieces with an automatic reachability check |
| Balance | Play, then say “too hard” or “boring” | Change the numbers | Sliders in a debug menu that work while playing on a phone |

**The idea card.** Each idea starts on paper with four answers: its name, what it looks like, the one thing it does, and the noise it makes. One trick per card keeps ideas buildable.

**House rule.** Every session ends with a build on a phone that someone can play.

## Technical requirements

The hard problem is hundreds of moving enemies in 3D on a phone. The enemy system is built for that from the first prototype, because it is painful to retrofit.

| Area | Requirement |
| --- | --- |
| Engine | Unity 6 with the Universal Render Pipeline. The Personal plan is free; [Pro is required above US$200,000 in funding or annual revenue](https://unity.com/products/pricing-updates) |
| Mid-range phone | 60 frames per second with 300 enemies on screen |
| Oldest supported phone | 30 frames per second with 150 enemies. Proposed floor: iPhone 11, and Android 10 with 4 GB of memory |
| Heat | A 20-minute session never drops below the frame target |
| Start-up | Icon to playing in under 10 seconds on the mid-range phone |
| Network | Fully playable offline. The only connections are to the store, for the purchase, and, from version 1.1, between phones whose players chose to play together: on one Wi-Fi network, or through the family’s own relay once a grown-up has switched that on |
| Saves | On the device, versioned, written so a crash cannot corrupt them |

### Build approach

- **Enemies are data, not objects.** Positions and health sit in arrays, updated by Unity’s Burst-compiled jobs and drawn with GPU instancing. Only bosses are full GameObjects.
- **One shared flow field** steers the crowd towards Radish, instead of a path per enemy.
- **Game rules live in plain C#**, separate from Unity scenes. Damage, level-up choices, unlocks and seeds are then covered by fast unit tests.
- **Content is data files** (ScriptableObjects). An automated check fails the build when one has a missing mesh, sound or number.
- **Seeds use an integer-only random generator**, so Android and iOS agree on maps and upgrade choices. Physics is not expected to match exactly.

## Child safety and store rules

The simplest way to meet the children’s rules on both stores is to collect nothing, so v1 has no analytics, ads, accounts or social features.

| Store rule | What we do |
| --- | --- |
| Apple’s Kids Category puts purchases and outside links [behind a parental gate](https://developer.apple.com/app-store/review/guidelines/) | The unlock, website and support links all sit on the gated “For grown-ups” page |
| Apple says apps mainly for kids [should not include third-party analytics or ads](https://developer.apple.com/app-store/review/guidelines/) | None included. Unity’s own analytics are switched off |
| Apple expects [a way to restore purchases](https://developer.apple.com/app-store/review/guidelines/) | Restore button beside the purchase |
| Apple bars [copycat apps and other developers’ names or icons](https://developer.apple.com/app-store/review/guidelines/) | Original hero, world, names and art. “Megabonk” and “bonk” stay out of the title, icon, keywords and description |
| Google applies [its Families policy](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en) when children are part of the audience | Declare children in the target audience and send no device or advertising identifiers |
| Google requires [an accurate privacy policy](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en) | A one-page policy saying nothing is collected, true of the final build |

**Release check:** record the network traffic of the final build. Anything other than the store purchase, and playing together after somebody has chosen it, blocks the release.

**The kids’ own privacy:** credits use nicknames only. A parent approves any recorded voice before it ships.

## Milestones

Each phase ends in something playable and has a gate. If a gate fails, the phase is reworked before anything is added. Stopping after phase 3 still leaves the family with a real game.

1. **Feel.** A grey hill and a capsule with ears, running on a phone.
   - Gate: the kids happily run, jump and slide for 5 minutes with nothing to fight.
2. **Swarm.** 300 plain enemies chasing the capsule.
   - Gate: both frame-rate targets are met on real phones.
3. **First real run.** Radish, 3 weapons, 3 charms, 2 enemies, 1 boss and the 8-minute clock.
   - Gate: both kids start a second run without being asked.
4. **Family factory.** The content tools, then the finished Allotment map.
   - Gate: one idea card goes from paper to playable in a single sitting.
5. **Everything else.** The other two maps, the Burrow, assists, the purchase and sound.
   - Gate: every Must requirement passes, along with the network traffic check.
6. **Friends, then stores.** Closed test, fixes, store pages and submission.
   - Gate: approved on both stores.

A personal Google Play account created after 13 November 2023 [needs 12 testers opted in for 14 days in a row](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en). Recruit about 20 during phase 5 so a few can drop out.

## Risks

| Risk | Response |
| --- | --- |
| 3D camera feels awkward on touch | Test it first, in phase 1. Fallback: a fixed high camera that keeps the hills and jumps |
| Phones cannot draw enough enemies | Test in phase 2. Fallback: fewer, tougher enemies and simpler models |
| The project outlasts the kids’ interest | Short sessions, a playable build every time, and a good stopping point after phase 3 |
| 3D modelling takes over | Three base bodies (round, long, leafy) reshaped for every enemy |
| It looks like a Megabonk clone | Rabbit moves, the vegetable world and slope-based weapons lead the store page |
| Long runs tire younger players | Resume at any time, plus a 4-minute “Quick Hop” setting to test in phase 3 |

## Open questions

- [ ] How old are the kids? This sets the reading level, the difficulty and the Apple age band.
- [ ] How many hours a week are realistic? The milestones have no dates until this is known.
- [ ] Is there a Mac available? Building for iOS needs one.
- [ ] Has anyone used Unity or Blender before? If not, add a learning phase before phase 1.
- [ ] Should it join Apple’s Kids Category or be listed under Games? The design meets the Kids rules either way, but later updates must keep meeting them after joining.
- [ ] What should the unlock cost?
- [ ] Do the kids like the names Radish and Radish Rampage? A quick web search found no game with that title. A trademark and store check is still needed.

## Sources

Checked 23 December 2026. Store rules change, so recheck them before submission.

- [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/): Kids Category, restoring purchases, copycats
- [Google Play Families policy](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en): apps with children in the audience
- [Google Play testing requirements](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en): new personal accounts
- [Unity plans and pricing](https://unity.com/products/pricing-updates)
- [Megabonk wiki on Bloxodes](https://bloxodes.com/wiki/megabonk): genre reference, fan-written
- [Megabonk mobile guide](https://megabonk.org/guides/mobile/): fan site, reports no official phone version as of July 2026
