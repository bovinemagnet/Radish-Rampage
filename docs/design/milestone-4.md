# Milestone 4: Family factory

Paul Snow · version 0.0.0 · 23 December 2026

PRD scope: the content tools, then the finished Allotment map. Gate: one idea card goes from paper to playable in a single sitting. Some milestone 5 work came early, because saves and help matter as soon as children play.

## What is in

| Part | What it does |
| --- | --- |
| Seeded maps (G4, G5) | 16 squares picked and turned by the seed from 8 hand-drawn pieces, plus a starting piece |
| Crates and scarecrows (G7) | 8 or more crates that give an item, crumbs or hearts, and 3 or more shrines that call a crowd and give a card |
| Sprouts | Roll faster downhill and slower uphill |
| Grazing (G14) | Stop, and Radish chews grass and leaves droppings that burst when a vegetable treads in one |
| Saves (G8) | An unfinished run waits on the title screen |
| Help (G9) | 5 more hearts, slower vegetables, and hopping the boss's rings, each switched on or off at any time |
| Weapons and charms | The free game's full set of five and five. New here: Acorn Sling, Dandelion Puff, Lucky Foot and Big Ears |
| Full-game weapons | Bee Escort, Runaway Mower, Garden Gnome, Wheelie Bin and Grumpy Cloud. Nobody sees them until the full game is bought |
| Full-game charms | Slippery Soap, Angry Compost, Giant Seeds, Extra Helping and Snooze Button, hidden in the same way |
| Sounds | Every weapon, vegetable and move has a noise. They are computer-made stand-ins until the family records its own |
| Sliders | Eight things to turn up or down in the middle of a run, from *Settings* |
| Pick a bunny (G15) | Arrows on the title screen swap the bunny on the spot, and the choice is remembered. Each has [an ability of its own](bunny-abilities.md) |
| The Burrow | Runs pay Clover, win or lose, and Clover buys weapons and charms for the runs after |
| Family seed (G10) | Four words picked on two phones give both the same garden and the same cards, with no internet |
| Best runs | [A list of the ten best on each map](best-runs.md), in the Burrow |
| Closest unlock (half of G12) | The end of a run says what it paid and how much more the next thing needs |

Every part of this milestone is now built. Its gate still needs the family.

## How to draw a map piece

A piece is a file in `Assets/RadishRampage/Content/Allotment` or `Canyon`. Its drawing is 8 lines of 8 characters, with north at the top. Each character is a tile 4 metres wide.

| Character | Means |
| --- | --- |
| `.` | Flat ground |
| `1` to `9` | Higher ground, 1.5 metres a step |
| `#` | A tall rock. Rocks that touch, even at a corner, join into one wall |
| `c` | A crate |
| `s` | A scarecrow shrine |
| `g` | A place for the boss gate |
| `r` | Where Radish starts. Only in the starting piece |

- Neighbouring tiles up to 2 steps apart make a slope anything can climb. 4 steps or more is a wall.
- To add a piece, copy an existing file, change the drawing, and list it in the map it is for, such as `The Allotment`.
- At the edge of the garden, the fence stands on a piece's outside row. A corner that would be shut in by it is a mistake too.
- A mistake fails the build and says in plain words which line is wrong.
- A test builds 1,000 gardens of every map and checks that every crate, shrine and gate can be reached. Another looks for places where the crowd cannot get at Radish. The usual cause is a tall step with rocks along its foot.

## How to add a bunny

1. Put a model and its picture in `Assets/RadishRampage/Art/Bunnies` as `Name.fbx` and `Name.png`. It should face +Z, stand on the ground, and have ear bones called `Ear_L_01` to `Ear_L_03` and `Ear_R_01` to `Ear_R_03`.
2. Add a line for it at the end of the bunny list in `ContentBuilder.cs`, then choose *Radish Rampage > Create missing content*. The end matters, because a player's choice is kept by its place in the list.
3. Its name and its ability are in `Assets/RadishRampage/Content/Bunnies`, and can be changed there at any time. A build stops if the ability has no title or no words to describe it.

Its picture for [the best runs](best-runs.md) is drawn at the same time. The arrows appear once there is more than one bunny.

## How to add a sound

1. Record it on a phone and send the file to the Mac.
2. Name it after the thing that makes the noise, and put it in `Assets/RadishRampage/Resources/Our sounds`.
3. Go back to Unity and press play.

