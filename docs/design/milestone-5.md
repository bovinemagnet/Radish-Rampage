# Milestone 5: Everything else

Paul Snow · version 0.0.0 · 23 December 2026

PRD scope: the other two maps, the Burrow, assists, the purchase and sound. Gate: every Must requirement passes, along with the network traffic check. The Burrow, assists and sound came early and are in [milestone 4](milestone-4.md).

## What is in

| Part | What it does |
| --- | --- |
| For grown-ups | A page off the title screen that says what the full game adds, and unlocks it |
| Recipes (G11) | A weapon at level 5 joins up with the right charm and turns into something new. There are ten, one for every weapon |
| Digging (G16) | Hold the paw and Radish tunnels under the crowd, then pops up somewhere else |
| Settings (G17) | One page for help, tunnels, buttons and sound, from the title and from a pause |
| [A better look](look.md) | Lawn, sky, trees, dark edges, and a Radish cut from the same blocks as everyone else |
| The Dog | A second boss for the Allotment, who comes with the full game |
| Compost Canyon | A second map, with its own look, its own vegetables, the Fox and the Ferret. It comes with the full game |
| The Midnight Greenhouse | A third map, at night, with three more vegetables, the Cat and the Ride-On Mower. It comes with the full game |
| Hats (G13) | Six hats, each earned by doing one silly thing. They are looks only, and free |
| Zoom | Pinch on the camera side of the screen, or turn a mouse wheel. The camera goes from 6 to 12 m away, or 18 on a computer, usually 8, and the choice is remembered |

**Still to do in this milestone:** a real shop.

## The page for grown-ups

- The way in is a small button on the title screen. No other screen mentions the full game.
- A sum in words comes first, every time, such as "What is seventeen times eight?". A wrong answer brings a different sum.
- *Restore* sits beside the purchase, as Apple asks.
- Buying opens the shelf and changes nothing else. Clover, bought things and a waiting run all stay.
- Website and support links belong on this page too, once there are any.

## The shop is a stand-in

The game asks a shop three things: the price, "buy it" and "was it bought before?". `IShop` in `Shop.cs` is that list. `PretendShop` answers for now:

| Build | What it does |
| --- | --- |
| Unity, and the family's Android build | Unlocks the full game for nothing, so it can be played |
| Any other build | Says "Not on sale yet", and nothing can be bought |

A real shop needs these first, and they are for the family to set up:

- [ ] An Apple developer account and a Google Play account
- [ ] The application ID, because both stores reject `com.example`
- [ ] The price
- [ ] A one-time product in each store, with Family Sharing switched on for iOS

