# On a Mac

**State:** asked for on 1 January 2027, and built the same day. It is the same game as on the phones, version 1.1.0, for the family's own Mac. The [PRD](../prd/Radish_Rampage_PRD.md) leaves computers out of version 1, so nothing here is needed for a release.

## How to build it

With the editor closed:

```bash
unity run . -- -buildTarget OSXUniversal -executeMethod RadishRampage.EditorTools.MacBuild.Together -logFile Logs/build-mac.log
open "Builds/mac/Radish Rampage.app"
```

*Radish Rampage > Build Run with friends for Mac* in the editor's menu does the same, once macOS is chosen in the *Build Profiles* window.

- The full game is free in it, and it has the family's sliders, as in the family's build for Android.
- **It is for the Mac that built it.** Nobody at Apple has seen or signed it, so another Mac will refuse to open it at first. Giving it to other people needs an Apple developer account.
- macOS asks once whether the game may look for friends on the network. Unity has no setting for the reason that the question gives, so `MacBuild.SayWhy` writes it into the finished app and signs the app again.

## The keys

| Key | What it does | On a phone |
| --- | --- | --- |
| WASD or the arrows | Run | Left thumb |
| Space | Jump, again in the air to twist, hold on the ground to slide | The big button |
| F | Thump, hold on the ground to dig and let go to come up | The paw |
| Move the mouse | Look round | Drag on the right half |
| Mouse wheel | Zoom | Pinch |
| Esc | Pause | A tap on the clock |
| Mouse, or WASD, the arrows and Enter | Pick a card or a button | A tap |

Bluetooth controllers go the same way as on a phone.

## What is not the same as on a phone

- **The words.** The game says *Click* and *F* where a phone says *Tap* and *the paw*. All of that is in `Desk.cs`.
- **No button to jump with.** The paw stays, small and in the corner, because it shows how full the Thump is. It has an F on it.
- **The mouse looks round by itself,** with no button held. Its pointer is put away while she runs, and comes back for the cards, the pause page and everything else that can be clicked. That is why the clock cannot be clicked. How fast it turns is `FreeMouseRadiansPerPixel` in `PlayerInput.cs`.
- **No *Buttons* in Settings,** because there are none to move or to make bigger.
- **A window** that can be pulled to any shape, or fill the screen. In one that is narrower than any phone, the words and buttons get smaller, so that they still fit. On the title they keep their place around the bunny.
- **Closing the game saves the run.** A phone puts a game away first, and that is when it saves. A computer just closes it.
- **The icon** has round corners and room around it, because macOS does not cut them out itself.

The picture is made with the phones' graphics settings. The game's look was made with those, and Unity's settings for computers change the light and the shadows. `MacBuildTests` checks that both get the same.

In the editor the game acts as it does on a phone. A test that is about a computer sets `Desk.Is`.

- **A big window has smaller buttons.** From about 1800 x 1010 dots, a page is 960 high and not 720, so everything on it is three quarters of the size and there is more room. All 20 things in the Burrow are in sight at once. Smaller windows and every phone are as they were. See `FitWindow` in `RunScreens.cs`, and the end of `Run.uss`.
- **The wheel zooms out to 18 m.** A phone stops at 12 m. A distance that was kept on a computer counts as 12 m on a phone.
- **The mouse has a speed in Settings:** Normal, Fast or Slow.

## What was tried

On 1 January 2027, on a Mac mini with an M4 Pro. A test version of the finished app played by itself with a pretend keyboard and mouse. It had saves of its own, and its sound was off. The Mac's screen was locked for nearly all of this, so the game was told to carry on without the focus, and nobody watched it. What is said about the look comes from pictures that the game took of itself.

- **Every key in the table,** each with what it should do: running, jumping, twisting, sliding, thumping, digging, looking round, pausing and carrying on.
- **The mouse and the arrows** were tried again later that day, when the mouse stopped needing a button. All four arrows ran, and the wheel zoomed. 300 dots of mouse turned the view 31 degrees. The game asked macOS for the pointer when the run began, let it go for the pause page, and asked again after it. macOS puts the pointer's jump to the middle of the window into the next move of the mouse, so the game leaves out the first move each time.
- **Every page** in windows of nine shapes, from square to very wide, by the same tests that check the phones.
- **Closing it in the middle of a run,** at 9.403 seconds. Opened again, it offered to carry on, and did so at 9.403 seconds.
- **Speed:** the game made 59.7 frames a second with 300 enemies, in the window that it opens with (2560x1440 dots), and 59.8 on the whole of a 6016x3384 screen. Both times 99 of 100 frames took less than 17.6 ms. This is the game's own count, not what a display showed.
- **Two copies in one garden,** through the real pages. When the host's window was closed, the friend read "The host has gone home" within a second.
- **With two real phones** in one garden, as the host and as a friend. [It went well](playing-together.md#on-a-mac-and-two-real-phones). The Mac's copy had no window.
- **What it sends:** nothing was seen, in a whole run alone. macOS counts the bytes that each app sends, and the game never came up. The same count found 283 kB for a host with a friend. Unity keeps a few numbers of its own among the game's settings on the Mac.

On 2 January 2027 the big window, the longer zoom, the mouse's speed and the offer of help were added. A test version of the finished app tried them by itself, this time in a window on an unlocked screen:

- **The big window.** At 1440 x 810 dots the page was the old one, and at 1920 x 1080 and 2560 x 1440 the big one. The smallest letters are 28 dots high at 2560 x 1440. That is a little more than ordinary words on this Mac's sharp screen.
- **The zoom.** The wheel stopped at 18.0 m, and that was kept. In pictures from the editor, all three gardens were clear to see from there, looking from as low and as high as the camera goes.
- **The mouse's speed.** On Fast, 300 dots turned the view 47 degrees.
- **The offer of help.** After a flop at 0:31 it was there, and the page started on "Again!". "Yes please!" began a new run with ten hearts and slower vegetables.
- **Speed with up to 300 enemies:** from 59.2 to 59.8 frames a second, in the window and on the whole 6016 x 3384 screen, from 8, 12 and 18 m. Each time 99 of 100 frames took less than 17.7 ms. On the whole screen the graphics chip needed about 10 ms for a frame, of the 16.7 that there are.

An earlier try on the whole screen gave 33 frames a second. The test was saving pictures of 20 million dots while it was timing, and without them that was gone.

## What is left

- [ ] A person at the keyboard, and children above all.
- [ ] Listening to it. The music and the noises are in the app, but nobody has heard them from it.
- [ ] Looking round with a real mouse. Whether it turns too fast or too slowly is a guess so far, and nobody has seen the real pointer go away and come back.
- [ ] Going to another window in the middle of a run, and coming back. The game should pause and save, as on a phone, the pointer should come back, and the friends of a host should wait.
- [ ] A person on this Mac and another on a phone, who tap the four words. So far they have only played by themselves.
- [ ] What macOS asks about the network. The tests were started in a way that never makes it ask, and it may ask again after every new build.
- [ ] A trackpad, to look round with one finger while the other hand is on the keys.
- [ ] A real controller.
- [ ] A Mac with an Intel chip. The app has the code for one, but nobody has run it.
- [ ] Any other Mac at all. See [how to build it](#how-to-build-it).

## Saves

They are in `~/Library/Application Support/Radish Rampage/Radish Rampage`. The editor uses the same folder, so a run that is left waiting in one is waiting in the other.