| Noise for | File name |
| --- | --- |
| A weapon | Its name, such as `Wheelie Bin` |
| A vegetable bursting | Its name, such as `Pea` |
| The boss waking, and before each attack | `The Marrow's Big Brother` |
| Radish | `Binky`, `Twist`, `Thump`, `Dig`, `Pop up`, `Cave in`, `Plop`, `Ouch`, `Flop`, `Snooze` |
| Everything else | `Burst` (a dropping or a dandelion), `Heart`, `Level up`, `Recipe`, `Crate`, `Scarecrow`, `Stampede`, `Boss beaten`, `Button` |

- For several versions of one noise, number them: `Pea 1`, `Pea 2`. The game picks one each time.
- WAV, MP3 and phone recordings (`.m4a`) all work. A phone recording gets a WAV copy beside it, on a Mac only.
- The family's own sound plays instead of the stand-in. Take it out and the stand-in comes back.
- If a name is wrong, pressing play gives a yellow warning. A build fails and lists the names that would work.
- A new weapon, vegetable or boss needs a noise before the game will build.

**Recordings never go to GitHub.** This repository is public, so git ignores the whole folder. That also means the only copy is on this computer, so keep another one somewhere safe.

**A parent says yes first.** Every build lists the family's recordings that are in it, because a recorded voice needs a parent's approval before it ships.

The stand-ins are made by `GardenSounds.cs`. To change one, edit it there and choose *Radish Rampage > Make stand-in sounds*.

## How to add music

1. Start the file's name with its number from the table. `audio-1-anything.mp3` and `1 anything.wav` both work.
2. Put music in `source/music`, and the sounds of the place, such as birds or wind, in `source/ambiance`.
3. Choose *Radish Rampage > Bring in the music*. A phone build does this by itself.

| Number | Plays |
| --- | --- |
| 0 | On the title, and once a run is over |
| 1 | In The Allotment |
| 2 | In Compost Canyon |
| 3 | In The Midnight Greenhouse |
| 4 | While a boss is awake |
| 5 | From 8:00 on, in the Stampede, even with a boss awake |

- Music and the sounds of the place play together. Each fades to the next over 1.5 seconds.
- For several tracks in one place, give them the same number. The game picks one each time.
- The files should repeat without a gap. Every one is turned into a WAV first, because Unity would also play the few silent milliseconds at each end of an MP3.
- They are all made equally loud, with the sounds of the place well under the music. To change how loud, see the two numbers at the top of `GardenMusic.cs`.
- A number that is not in the table gives a yellow warning.
- With no files at all, the game is silent but for its noises, and still builds.

**The files are not on GitHub**, for the same reason as the recordings: it is public. Music from a generator also has terms to read first. Keep a copy somewhere safe.

### What the music costs

Measured on the Galaxy S9+ on 24 December 2026, with the crowd of the Stampede. Each run is 95 seconds, in this order.

| Run | Music | Frames a second | Slow frames | Processor | Graphics |
| --- | --- | --- | --- | --- | --- |
| 1 | No | 54.4 | 263 | 8.3 ms | 17.0 ms |
| 2 | Yes | 56.4 | 137 | 8.1 ms | 16.3 ms |
| 3 | Yes | 54.7 | 166 | 8.4 ms | 17.2 ms |
| 4 | No | 59.9 | 20 | 8.5 ms | 15.7 ms |
| 5 | No | 59.9 | 33 | 8.5 ms | 16.0 ms |
| 6 | Yes | 60.0 | 27 | 8.1 ms | 16.3 ms |

- **No cost showed in these six runs.** The first three fell in one of the phone's [slow spells](look.md), with music and without, so only runs 4 to 6 compare the game at its usual speed.
- The runs without music also played their sound at 24 kHz, and the ones with it at 48 kHz. So this is the cost of both together.
- One reading of the graphics in run 1 was impossible, and is left out.
- It adds 9 MB to the app, for 12 tracks.
- The title still comes up as fast as before, in 1.23, 1.12 and 1.11 seconds.
- The game asks for 48 kHz sound. Left to itself, Unity played at 24 kHz on this phone, which dulls music.
- **It is really heard.** The game's own output was measured on this phone: the title track, then the fade to The Midnight Greenhouse as a run began.