Then one class that talks to the stores takes the place of `PretendShop`. Check whichever store package it uses for data collection before adding it. Apart from [playing together](playing-together.md#what-it-changes-about-the-promises), the store purchase is the only network traffic the PRD allows.

## Nothing leaves the phone

Version 1.0.0 never uses the network, and later versions only do for [playing together](playing-together.md#what-it-changes-about-the-promises). But Unity does two things of its own that have to be stopped.

**It collects diagnostics.** From Unity 6.7, a project that is linked to Unity's cloud collects diagnostics from its players [unless it is told not to](https://docs.unity.com/en-us/cloud/developer-data/configure-diagnostics-editor). This project was linked until 24 December 2026. The *off* in `UnityConnectSettings.asset` is an older switch. In spite of it, the editor reported collecting as on, and built the code for it into every app.

- The project is no longer linked. Nothing in the game used the link, and it put the cloud project's ID inside every app.
- `NoDiagnostics.cs` stays, in case somebody links it again. It says no whenever the editor opens and before every build. A build that would still collect something is refused.
- Unity keeps the answer in the `Library` folder, once for each kind of phone, so git cannot carry it.
- To build for the other kind of phone, choose it in the *Build Profiles* window first.

| Looked at in the finished app | Before | Now |
| --- | --- | --- |
| Kinds of collected data the iPhone app declares to Apple | 6 | 0 |
| Apple's advertising frameworks in the iPhone app | 2 | 0 |
| Mentions of Unity's diagnostics classes in the Android app, one of which reads the advertising ID | 8 | 0 |

The engine still holds a few names of parts that mention diagnostics. The part that does the collecting is no longer among the ones the iPhone app starts up, and Android's classes for it are gone.

**It asks Android for the internet**, in every app it builds. `NoInternet.cs` takes that out of every Android build except the one for playing together, and the phone itself then stops the game from sending anything.

A package could still ask for it again, so check each finished build. Only the one for playing together may have `INTERNET` in the answer:

```bash
aapt2 dump permissions Builds/radish-run.apk
```

- `aapt2` comes with Unity's Android support, in `SDK/build-tools`.
- This is stricter than the PRD, which allows the store purchase. The real shop may need the permission back. Check that when it goes in.
- The release check in the PRD still stands: record the network traffic of the final build on both kinds of phone. An iPhone has no such permission to refuse, so there the recording is the only proof.
- Until 24 December 2026 both of these were on. Android builds made before 06:12 that day, and the editor in Play mode until about 11:00, could have sent diagnostics to the family's own Unity cloud project. So could that morning's simulated iPhone. Nobody has looked yet at whether they did. The cloud project itself is still there, so the family can look.

## The iPhone build

*Radish Rampage > Build Run for iPhone* writes an Xcode project to `Builds/radish-run-ios`. Choose iOS in the *Build Profiles* window first, or use the command line with the editor closed:

```bash
unity run . -- -buildTarget iOS -executeMethod RadishRampage.EditorTools.PhoneBuild.IPhoneRun -logFile Logs/ios.log
```

Checked on 24 December 2026, with no real iPhone and no Apple account:

- The Xcode project compiles for a real iPhone, without a signature.
- A bot played the Stampede on a simulated iPhone 11. Nothing was missing from the six pictures taken. A simulator runs on the Mac's own processor, so it says nothing about speed.
- 20 seeds on each of the 3 maps, and 5,160 cards, came out the same on the Mac, the simulated iPhone and the Galaxy S9+.
- The hearts, the score and the title's corner buttons keep clear of the camera, in pictures from a simulated iPhone 11 and iPhone 16. The arrows for threats use the same sums, but no picture shows one beside the camera.
- The Burrow, hats, settings, sliders and family seed pages, and the sum that guards the grown-ups page, fit in pictures from a simulated iPhone 16 and iPhone SE. The first pictures showed the sliders in one column on the iPhone 16, with *Done* off the screen. On 16:9 phones, the longest map name also reached *Settings* on the title.
- A test, `EveryPageFitsEveryPhone`, lays out every page at 14 screen sizes. It fails if a button or a slider is off the screen or on top of another. It checks the words on the end of a run and on the best runs, but not on other pages, and not room for a camera.
- *Best runs* came later, in the left corner of the Burrow. Unlike the title's corner buttons it does not move over for a camera, so it needs a look on an iPhone.
- Nobody has seen the page that sells the full game on an iPhone, even a simulated one. The test above covers its buttons.
- A tap on the clock pauses, on every phone. An iPhone has no back button.
- A swipe from the edge does not close the game the first time, because thumbs land there. The second swipe does. This one has not been tried, because a simulator has no thumbs.

## Recipes

| Weapon at level 5 | Charm, any level | Makes | What it does |
| --- | --- | --- | --- |
| Carrot Boomerang | Big Ears | The Whole Bunch | 8 carrots in every direction, out and back |
| Watering Can | Second Breakfast | Soup of the Day | 4 wide dollops that shove |
| Muddy Paws | Spring Boots | Muddy Puddles | Bigger puddles that last longer |
| Acorn Sling | Lucky Foot | Lucky Conker | Hits hard, then bursts |
| Dandelion Puff | Alarm Clock | Dandelion Clock | 10 seeds all the way round |
| Bee Escort (full game) | Angry Compost (full game) | Angry Hive | The bees leave their ring, and fly out of hives that Radish leaves behind |
| Garden Gnome (full game) | Extra Helping (full game) | The Fishing Club | Three gnomes round a bucket, throwing 4 fish at a time |
| Runaway Mower (full game) | Slippery Soap (full game) | Clean Sweep | 3 soapy mowers, side by side, out and back |
| Wheelie Bin (full game) | Giant Seeds (full game) | The Big Skip | 3 full skips that flatten a wide path |
| Grumpy Cloud (full game) | Snooze Button (full game) | Rude Awakening | 4 clouds at once, each with an alarm clock's bells |

- It happens by itself, whichever half comes last. Radish keeps the charm.
- The card that finishes one has a gold *Recipe!* tag and says what it makes.
- In the Burrow, tapping something Radish has says what it goes with. A recipe that needs the full game is not mentioned until that is bought.
- Every free weapon has a recipe made only of free things, so family seeds have them too.
- Every weapon has one. A weapon without one takes up one of four slots and can never come to anything, which is part of [why the full game was harder](#the-full-game-and-the-free-one).

### How to add a recipe

1. In `Assets/RadishRampage/Content/Recipes`, copy a recipe that behaves the way you want.
2. Change its name, *From* and *With*, then its numbers. It has one level, so these are the finished numbers. It never uses *Price*, *Full Game* or anything called *Bonus*.
3. Add it to *Recipes* in `Run content`, and give it a noise. No code is needed.

- A weapon can be in only one recipe. A charm can be in several.
- It may behave differently from its weapon, as the hive does.
- A test checks that it does 1.25 to 4 times the damage of the level 5 weapon in a crowd.
- A build fails, and says why, if a half is missing or a weapon is used twice.

## Digging

- Tap the paw to thump, or hold it for a quarter of a second to dig. Both spend the same charge, so there is still one button and one thing to wait for.
- She dives in head first, takes 0.3 s to get under, and tunnels for up to 2 s at 11 m/s. The stick steers. With no stick she goes straight on.
- Letting go brings her up early. She comes out with a hop, and whoever is standing there is shoved away.
- Underground nothing can hurt her. Her weapons stop, she earns no charge, and she cannot rest or graze.
- The crowd and the boss keep looking for her at the hole.
- Rocks and walls stop a tunnel. She never comes up inside one.
- One press is one tunnel. In the air there is nothing to dig, so the paw thumps at once.
- Tunnels get shorter through the first 4 minutes of the Stampede, and then there are none.

Does it break the balance? From the bot, over 15 gardens or more each time:

| Plays by | Result |
| --- | --- |
| Holding the paw down and nothing else | The middle run lasts 150 s, and the luckiest 326 s |
| Digging whenever she can and nothing else | The middle run lasts 188 s, and the luckiest 533 s |
| Tunnelling out of every crowd, eight strong builds starting in the Stampede | The longest lasts 246 s, or 252 s with long tunnels that cave in, no limit and all the help. 15:00 is 420 s |

The numbers are *Dig In Seconds*, *Dig Seconds* and *Dig Speed* in `Run content`.

## Settings

| Setting | Choices, the usual one first |
| --- | --- |
| 5 more hearts, slower vegetables, jump the rings for me | Off, on |
| Noises | Loud, quiet, off |
| Music, and the sounds of the place | Loud, quiet, off |
| Old tunnels | Fill in, cave in |
| How many tunnels in a run | No limit, 10, 5, 3, none |
| Length of a tunnel | Normal, long, short |
| Buttons on the | Right, left |
| Size of the buttons | Normal, big, small |

- A tap moves a button on to its next choice. It counts at once, even in the middle of a run, and is kept on the device.
- Anything that is not as usual is pink.
- With *Cave in*, the whole tunnel drops 0.4 s after Radish is out. Whoever stands on it is stuck for 1.6 s, and that includes everyone looking down the hole.
- With a limit, the screen says how many tunnels are left each time she comes up. When there are none left, the paw thumps at once.
- In the family's build, the sliders are on this page too.

### How to change what is usual

1. Open `Assets/RadishRampage/Content/Run content`, and find *Tunnels*.
2. Set *After*, *Most In A Run* (-1 for no limit) and *Length Percent*.

It reaches every player who has not changed a tunnel setting. A number that is not on the page, such as 7 tunnels, shows as that number.

## Maps

With the full game, a button on the title screen changes the map, and the garden behind the title changes with it. Without it there is no button and no mention of one.

| Map | What grows there | Behind the gate |
| --- | --- | --- |
| The Allotment (free) | Peas, Leeks, Sprouts | The Marrow's Big Brother, or the Dog with the full game |
| Compost Canyon (full game) | Spuds, then Onions, then Chillies | The Fox, or the Ferret |
| The Midnight Greenhouse (full game) | Runner Beans, then Tomatoes, then Aubergine Knights | The Cat, or the Ride-On Mower |

- The choice is kept on the device. *Again!* stays on the map of the run that just ended.
- A family seed is always the Allotment, so phones with and without the full game still match.
- A run that is waiting keeps its own map, whatever the button says.
- The Canyon has tall walls, narrow ways and a steaming heap to climb. It is dug out of the bottom of a compost bin, so slats stand where the fence was, and giant forks and spades where the trees were.

- The Greenhouse has brick beds, long aisles and a giant flowerpot to climb. It is night, but not dark: the paving is pale and the moon is as bright as the sun is elsewhere, so that the crowd stands out.

**Spuds** split. One splat leaves two halves, which spring apart and sit stunned for 0.45 s. Each half counts as a splat. With 300 vegetables about, a Spud does not split, because that is as many as a phone has to draw.

**Onions** leave a cloud where they burst. It reaches 2.4 m from its middle, lasts 4 s, and takes 45% off Radish's speed while tears fly off her. Sliding or jumping in from outside carries her straight through.

**Chillies** leave a trail of little fires, each lasting 2.5 s. A fire costs a heart, like being touched, and a small hop clears it.

**Runner Beans** are faster than Radish can walk, so she cannot leave them behind. They burst at almost anything.

**Tomatoes** are slow, and throw. Every 4.5 s, one within 15 m lobs a splat at where Radish is standing. It lands 1.3 s later and costs a heart, then and for 0.9 s after.

- A red ring shows where it will land. A second ring grows inside it, and fills it as the splat comes down.
- There are never more than 3 in the air, however many Tomatoes there are. Keeping on the move is always enough.

**Aubergine Knights** carry a saucepan lid. It stops 70% of the damage from weapons on the side the Knight is facing. It does not stop their push: he still slides back, and the lid is knocked aside for 0.18 s. There are three ways round it:

- Hit him from behind. Planted things and carrots on their way back do it by themselves.
- Radish's own moves are not stopped at all: the twist, the thump, the droppings and, with soap, the slide.
- Those moves make him dizzy. While he is, the lid is down and weapons work on him as on anybody else.

About everything they leave on the ground:

- Clouds and fires grow for 0.4 s before they do anything, so there is time to move.
- They do nothing to her while she is in the air or in a tunnel, and nothing to the crowd at any time.
- There are never more than 60 on the ground. After that the furthest from Radish goes.
- They are not in the save. They are gone within seconds anyway.

### How to add a map

1. Copy `Compost Canyon` in `Assets/RadishRampage/Content`, and give it a title.
2. Draw a starting piece and at least one other. [How to draw a map piece](milestone-4.md#how-to-draw-a-map-piece) says how. The Canyon has 8.
3. List what grows there and who is behind the gate. At least one vegetable must be there from the start of a run.
4. Fill in *Look*: ground, walls, sky, light, and the small and tall things that stand about.
5. Add it to the end of *Full Game Maps* in `Run content`. The end matters, because a player's choice is kept by its place in the list.

A build fails, and says why, if something is missing. The tests for reaching everything, hiding places, whole runs and the strongest builds include it by themselves.

## Bosses

A boss goes round and round a list of moves. It follows Radish, warns, does its move, and is dizzy for a moment.

| Boss | Moves |
| --- | --- |
| The Marrow's Big Brother | Leaps and lands with a ring, then rolls |
| The Dog | Fetches: 3 rushes in a row, overshooting and skidding each time. Then 3 barks, each with a ring |
| The Fox | Plays tag: 4 quick dashes, to one side of Radish, then the other, then straight at her. Then he swishes his tail round twice, each with a ring |
| The Ferret | Digs after Radish and comes up under her with a ring, twice. Then a war dance: 5 short hops from side to side |
| The Cat | Sits, wiggles his bottom for 1.6 s, and jumps up to 20 m. Then 3 short pounces, each with a ring |
| The Ride-On Mower | Mows up and down: 4 long rushes in a row. Then revs twice, each with a ring |

- The seed decides who is behind the gate. With the full game, each map has two and either is as likely.
- A family seed always has the Marrow, so phones with and without the full game still match.
- An animal is never salad. A beaten animal lies down where he is and snores, and he is still there in the Stampede. He does not count as a splat.

From the bot:

| | The Marrow | The Dog |
| --- | --- | --- |
| Gate opened at 5:00, the free game's things on offer | Beaten in 39 of 48 gardens | 41 of 48 |
| The same, with the full game's things as well | 30 of 48 | 31 of 48 |
| Alone with him, 4 minutes in all, with only a stick | Hit 22 times dodging, 93 standing still | Hit 24 times dodging, 87 standing still |
| Stick only, slow to react, with all the help | 8 of 8 | 8 of 8 |

So he is no harder than the Marrow.

On the Canyon, with everything on offer:

| | The Fox | The Ferret |
| --- | --- | --- |
| Gate opened at 5:00 | Beaten in 31 of 48 gardens | 31 of 48 |
| Alone with him, 4 minutes in all, with only a stick | Hit 7 times dodging, 126 standing still | Hit 7 times dodging, 100 standing still |
| Stick only, slow to react, with all the help | 8 of 8 | 8 of 8 |

So the Canyon is about as hard as the Allotment. With only Spuds there it was easier, and the Fox was beaten in 40 of 48.

In the Greenhouse, with everything on offer:

| | The Cat | The Ride-On Mower |
| --- | --- | --- |
| Gate opened at 5:00 | Beaten in 33 of 48 gardens | 30 of 48 |
| Alone with him, 4 minutes in all, with only a stick | Hit 22 times dodging, 152 standing still | Hit 23 times dodging, 61 standing still |
| Stick only, slow to react, with all the help | 8 of 8 | 8 of 8 |

So all three maps are about as hard as each other. At first the Greenhouse was much harder, and each of its bosses was beaten in only 2 of 12. A hit that the saucepan lid stopped did not push the Knight back either, so a crowd of them walked straight through everything Radish threw.

In a few gardens the bot stands about on the way to the gate for a minute or more, so a person may do better. That is no hiding place: the crowd comes for her there, and overruns her about two minutes into the Stampede.

**The Ride-On Mower turns no more than 130 degrees in a second.** When it follows Radish it goes the way it is facing, in a bend. Between passes it stops and turns right round on the spot, which takes 1.4 s, so the safe place is behind it. Everybody else turns at once.

**A tunnel does not hide Radish from the Ferret.** Everybody else looks for her at the hole, but he hears where she really is.

- While he is under, nothing can hit him and he touches nobody. A molehill shows where he is.
- He stops for the last 0.6 s. The molehill shakes, and a red circle shows where not to be.
- The circle counts below ground too. If she is in it when he comes up, he sends her up as well, and it costs a heart.
- Digging at every chance and doing nothing else gets her hit 16 times in two minutes, against 50 for standing still.

### The full game and the free one

The full game used to beat only 22 of 48 bosses, where the free game beat 40. Two things caused about half of the gap, and both are fixed:

- **Four of the five paid weapons had no recipe.** Each took one of Radish's four slots and could never come to anything. Now every weapon has one. Recipes matter: the free game with none at all beats 15 of 24, not 20.
- **The paid charms crowded out everything else.** With twice as much on the shelf, upgrades and the other half of a recipe came up less often. They now keep the share they have in the free game, however much is on offer. The free game deals the same cards as before.

**The full game still wins less often: 61 of 96 fights against 80 of 96, on the Allotment.** It now makes nearly as many recipes, 284 against 301. No paid weapon is behind the rest. The charms that win least are Spring Boots (free), Slippery Soap and Angry Compost. The bot jumps only to clear a boss's rings and never sets out to slide, so it gets little from the first two, and Angry Compost is meant to bring a bigger crowd. Changing numbers to suit the bot could spoil them for people, so this needs players.

A Radish who never moves does a little better. Over 200 gardens the middle run went from 39 to 41 s, and those longer than 300 s from 12 to 15. The luckiest few last longer because of the new recipes: with the new way of dealing cards, 4 runs passed 480 s with the old six recipes and 12 with all ten. She always loses in the end, after 671 s at most.

Three of the new recipes fit in one run, because the carrots always have a slot. Two builds that cover all four last 246 s into the Stampede at most, even with all the help. 15:00 is 420 s.

Three guesses were wrong, and are here to save somebody trying them again. It is not the length of the list alone, one weak paid weapon (adding any one of them to the free game wins 22 or 23 of 24), or the strong Acorn Sling (without it, the free game still wins 18 of 24).

The bot has only just learnt to step out of a rush, so the figures in [milestone 4](milestone-4.md) are lower than it would manage now.

### How to change a boss, or add one

1. In `Assets/RadishRampage/Content`, open a boss, or copy one.
2. Its *Moves* are under *Stats*. Each is a *Leap*, a *Rush*, a *Bark* or a *Burrow*, with its own warning, length and rest. A new mix needs no code.
3. Give it a *Hello* that hints at how to dodge, an *Ending*, and a noise with its name.
4. On a *Rush* that goes more than once, *Zigzag* is how many degrees to the side each one points. The last goes straight at her.
5. For something heavy, *Turn Speed* is the most degrees it can turn in a second. 0 turns at once.
6. For an animal, add two *Steps* and a *Nap*. Leave them empty for something that rolls and bursts.
7. Add it to *Bosses* in the map it belongs to. In `The Allotment`, the first in that list must be in the free game.

A build fails, and says why, if a move has no warning or no rest, or if one ring would cut off another.

## Hats

| Hat | How to earn it, in one run |
| --- | --- |
| Flowerpot | Flop in the first minute |
| The Poo Hat | Leave 50 droppings |
| Molehill | Dig 3 tunnels |
| Slice of Marrow | Beat a boss |
| Saucepan | Make a recipe |
| Party Hat | Stay out until the Stampede |

- A hat is kept for good. The end of the run says which ones are new, and they are put on in the Burrow, behind *Hats*.
- Tapping one that is not earned yet says how to earn it. Tapping the one she is wearing takes it off.
- Every bunny can wear every hat. They change nothing in a run, cost no Clover and are never sold.
- A run counts when it is over. One that is put away counts when it ends, or when a new run takes its place. In that last case nothing is said, and the hat is just there in the Burrow.
- The names and the silly things are placeholders, until the children have had their say.

The two that count something are set from the bot, over 24 gardens each. Tunnelling out of trouble came to 3 tunnels or more in 20 of them, and 3 is also the fewest that Settings allows, apart from none. Grazing whenever nobody is near came to at least 61 droppings in every one.

### How to add a hat

1. In `Assets/RadishRampage/Content/Hats`, copy a hat that is earned in the way you want.
2. Change its *Title*, *Hint* and *Goal*. The goal is how many, or how many seconds.
3. Give it a *Mesh* and an *Icon*. The mesh stands on its own origin and looks along +Z. Radish's head is about 0.75 wide.
4. Add it to *Hats* in `Run content`. No code is needed.

A new kind of silly thing does need code: one more *Feat*, and one line in `HatData.EarnedIn`. A build fails, and says why, if a hat has no hint, mesh, icon or goal.

## Choices

| Decision | Chosen | Why |
| --- | --- | --- |
| What counts as a pinch | Two fingers on the camera side | The other thumb steers, so a pinch with one finger on each side would make Radish run |
| How near the camera comes | 6 m | Vegetables within 5 m of it shrink out of the way, and nearer than this that would be the ones round Radish |
| Where hats live | In the Burrow, on a page of their own | The title screen has enough buttons, and under the shelf nobody would find them |
| When a hat is awarded | When the Clover is paid | Everything it asks about is already in the save, so there is nothing new to keep during a run |
| Which button digs | The paw, held | The PRD allows two buttons in play, and both were taken. On 24 December 2026 some of the first people to try the game asked for a dig button, and it was decided to keep the hold, because it only takes getting used to |
| How many tunnels were dug | The last thing in the save, and optional | Runs put away before it was counted still load |
| Tunnel settings and seeds | They never touch the map or the cards | Two phones on the same family seed still match |
| A run put away in a tunnel | Carries on above ground, with the charge spent | No new part in the save, so waiting runs still load |
| Which map a saved run is on | Worked out by laying each map for its seed, and never stored | Old saves still load. A test checks that no two maps come out alike |
| What a map grows | A list of names from one shared list of vegetables | Saves and sounds know a vegetable by its place in that list |
| Who the boss is | The last thing in the save, and optional | Runs put away when there was only the Marrow still load, and still meet him |
| How animals move | A few poses shown in turn, like a flick book | It suits the blocky look, and each pose is a mesh that the family can replace |
| Whether a recipe has been made | Worked out from what Radish holds, never stored | Old saves still load, and it cannot disagree with her weapons |
| The charm afterwards | She keeps it | Taking it away would take its hearts or speed too, in the middle of a fight |
| A recipe's file | A kind of weapon file | Everything that draws, sounds or checks a weapon already works for it |
