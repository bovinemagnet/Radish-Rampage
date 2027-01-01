# How the game looks

**In one line:** a sunny toy allotment, cut from chunky blocks, with warm light, cool shade, and furious vegetables that are easy to see.

Compost Canyon is the same toy box at sunset: striped walls of rotted layers, dusky mauve ground, and pale vegetables.

## Rules

| Rule | Why |
| --- | --- |
| Every shape is cut in flat faces | One style for everything, including Radish. It also needs no detailed pictures |
| Colours come from the palette, and new ones are added there | It is `Sculptor.Palette`. Every mesh shares one material, which is what lets a phone draw 300 enemies |
| The ground stands well apart from everything that grows on it | This matters more than anything else here. The Allotment is lighter and yellower than any green vegetable. The Canyon is darker and bluer than a Spud |
| Everyone with a face has a dark edge, and nothing else does | A player sees at a glance who is alive |
| Radish is the only white and radish-red thing on the lawn | Her scarf shows from behind, which is where the camera is |
| Distant things fade to the colour of the horizon | It gives depth, and hides where the garden ends |
| The lawn is drawn 25 m further than the garden goes | Beside the fence the camera is past it, and would see where the world stops |
| Nothing else stands in front of Radish. Trees between her and the camera, and vegetables, chests, scarecrows and thrown things right by it, shrink away, and big thrown things start small and grow as they leave her | The crowd chases from behind, which is where the camera is |
| [A wall that hides Radish fades](#walls), just round her | She is hardly ever out of sight, and the rest of the wall still shows where she cannot go |
| Gold means "pick this up" | So no flower is yellow, and crumbs have a little light of their own, to stay gold in the shade |

## Light

| Part | Setting |
| --- | --- |
| Sun | Warm white, 48 degrees up, with soft shadows |
| Shade | Lilac-blue, never grey or black |
| Haze | Starts at 45 m and is complete at 140 m |
| Sky | A gradient, with a picture of the country all round and one of the clouds, which drift |

These are the Allotment's. Every map has its own, under *Look* in its file. `LandArt` paints the ground and walls, and `SkyArt` the country and the clouds. The Canyon has a lower, orange sun and a peach haze.

- **The land knows where it is shaded.** When a run starts, `LandShade` works out how much sky every part of the garden can see, and which parts the hills and cliffs keep the sun from. It keeps both in one small picture, which the ground, the walls and the plants all read. So a hollow is darker than a hilltop, and the phone has no shadow of the land to draw.
- **Grass is lit like the lawn it grows from.** `Plant.shader` takes a blade's colour from the ground below it. Gusts of wind wander over the garden and bend it.

## The land

- **Cliffs are cut in faces**, by `LandMesh`, with grass hanging over the top edge. Only what is drawn changed: Radish and the vegetables still walk on the same heights, so a seed gives the same garden as before.
- **What grows on top of a rock has dried in the sun.** Seen from above in the colour of the lawn, the top and the ground at its foot were one flat field. The Greenhouse has coping stones there, in a colour of their own.
- **Nothing meets in a straight line.** The ground creeps up the foot of a cliff with a ragged edge, and a bank that runs out on the side of a hill fades into it. In the Greenhouse, soil lies in heaps on the paving, and the walls have a stone cap.
- **Things stand on the ground, not over it.** The land is a little darker round every rock, flower and chest.
- **A bank is only drawn as a cliff if she cannot walk up it.** So a wall never looks like a slope, nor a slope like a wall.
- **The fence stands on a bank**, with things behind it that suit the map: trees on the Allotment, nettles and giant tools round the Canyon, and shelves, tomatoes and seed packets in the Greenhouse.
- **The country goes all the way round.** Fields, woods and three villages for the Allotment, the same at sunset for the Canyon, and by moonlight, through the ribs of the glass, for the Greenhouse. The camera never looks more than about 23 degrees up, so that is where all of it is.

## How she moves

- A run is a chain of hops, in `Hop`: she crouches, pushes off, stretches, and lands. Her ears trail behind.
- Each landing kicks up a little dust in the colour of the ground, and a slide kicks up more.
- On the title she breathes, flicks an ear now and then, and turns nearly to the camera.
- It is only how she is drawn. The rules never see it, and a friend's bunny does the same on every phone.

## How to change a drawing

1. Change it in `GardenArt.cs`, in `LandArt.cs` for the lawn and cliffs, or in `SkyArt.cs` for the sky.
2. For a mesh or an icon, choose *Radish Rampage > Draw the art again*. For the ground, walls or sky of a map, choose *Rebuild Run scene*.
3. Look at it in a crowd, not only close up.

A mesh or icon that the family made, and put in the data in place of ours, is never drawn over.

The three friends' own pictures are never touched either. `Coat.shader` gives them the same light and the same dark edge as Radish.

## The app icon

Radish on pink rays, picked by the family from five drafts. `AppIcon.cs` photographs her own model, so nothing in it comes from anybody else. To change it, edit that file and choose *Radish Rampage > Draw the app icon*. It draws four pictures and puts them in the project's settings for both kinds of phone.

| Picture | For |
| --- | --- |
| `App Icon` | An iPhone and the App Store, which allow no see-through parts and round the corners themselves |
| `App Icon Back` and `App Icon Front` | Android, which lays one over the other and cuts out a circle, a square or a shape of its own |
| `App Icon One Colour` | Android phones that paint every icon to match the wallpaper |

- Android may cut away all but the middle 66 of every 108 dots, so both ears stay inside that. A test checks it.
- Android 7 and older use other kinds of icon, and televisions want a wide banner. The game runs on neither, so those are empty.

## The dark edge

`Sculptor.Outline` adds a slightly bigger copy of the shape, turned inside out, so that only its far side shows. It is part of the mesh. The usual way needs a shader of its own and draws the whole crowd twice.

- Call it after the body and before the face, so that eyes and eyebrows stay clean.
- It is 3.5 cm wide, so it gets thinner with distance.

## What it costs on the phone

> **The look of 26 December 2026 has been timed on two phones, but only while they played together.** On 31 December and 1 January the Galaxy S9+ and S21 Ultra [made about 60 frames a second with it](playing-together.md#on-two-real-phones), with up to 300 enemies and the camera right out. The longest run was seven minutes, and nobody measured the heat or what there was to draw. Every other figure from a phone below is of version 1.0.0 or older.

| On the Mac, with the phone's settings | Version 1.0.0 | Now |
| --- | --- | --- |
| Triangles in an ordinary moment, on average | 63,000 | 86,000 |
| Triangles in the worst of those moments | 85,000 | 128,000 |
| Separate things to draw | 48 | 71 |
| Work for the processor in one frame | 0.51 to 0.59 ms | 0.50 to 0.51 ms |

- There is more to draw: cut cliffs, about nine times as much grass on the Allotment, and the country outside the fence. This matters, because the number of shapes might be what holds the S9+ back.
- Shadows are soft now, from a picture of 2048 x 2048 that reaches 36 m. They were tried before and turned off, to be kind to the battery. This look was made and judged with them on.
- Which plants are in view is worked out by a Burst job, `Pick`, and rings on the ground are only made again when they change. That is what paid for the grass.
- **If a phone turns out too slow**, take these away in this order, and measure after each: soft shadows (`Mobile_RPAsset`), then the number of tufts (`LandArt`), then the size of the shadow picture.

### Version 1.0.0 and older

Galaxy S9+, the Stampede with up to 300 enemies. The phone cannot draw more than 60 frames a second.

| Build | Sharpness | Edge smoothing | Average | Slow frames |
| --- | --- | --- | --- | --- |
| Before this look | 80% | None | 58.3 fps | 90 of 4,674 |
| This look | 80% | None | 59.9 fps | 19 of 3,602 |
| This look | 80% | 4x | 59.9 fps | 10 of 2,402 |
| This look | 100% | 4x | 59.8 fps | 13 of 1,798 |
| **This look, as shipped** | **100%** | **4x** | **60.0 fps** | **12 of 4,807** |
| This look, with soft shadows | 150% | 4x | 59.3 fps | 20 of 1,188 |

- **Measured again on 24 December**, with the Dog, the last four recipes and Spuds added: 60.0 fps twice, with 23 and 27 slow frames of about 4,800. A Stampede of nothing but Spuds gave 59.9 and 60.0.
- **Compost Canyon**, with Onions, Chillies and up to 60 clouds and fires on the ground: 60.0, 60.0 and 59.8 fps, with 12, 13 and 38 slow frames of about 4,800.
- **The Midnight Greenhouse**, in five runs: 57.2, 60.0, 60.0, 60.0 and 59.9 fps, with 134, 17, 10, 12 and 19 slow frames of about 4,800. The bad one came first, as it did with the Canyon. It is not from installing the game, because the 60.0 with 12 came straight after installing it again.
- **Zoomed right out**, 12 m instead of 8, in the Midnight Greenhouse: ten runs. Five gave 59.7 to 60.0 fps. The other five fell in a slow spell, and gave 54.8, 55.2, 56.2, 56.7 and 58.3.
- **The phone has slow spells, and nobody knows why.** In one, the game drops to between 55 and 58 fps with 70 to 200 slow frames. The older 8 m build has them too, at 57.2 and 57.7 fps in two of its six runs. Taking the clouds, the fires and the scenery away made no difference. Installing the game does not cause it. Neither does music, nor charging: one spell came and went with the battery already full.
- **Drawing less sharply does not cure them.** On 24 December 2026 a trial build switched between 100% and 80% sharpness every 10 seconds for 17 minutes, in the order 100, 80, 80, 100. The rule was set first: when 100% drops below 59.5 fps, does 80% reach it?
  - 100% dropped in 20 of the 24 rounds. 80% reached 59.5 in none of them, and was the better of the two in only 11.
  - The averages were 56.8 fps at 100% and 56.4 at 80%.
  - The graphics chip worked just as hard at 80%, though that is about a third fewer dots. Pictures from the phone show that the sharpness really did change.
  - So the number of dots is not what holds this phone back. The number of shapes might be: every vegetable is drawn once for itself, once for its dark edge and once for its shadow. That has not been tested.
- **Zooming out costs nothing, except in a slow spell.** Four runs switched between 8 and 12 m every 10 seconds. The two in a slow spell gave 57.4 and 56.5 fps at 8 m, against 54.6 and 54.8 at 12 m. The other two gave 59.8 to 60.0 at both.
- The link between the phone and the computer is a suspect, not a culprit. Restarting it on purpose, twice, gave 55.2 then 59.7, and 59.9 then 56.7. Of 17 runs timed around restarts, 8 were slow. All 8 came within about 6 minutes of one, but not every run that soon was slow.
- **So one run is not enough.** Measure at least three times before changing anything, and run an older build beside the new one.
- Measure with Unity closed, and wait ten minutes after closing it. Opening or closing it restarts the link to the phone, and that alone took one build from 0 to 28 long frames.
- The benchmark now plays zoomed right out, at 12 m. Figures from before that are at 8 m.
- A slow frame took more than 16.9 ms. The first row and the shipped one are whole 90 second runs. The rest come from trial builds that changed the settings every 20 seconds, over two runs, so small differences mean nothing.
- The last row is there to show how much room was left. Soft shadows were off in version 1.0.0.
- The phone slows its graphics chip down until the work just fits, so its *GPU ms* figure stays near 16 whatever is drawn. It does not show how much room is left.
- This phone draws the game at 1480 x 720. On a phone with a 1080p screen, 100% is as much work as the 150% row here.
- **Not measured yet:** a 1080p phone, an older or cheaper one, an iPhone, and how warm the phone gets in half an hour of play.

### On a Galaxy S25 Ultra

A much newer and faster phone, with Android 17. The same test, on 24 December 2026, with the music on and the phone's **power saving on**.

| Run | Average | Slow frames | Processor | Graphics |
| --- | --- | --- | --- | --- |
| 1 | 60.1 fps | 0 of 4,808 | 4.8 ms | 5.9 ms |
| 2 | 60.1 fps | 0 of 4,808 | 5.2 ms | 6.4 ms |
| 3 | 60.1 fps | 0 of 4,808 | 4.7 ms | 5.6 ms |

- It draws 2340x1080, which is more than twice as many dots as the S9+ at 1480x720.
- No slow spell came in these three runs. That is too few to say this phone never has one.
- Power saving also holds the screen at 60 pictures a second. With it off the screen can go to 120, and nobody has measured the game like that yet.
- The title came up in 0.50 seconds the first time, then 0.48, 0.34 and 0.36.
- The title and the buttons fit the longer screen, and stay clear of the camera hole.
- **Again on 25 December 2026**, with the ten best runs and the vegetables that dig their heels in, and power saving still on: three runs at 60.1 fps, with 0 slow frames in 15,626. The version from the day before kept its saves when this one went on. The best runs page fits, and a waiting run carried on.
- It is one of the fastest phones there is, so it says nothing about a mid-range one.

## Walls

Two things keep Radish in sight.

1. **The camera climbs** over a wall that is about to come between them, up to 4 m.
2. **The wall fades** whenever some of her is still covered, and so do a boss, a scarecrow and a crate. A hole opens round her in about a sixth of a second, and closes again behind her.

How it fades:

- The hole is in `Hole.hlsl`. `Land.shader` uses it for every map's ground and walls, and the content check fails a map whose do not. `Boss.shader` uses it for the bosses, scarecrows and crates, and is Unity's Simple Lit in everything else, so that a boss is lit like his crowd.
- The hole is made of fine dots. A wall that was really see-through would have to be drawn after everything else.
- It is the same size on the screen however near the camera the wall is, and it stops at the ground just in front of her feet.
- It only opens when something covers some of her. Otherwise it would nibble at the hillside she runs along.
- What counts is the cliff that is drawn, whose rocks and turf stick out up to half a metre further than the ground that everybody walks on. `LandMesh.Top` knows how far. Before it did, something of her was hidden behind solid rock for 0.51% of play, and now it is 0.07%. The bot played 6 Quick Hops for that, in two gardens of each map.
- A boss who stands around her has a hole right through him. With one in his front only, she would stand before the inside of his dark edge, which is black.
- As the marrow rolls over the camera he goes in fine dots, and while it is inside him only his shadow is drawn: from in there he is a black wall. The other bosses have legs or wheels, and fill only 13 to 46% of the space that this goes by, so they would blink out in plain sight. They are always drawn.
- Before bosses had a hole, one covered most of her for a twentieth of every boss fight, for up to 0.8 seconds at a time.
- While she digs, it shows the mound of earth above her. She is never below the ground's surface, so it never opens onto the sky.
- **It opens when it should.** The bot played 12 gardens of each map for up to 5 minutes, digging 130 tunnels. The hole opened one to four times a minute. Even zoomed right out, all of her was hidden with the hole less than half open for under 0.1% of play.
- **It should cost nothing until it opens.** This rests on one frozen moment. The Galaxy S9+ drew one frozen moment, with 232 enemies, in 14.1 ms with Unity's own ground and 14.1 ms with ours. With the hole open it took 15.6 ms, which still fits in 60 frames a second. Two other frozen moments wobbled by more than that difference, because the phone kept changing its speed.
- That is why the shader has two versions. A phone draws ground that may have holes in it more slowly all over, hole or no hole.
- In real play the gain is too small to see. Four runs each, with and without the second version, averaged 57.8 and 58.0 frames a second. In the stretches at 60, drawing took 15.5 ms with it and 15.8 ms without.
- Those times are of the shader in version 1.0.0, which was Unity's Simple Lit with a hole in it. Since then it does its own light, in `Daylight.hlsl`, which the plants share. After an update of Unity's render pipeline, look at all three gardens again.

The climb came first, and in version 1.0.0 it did most of the work, up to 9 m high. Beside a tall cliff that swung the camera nearly overhead and back within a second, and sometimes it jumped up by most of a metre in one frame. The hole can be relied on now, so `CameraLift` climbs less:

- It stops at 4 m, unless the camera would be in the ground. The hole does the rest.
- It looks 0.45 seconds ahead of her, but not past a wall that would stop her.
- It starts before a cliff is under the camera, 2.5 m away from it, and hurries only for that.
- It comes down slower than it goes up, so that it does not bob beside a row of rocks.

The bot played three Quick Hops in each garden, and both cameras followed the same runs:

| | Jumps in a minute | Fastest tilt, degrees a second | Hole open |
| --- | --- | --- | --- |
| The Allotment | 2.6, now 0 | 232, now 52 | 3.8%, now 3.5% |
| Compost Canyon | 4.6, now 0 | 184, now 57 | 7.2%, now 5.9% |
| The Midnight Greenhouse | 3.8, now 0 | 179, now 58 | 7.6%, now 7.7% |

- A jump is a frame in which the camera moves 12 cm further up or down than in the frame before.
- The hole is open for longer than she is covered, because it takes a moment to close.
- `TheCameraNeverJumpsOrTurnsOverInARealRun` plays one of those runs in each garden, from three distances.

The title looks at her with the sun beside the camera. When a run waits next to a rock, that side is often blocked, so it turns to the nearest one from which all of her shows.

## Score

Six things, each out of 5, judged on the same six moments before and after. 3 is the least that will do. The pictures from before used the desktop graphics settings and the ones from after used the phone's.

| | At first | Version 1.0.0 | Now | What changed it last |
| --- | --- | --- | --- | --- |
| Colours belong together | 3 | 4 | 4 | Everything new still comes from the palette |
| One style | 2 | 4 | 4 | The friends have the same edge and light as Radish |
| Light and depth | 2 | 3 | 4 | Land that shades itself, soft shadows, a country behind the fence |
| Easy to see who is who | 2 | 4 | 4 | Not touched |
| Menus and screens | 3 | 4 | 4 | Room round the buttons, and a dark page behind words |
| Moments feel like something | 3 | 3 | 4 | Hops, dust, ears that trail, and vegetables that turn round instead of flipping |

These are our own marks, and a stranger was harder on it. Somebody who had not seen the game before looked at pictures of a slightly earlier version, and gave 4, 3, 3, 4, 3 and 2. What they found wrong has been mended since, but they have not looked again. Whether the kids like it is for them to say.