## How to balance the game with sliders

1. Pause a run, then choose *Settings* and *Sliders*.
2. When somebody says "too hard" or "boring", move one slider, then carry on. It counts at once.
3. Write down what worked. Anything changed is shown in gold.
4. Put the new numbers in the files in `Assets/RadishRampage/Content`. If 80% was right for how tough vegetables are, multiply the health of each one by 0.8.

| Slider | The numbers it stands for |
| --- | --- |
| How many vegetables | The crowd, in `Difficulty.cs` |
| How tough, and how fast, they are | *Health* and *Speed* on each vegetable |
| How tough the boss is | *Health* on the boss |
| How hard weapons hit | *Damage* on each weapon |
| How much crumbs are worth | *Crumbs* on each vegetable |
| How fast Radish runs | *Walk Speed*, under *Rabbit* in `Run content` |
| How high she binkies | *Binky Speed*, in the same place. For 200% of the height, multiply it by 1.41, the square root |

- Sliders go from 30% to 300%. They last from run to run, and closing the game puts them back.
- More or tougher vegetables count from the next ones to arrive.
- Checked on a phone by touch: all eight fit, they drag with a thumb, and a change shows as soon as the run carries on. Android's back button pauses the run.
- They are in Unity and in the Android build that the family plays. A build for the stores must leave out `RADISH_FAMILY`, and then the button is not there.
- Two phones on the same family seed get different games if their sliders differ.

## How to change the credits

They open from *Settings*. The words are in one text file, `Assets/RadishRampage/Resources/Credits.txt`.

1. Open it in any plain text editor, change the words, and save.
2. Go back to Unity and press play.

- A blank line starts a new group. The first line of a group is its heading, unless it is the only line.
- **Nicknames only.** No real names, ages or photos of the children. A grown-up's full name can point to them too.
- **This file goes to GitHub, which is public.** Anybody can read whatever is committed in it, for good.
- To say who thought of something, add a group headed `Who thought of what`, with a line for each, such as `Biscuit thought of the Chilli`.
- Curly quotes and long dashes become plain ones. A build stops and names any other letter that the game's font does not have, such as é.

## How to change the About page

*About*, in *Settings*, lists what the game is made of and the licence of each part. The words are in `About.txt`, beside the credits, and work the same way. The version number at the top comes from the project settings.

- **Using a new library or font?** Add it to `About.txt`, with the licence from its own files. A test fails if the game's code uses a Unity library that the page does not name. It cannot see fonts, sounds or Android libraries that are new.
- **It lists what is in the finished app.** Packages that are only in the project, such as Visual Scripting and the AI Assistant, are left out because none of their code was found in the Android app.
- **No links to tap.** They belong behind *For grown-ups*.

*Small print*, behind it, is `Small print.txt`. It has the licences and notices that have to come with the game: the fonts, the open-source parts of Unity's render pipeline, the .NET libraries, the Android libraries and the game's own code. Tests compare them with the originals, except the one for the LLVM C++ library, so they fail if a new version of Unity changes them. It does not cover everything inside Unity's own engine, or inside Burst, whose list does not say which parts end up in a game.

## How to add a vegetable

1. In `Assets/RadishRampage/Content`, copy a vegetable that behaves the way you want.
2. Change its title and numbers, and give it a mesh and a noise. No code is needed if it uses a trick that is there already.
3. Add it to the end of *Enemies* in `Run content`.
4. Add it to *Enemies* in every map where it grows.

For one that splits, make the half a vegetable too, with a *Weight* of 0, and put it in *Splits Into*. The half goes in `Run content` but not on a map. A half cannot split again.

For one that leaves something on the ground, fill in *Leaves*: how far it reaches, how long it lasts, a mesh, and whether it slows Radish or hurts her. *Every* makes it a trail. With *Every* at 0 there is just one, where the vegetable bursts.

A build fails, and says why, if a vegetable grows on no map. *Create missing content* keeps whatever is in these lists already, in the same order.

## How to add a weapon

A weapon is a file in `Assets/RadishRampage/Content`: its numbers, a mesh and a picture. It needs no code if it does one of these.

