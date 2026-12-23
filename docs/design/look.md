# How the game looks

**In one line:** a sunny toy allotment, cut from chunky blocks, with warm light, cool shade, and furious vegetables that are easy to see.

## Rules

| Rule | Why |
| --- | --- |
| Every shape is cut in flat faces | One style for everything, including Radish. It also needs no detailed pictures |
| Colours come from the palette, and new ones are added there | It is `Sculptor.Palette`. Every mesh shares one material, which is what lets a phone draw 300 enemies |
| The ground is lighter and yellower than any vegetable | A green crowd must stand out on green ground. This matters more than anything else here |
| Everyone with a face has a dark edge, and nothing else does | A player sees at a glance who is alive |
| Radish is the only white and radish-red thing on the lawn | Her scarf shows from behind, which is where the camera is |
| Distant things fade to the colour of the horizon | It gives depth, and hides where the garden ends |
| Nothing stands in front of Radish. Trees, vegetables and thrown things right by the camera shrink away, and big thrown things start small and grow as they leave her | The crowd chases from behind, which is where the camera is |
| Gold means "pick this up" | So no flower is yellow |

## Light

| Part | Setting |
| --- | --- |
| Sun | Warm white, 48 degrees up, with shadows |
| Shade | Lilac-blue, never grey or black |
| Haze | Starts at 45 m and is complete at 140 m |
| Sky | A gradient, with hills and clouds from one picture |

All of it is set in `SceneBuilder.Build`, and the lawn, cliffs and sky are painted in `LandArt`.

## How to change a drawing

1. Change it in `GardenArt.cs`, or in `LandArt.cs` for the lawn, cliffs and sky.
2. For a mesh or an icon, choose *Radish Rampage > Draw the art again*. For the lawn, cliffs or sky, choose *Rebuild Run scene*.
3. Look at it in a crowd, not only close up.

A mesh or icon that the family made, and put in the data in place of ours, is never drawn over.

## The dark edge

`Sculptor.Outline` adds a slightly bigger copy of the shape, turned inside out, so that only its far side shows. It is part of the mesh. The usual way needs a shader of its own and draws the whole crowd twice.

- Call it after the body and before the face, so that eyes and eyebrows stay clean.
- It is 3.5 cm wide, so it gets thinner with distance.

## What it costs on the phone

Galaxy S9+, the Stampede with up to 300 enemies. The phone cannot draw more than 60 frames a second.

| Build | Sharpness | Edge smoothing | Average | Slow frames |
| --- | --- | --- | --- | --- |
| Before this look | 80% | None | 58.3 fps | 90 of 4,674 |
| This look | 80% | None | 59.9 fps | 19 of 3,602 |
| This look | 80% | 4x | 59.9 fps | 10 of 2,402 |
| This look | 100% | 4x | 59.8 fps | 13 of 1,798 |
| **This look, as shipped** | **100%** | **4x** | **60.0 fps** | **12 of 4,807** |
| This look, with soft shadows | 150% | 4x | 59.3 fps | 20 of 1,188 |

- A slow frame took more than 16.9 ms. The first row and the shipped one are whole 90 second runs. The rest come from trial builds that changed the settings every 20 seconds, over two runs, so small differences mean nothing.
- The last row is there to show how much room is left. Soft shadows hardly show at this size, so they are off, which is kinder to the battery.
- The phone slows its graphics chip down until the work just fits, so its *GPU ms* figure stays near 16 whatever is drawn. It does not show how much room is left.
- This phone draws the game at 1480 x 720. On a phone with a 1080p screen, 100% is as much work as the 150% row here.
- **Not measured yet:** a 1080p phone, an older or cheaper one, an iPhone, and how warm the phone gets in half an hour of play.

## Score

Six things, each out of 5, judged on the same six moments before and after. 3 is the least that will do. The pictures from before used the desktop graphics settings and the ones from after used the phone's.

| | Before | After | What changed it |
| --- | --- | --- | --- |
| Colours belong together | 3 | 4 | Everything new comes from the palette |
| One style | 2 | 4 | Radish was smooth, and cones and boxes were inside out |
| Light and depth | 2 | 3 | Sky, haze, cool shade and trees |
| Easy to see who is who | 2 | 4 | Paler lawn and dark edges |
| Menus and screens | 3 | 4 | Redrawn icons, and a title that can be read |
| Moments feel like something | 3 | 3 | Not touched |

These are our own marks. Whether the kids like it is for them to say.
