# What is left before release

All the content in the [PRD](../prd/Radish_Rampage_PRD.md) is in the game: 10 weapons, 10 charms, 9 vegetables, 6 bosses, 3 maps, the Burrow, help, settings, digging, grazing, four bunnies and hats. What is left needs people, other phones, or accounts that only the family can open.

## Requirements

A test with the requirement's number in its name proves each one, unless the table says otherwise. The last column is what a test cannot settle.

| | Priority | Proved by | Still needs |
| --- | --- | --- | --- |
| G1 Weapons fire on their own | Must | A bot with only the stick clears the first wave | |
| G2 A level-up pauses the game | Must | Test | |
| G3 4 weapons and 4 charms | Must | `WithAllSlotsFullOnlyUpgradesAreOffered` | |
| G4 Maps from a seed | Must | Test, with whole numbers only | A look at the same seed on a real iPhone. [A simulated one agrees](milestone-5.md#the-iphone-build) |
| G5 The boss gate can be reached | Must | 1,000 gardens of every map | |
| G6 Nobody survives past 15:00 | Must | The strongest builds, on every map | |
| G7 Chests and shrines | Must | 1,000 gardens of every map | |
| G8 A run survives a closed app | Must | Tests, and [by hand on the Android phone](milestone-4.md) | The same on an iPhone |
| G9 Help options | Must | A slow bot with only the stick beats every boss | **The youngest tester, against the first boss** |
| G10 Family seed | Should | Test | Two real phones side by side |
| G11 Recipes | Should | Test | |
| G12 The run summary | Should | Test | A player who can name their best weapon |
| G13 Hats | Could | Test. The same seeds play exactly the same with them in the game | |
| G14 Grazing | Should | Test | Whether the children find it funny |
| G15 Pick a bunny | Should | Test | Somebody who has not been told says what their bunny is good at |
| G16 Digging | Should | Test | |
| G17 Settings | Must | Test | |

## Everything else the PRD asks for

These lines of the PRD have no number, so they are easy to miss.

| | Proved by | Still needs |
| --- | --- | --- |
| Radish's moves: jump and twist, slide, thump, dig, loaf, graze | A test for each | |
| Vegetables burst into salad, and Radish flops and goes home in a wheelbarrow | Pictures for the salad. `AFlopEndsWithARideHomeInAWheelbarrow` | |
| A winner can stay for the Stampede to chase a high score | `BeatingTheBossWinsAndTheRunCanGoOn`, `TheMostSplatsInARunAreKeptOnTheDevice`, and [the ten best runs on each map](best-runs.md) | |
| A stick where the thumb lands, and two buttons | Tests, with either hand | |
| The camera drifts behind her, so nobody has to touch it | Test. The bot never touches it either | |
| Walls and trees in front of her fade | [Tests for walls](look.md#walls), `ATreeInFrontOfRadishIsGoneAndOneFarBehindHerIsWhole` | |
| Arrows for threats off the screen | `AnArrowPointsAtTheBossOnlyWhileHeIsOffTheScreen`, pictures for leeks | |
| Buttons can be bigger, and swap sides | `G17_SettingsCountAtOnceAndAreRemembered` | |
| Bluetooth controllers | A pretend controller plays every scene | A real one |
| 10 weapons, 10 charms, 9 vegetables, 6 bosses, 3 maps, and which are free | Tests | |
| Buying: behind a sum, never after a run, takes nothing away, can be restored | `TheFullGameIsSoldOnlyBehindASumAndTakesNothingAway` | A real shop |
| A new vegetable or recipe needs only a file | Tests | |
| A recording dropped in the folder is heard | Tests | |
| Map pieces are checked for traps, and mistakes explained | Tests | |
| Sliders work in the middle of a run | `SlidersChangeTheRunBeingPlayedAndTheNextOne` | |
| A missing mesh, sound or number fails the build | Tests | |
| Saves are on the device, versioned, and survive a crash | Tests | |
| No analytics, ads or accounts | [Unity's diagnostics are refused](milestone-5.md#nothing-leaves-the-phone), and the packages are gone. Version 1.0.0 has no internet permission on Android. Version 1.1.0 asks for it, but only to [play together](playing-together.md#what-it-changes-about-the-promises) | The network recording |
| One codebase for both shops | The Android build, and [an iPhone build](milestone-5.md#the-iphone-build) that has only run on a simulated iPhone | A real iPhone |
| Credits by nickname | `TheCreditsAndWhatTheGameIsMadeOfOpenFromSettings` | [The nicknames](milestone-4.md#how-to-change-the-credits), and who thought of what |
| 10 things in the game began as a child's idea | | The children's ideas |
| 7 of 10 people play again, and a first-timer lasts 2 minutes | | 10 people |

## Gates that need people

The [gates ledger](milestones-1-and-2.md#gates-ledger) has the full list. None of them is marked passed.

- [ ] The children run, jump and slide for 5 minutes with nothing to fight. Use the *Feel* build.
- [ ] Both children start a second run without being asked
- [ ] One idea card goes from paper to playable in a single sitting
- [ ] The youngest tester beats the first boss with help on. One player has said that [the start is hard](milestone-4.md#powered-up-and-standing-still), so try *5 more hearts* and *Slower vegetables* with them first
- [ ] Somebody who has powered up stands still, and says whether it still works. [It should not](milestone-4.md#powered-up-and-standing-still) any more
- [ ] Somebody listens to the music, and to how it repeats, and reads the terms it came with. It has been heard on a Galaxy S25 Ultra, and "music is ok". How it repeats, and the terms, are still to check
- [ ] Somebody listens to the stand-in noises, and a parent approves every recorded voice

## Choices for the family

- [ ] **What the score is.** The best score is the most splats in one run, because the number is on the screen all the time. It could be how long Radish lasts instead. Each map has [a list of its ten best runs](best-runs.md), in the same order. Every bunny and every kind of help counts the same
- [ ] **How far out to zoom.** 12 m is the limit now. It runs a little slower than 8 m when the phone is already having a slow spell. The limit is `Furthest` in `CameraOrbit.cs`
- [ ] **Whether tapping the clock is the right way to pause.** It works on every phone now, because an iPhone has no back button. The PRD allows two buttons on the screen, and both are taken, so the clock has a small pause mark beside it and no button of its own. Nobody has tried it with a real thumb yet

## Phones

The mid-range phone and the iPhone wait until after v1.0.0, which is for the Galaxy S9+ and the family. That was decided on 25 December 2026. They are still needed before the game goes in a shop.

- [ ] A mid-range phone at 60 fps with 300 enemies
- [x] [The look of 26 December 2026](look.md#what-it-costs-on-the-phone) on a phone. The Galaxy S9+ and S21 Ultra made about 60 frames a second with it, for up to seven minutes and with up to 300 enemies
- [ ] The same look for 20 minutes, with the heat and the dips written down
- [ ] What makes the Galaxy S9+ drop to about 56 fps for [a few minutes at a time](look.md). [There is more to draw when it does](milestone-3.md#again-with-the-chip-speeds-written-down). [It is not the cable](milestone-3.md#with-no-cable) either. Still to try, after v1.0.0: fewer shadows or dark edges. A Galaxy S25 Ultra had none in [three runs](look.md#on-a-galaxy-s25-ultra)
- [ ] An iPhone 11, or something like it. [The Xcode project](milestone-5.md#the-iphone-build) is ready, but putting it on a phone needs an Apple account
- [ ] From the icon to playing in under 10 seconds on a mid-range phone. The Galaxy S9+ reached the title in 1.36, 1.20 and 1.17 seconds
- [ ] Two fingers pinching to zoom, tried by the children. So far only tests have done it. If a stray finger zooms by mistake, the game remembers that too
- [ ] How vegetables look as they grow out of the ground, which takes 0.45 s. Pictures taken frame by frame look right, but nobody has watched it
- [ ] Whether the offer of help after an early flop is taken, and is kind. It comes after a flop before 3:00, and turns on more hearts and slower vegetables
- [ ] A 20-minute session of the finished game that never drops below the target. The Galaxy S9+ failed [one on the cable](milestone-3.md#a-20-minute-session) and [one off it](milestone-3.md#with-no-cable), and heat was not the reason in either. The family accepted its small dips for v1.0.0 on 25 December 2026
- [ ] The network traffic of the final build, recorded on both kinds of phone. [What version 1.0.0 refuses on Android](milestone-5.md#nothing-leaves-the-phone) helps, but does not replace it. Version 1.1.0 cannot refuse it, so there the recording is the only proof

## Playing together

This is new in version 1.1.0. On 31 December 2026 two real phones [played together by themselves](playing-together.md#on-two-real-phones), and the day after they did so [with a Mac as well](playing-together.md#on-a-mac-and-two-real-phones). Both went well. They have also played [through the relay](playing-together.md#on-real-phones-through-the-relay), but only inside one home. [Its own page](playing-together.md#what-is-left) has the full list.

- [ ] Version 1.1.0 on every phone that plays, because both sides need the same version. The Galaxy S9+, S21 Ultra and S25 Ultra have it, the Note 8 does not
- [ ] Two real phones on one Wi-Fi network, with a person on each
- [x] The phone that opened the garden is put away for a few seconds in the middle of a run. The friend's game waits, and then carries on without jumping back
- [x] The speed on the Galaxy S9+ as the host with one friend: 60 frames a second
- [x] The same with three friends, for half a minute at a time
- [ ] The same for a whole run, and with four phones
- [ ] The relay on a computer at home, and then two phones in two homes
- [ ] An iPhone on either side

## On a Mac

The [version for the family's Mac](mac.md) is not for a release, so none of this holds one up. [Its own page](mac.md#what-is-left) has the full list.

- [ ] A person at the keyboard, who also listens. So far only a pretend keyboard and mouse have played it, with the sound off
- [ ] Looking round with a real mouse, and whether it turns at a good speed
- [ ] Going to another window in the middle of a run, and coming back
- [x] A Mac and [two real phones](playing-together.md#on-a-mac-and-two-real-phones) in one garden, playing by themselves
- [ ] The same with a person at each, who taps the words

## Shops

- [ ] An Apple developer account and a Google Play account
- [ ] The application ID, because both stores reject `com.example`
- [ ] The real title
- [ ] The price, then [a real shop](milestone-5.md#the-shop-is-a-stand-in) in place of the pretend one
- [ ] A one-page privacy policy that says nothing is collected
- [ ] Whether Unity asks for more notices in the small print than the ones there now, for its engine and for Burst
- [ ] Whether the music needs more than "Made with Ludo" on the [About page](milestone-4.md#how-to-change-the-about-page). Nobody has read its terms yet
- [ ] About 20 testers for Google's closed test