| Behaviour | What it does | Used by |
| --- | --- | --- |
| Throw | Flies at the nearest enemy. It can widen, shove, pop, stop on a hit or come back | Carrot Boomerang, Watering Can, Acorn Sling, Dandelion Puff, Runaway Mower |
| Trail | Lies where Radish stepped | Muddy Paws |
| Orbit | Circles Radish | Bee Escort |
| Plant | Stands where Radish put it and throws by itself. It has a second mesh for what stands in the garden | Garden Gnome |
| Roll | Rolls along the ground, faster and harder downhill | Wheelie Bin |
| Strike | Lands on somebody at random | Grumpy Cloud |

- Add it at the end of the list in `Run content`. The first weapon in the list is the starter.
- Tick *Full Game* to keep it out of the free game. It then stays out of family seeds too, so phones with and without the full game still match.
- A build fails, and says why, if a number that the behaviour needs is missing.
- Give it [a recipe](milestone-5.md#how-to-add-a-recipe). It will build without one, but a test fails, because it would take up one of four slots and never come to anything.

## How to add a charm

A charm is a file with a picture, one thing it changes and how much each level adds. It needs no code if it changes one of these.

| Changes | Used by |
| --- | --- |
| Fire rate, binky, hearts, luck or crumb reach | Alarm Clock, Spring Boots, Second Breakfast, Lucky Foot, Big Ears |
| Slide: faster, longer slides that knock vegetables over | Slippery Soap |
| Crowd: more vegetables, so more crumbs | Angry Compost |
| Size: every weapon's circle, and its pop, is wider | Giant Seeds |
| Extra: more of everything thrown. 0.4 a level is two more in every five throws at level 1 | Extra Helping |
| Snooze: Radish gets back up once a run, with a heart and one more for each level | Snooze Button |

## Clover and the Burrow

- A run pays 1 Clover for every 10 seconds, and 25 more for beating the boss.
- A new player has three weapons (Carrot Boomerang, Watering Can, Muddy Paws) and three charms (Alarm Clock, Spring Boots, Second Breakfast).
- The rest cost Clover: Acorn Sling 15, Big Ears 25, Dandelion Puff 40 and Lucky Foot 60. That is 140 in all.
- The price is a number on each weapon's or charm's data file. 0 means Radish has it from the start.
- Something bought while a run is waiting on the title screen joins in from the next run.
- Starting a new run over a waiting one still pays for what was played of it.

## Family seed

- There are 20 words, each starting with a different letter, so a child who is just starting to read can match them. That makes 160,000 gardens.
- **The words and their order must never change**, or every seed a family has written down leads somewhere else. A test checks the first letters.
- Everything in the free game is on offer in these runs, bought or not. Otherwise two phones would be dealt different cards.
- The cards match for as long as both players choose the same ones. Each phone needs the same version of the game.
- *Again!* plays the same garden once more. The words are on the pause screen and at the end of the run.

## Choices

| Decision | Chosen | Why |
| --- | --- | --- |
| Map heights | Whole millimetres from an integer-only generator | The same seed must give the same map on Android and iOS |
| Hiding places | Radish tumbles off anywhere the crowd cannot follow | Otherwise the best plan is to sit on a rock for 8 minutes |
| Save file | Written beside the old one, then swapped in, with a checksum | A crash half way through a write leaves the last good save |
| Droppings | A burst is one more circle in the list that weapons already use | No new kind of damage to test |
| Slower vegetables | Enemies are given 70% of real time | One number slows walking, rolling, charging, the boss and his rings alike |
| Recharging Thump | Vegetables splatted by a Thump do not charge the next one | In a big enough crowd each Thump paid for the next, and Radish could stand still for ever |
| Boss health | 2,300, chosen over 24 gardens | A new player beats the boss in 16 gardens at 2,000, 13 at 2,300 and 10 at 2,600. More health hurts new players most, and players with everything bought not at all: they win 20 each time |
| What pays Clover | Time and the boss, not splats | Splats shoot up late in a run, so they would pay strong players many times more |
| What a run may offer | Fixed when the run starts, and kept in its save | A seed gives the same cards only when both phones have the same things open |
| Clover saved before the finished run is deleted | A crash in that instant pays twice | The other order could lose what a child has earned |
| Finding sounds | By file name when the game starts | A list of files would point at recordings that are not in git, and break for everybody else |
| Noises in a crowd | 12 at once at most, and a short gap before the same one plays again | Hundreds of vegetables can burst in a second |
| Shoving in the Stampede | Weapons shove less and less, and not at all from 12:00. Thump, twist, droppings and the shove after a hit still work | A shoved vegetable is stunned for a moment and cannot hurt Radish. Enough weapons at once kept the whole crowd stunned, and one build was still going after 900 s of Stampede |
| Staying in one spot | After 10 s within 4 m the vegetables dig their heels in, and by 20 s weapons no longer shove them. A few steps start the count again. Damage, thump, twist, droppings and the shove after a hit are as before | The same stun as in the row above. A player found that once she was powered up she could stand still and never be touched |
| Gnomes and a faster fire rate | More gnomes, not faster gnomes | Speeding up both would count the Alarm Clock twice |
| Whoever the cloud picks | Any enemy in range, with the boss as likely as each of the others | It is a joke about bad luck, and it keeps the cloud from being the best answer to the boss |
| Bunnies | [One ability each](bunny-abilities.md), since players asked for it. They used to be looks only | The map and the cards never depend on the bunny, so seeds still match |
| Bunny coats | A lit material that glows with its picture | The shading is painted on. The unlit shader would look the same but casts no shadow, and players judge jumps by the shadow |
| Help and seeds | Help never touches the map or the cards | Two phones with the same seed still match when one player has help |

## Balance, from the bot

These say the numbers are not broken. They do not say the game is fun.

| Check | Result |
| --- | --- |
| Whole runs over 24 gardens with everything bought, walking to the gate at 5:00 | 20 beat the boss, 9 to 42 s after he wakes |
| The same with only what a new player has | 13 beat the boss, 27 to 44 s after he wakes |
| The same with the full game as well | 10 beat the boss, 14 to 44 s after he wakes |
| Never moving, 200 seeds | The middle run lasts 28 s, and the luckiest 189 s |
| Never moving, with the full game | The middle run lasts 31 s, and the luckiest 232 s |
| Never moving, with all the help, 30 seeds | The middle run lasts 176 s in the free game and 141 s in the full game, and the luckiest 495 s. It cannot win, because the gate has to be walked to |
| Stick only and slow to react, with a new player's things or with everything | Beats 1 or 2 of 8 bosses without help, and 8 of 8 with it |
| Every upgrade, starting in the Stampede | Six strong builds in 12 gardens each, 144 runs in all. The longest lasts 247 s, or 258 s with all the help. 15:00 is 420 s |
| The same, with builds that make recipes | Five builds in 12 gardens each, 120 runs in all. The longest lasts 243 s, or 255 s with all the help |

**The full game won less often than the free one.** The figures above are from before that was looked into. [Milestone 5](milestone-5.md#the-full-game-and-the-free-one) has the causes, the fixes and newer figures. Making the boss weaker did not help: at 2,000 the full game still beat him in only 10 of 24.

**Three gardens were not enough.** The first test of the full game's strongest builds used gardens 1 to 3 and passed. Gardens 7 and 9 then lasted 571 and 560 s with no help, past the limit. The tests now use gardens 1, 7 and 9.

**Two limits were loosened for the new weapons.** These are test limits, not PRD ones. Both used to cap the luckiest run that never moves: 240 s without help and 540 s with it. Now it only has to end before 15:00, as every run must (G6). In its place, without help, nine runs in ten must end within 300 s.

**The full game has a looser limit of its own.** The middle run that never moves must end within 60 s in the free game, and within 120 s in the full game, because bees and clouds look after a Radish who stands still.

**Standing still pays a little.** With all the help on, the middle run earns about 17 Clover for it. It was about 42 before the vegetables [dug their heels in](#powered-up-and-standing-still).

The first version of grazing let a third of runs stand still for two minutes or more. Droppings now grow more slowly with the run, and Radish does not graze just after a hit.

### Powered up and standing still

A player reported that the start is hard, and that once you are powered up you can stand still and take no damage. Both are true.

**Why it worked.** Most weapon hits shove a vegetable, and a shoved vegetable is stunned for 0.18 s and cannot hurt Radish. With every weapon at its highest there were enough hits to keep the crowd off her. The tests only covered standing still from the first second, never powering up and then stopping.

**Tougher vegetables were not the answer.** With three times the health, just as many free-game runs still stood until the Stampede: 6 of 15.

The bot played until a moment, then let go of the stick for good. No help, and no bunny ability:

| When it stopped | Stood until the Stampede, before | Now | Middle run stood for, before | Now |
| --- | --- | --- | --- | --- |
| 5:00, free game | 8 of 11 | 0 of 11 | 218 s | 45 s |
| 5:00, full game | 9 of 11 | 0 of 11 | 244 s | 50 s |
| 6:30, free game | 10 of 11 | 0 of 11 | 178 s | 45 s |
| 6:30, full game | 9 of 10 | 1 of 10 | 183 s | 38 s |

- Starting to dig in after 5, 10 or 20 s made little difference to how long a run stood. 10 s leaves time to rest, graze and wake a shrine.
- A bot that keeps moving beat the boss as often as before in the free game, 10 of 16, and in 12 of 16 in place of 8 in the full game. That second change is within luck.
- Against the Fox it won 42 of 60 gardens with the rule and 41 without. The test for each boss used to play 12 gardens, and the Fox and the Ferret fell from 7 wins to 5 by luck. It now plays 24 and still asks for half.
- **A short walk still helps.** Standing for 9 s, walking about 5 m and standing again reached the Stampede in 13 of 43 runs, 2 of them untouched. Nothing has been done about it.
- **It is harder on a child who hardly moves.** With all the help on, somebody who never moves used to last about 6 to 7 minutes, and now lasts about 2 to 3.
- **The Big Skip helps, but it is not the cause.** Pikachu stood untouched from 5:08 to the Stampede in 1 garden of the 16 tried, with this full-game recipe. It now hits for 40 in place of 55, which ended that run. Over 16 gardens where it turned up every time, that changed little: 1 run stood to the Stampede at either strength, and the middle run fell from 143 s to 127 s. A bot that keeps moving beat the boss in 46 of 48 gardens at 40, and 47 at 55.
- **With every weapon and every charm at its highest, damage alone is still enough until 8:00.** That was tried by giving them all to her at the start, and 12 of 12 stood. It takes about 40 cards. By 6:30 the bot is at about level 32.

**The start is hard for slow players.** A bot that takes 1.2 s to react, with only the stick and a new player's things, flopped before 2:00 in 13 of 24 gardens. With more hearts and slower vegetables switched on it was 0 of 24. The start has not been changed.

## Frame rate on the phone

The same test each time: a Galaxy S9+, the fullest build of the day, the Stampede, about 90 seconds.

| Build | Average | Late frames | Over 33.6 ms | GPU time |
| --- | --- | --- | --- | --- |
| Milestone 3 | 60.1 fps | 23 of 5,409 | 0 | about 12.3 ms |
| With maps, droppings and help | 56.6 fps | 175 of 4,533 | 72 | 16 to 17 ms |
| After the changes below | 60.1 fps | 18 of 4,808 | 0 | about 12 ms |
| With five weapons and five charms | 59.0 fps | 78 of 4,724 | 17 | 13 to 17 ms |
| The same weapons, second run | 59.7 fps | 43 of 4,779 | 4 | 12 to 16 ms |
| The same weapons, playing as a bunny with a full model | 59.9 fps | 26 of 5,395 | 3 | 14 to 17 ms |

Two things changed: only what the camera can see is drawn, and a shine setting that Unity kept switching back on is now off for good.

**The last three rows play the same weapons**, so the gap between them is only how much one run differs from the next. Bones, an outline and a shadow for the bunny make no difference that shows.

**The full-game weapons and charms have not been timed on the phone yet.**

**The cause of the slow run is not known.** Switching things off one at a time inside a single run gave readings too close together to say which change mattered, and a warm phone may have played a part. If it comes back, compare two whole builds at the same battery temperature.

## Runs that survive a closed app (G8)

Checked by hand on the phone. The limit is 10 seconds lost.

| What was done | Clock before | Clock after |
| --- | --- | --- |
| App force-stopped while playing | 0:09 | 0:05 |
| Home button, then force-stopped | 0:09 | 0:09 |

## Still waiting for people

- **Milestone 4's gate:** an idea card from paper to playable in one sitting.
- **G9:** the youngest tester beats a boss with help switched on. A bot that is slow and uses only the stick can.
- **G14:** whether the kids find grazing funny.
- **Sounds:** nobody has listened to the stand-ins yet. They were checked for length and loudness only.
