# What is left before release

All the content in the [PRD](../prd/Radish_Rampage_PRD.md) is in the game: 10 weapons, 10 charms, 9 vegetables, 6 bosses, 3 maps, the Burrow, help, settings, digging, grazing, four bunnies and hats. What is left needs people, other phones, or accounts that only the family can open.

## Requirements

A test with the requirement's number in its name proves each one, unless the table says otherwise. The last column is what a test cannot settle.

| | Priority | Proved by | Still needs |
| --- | --- | --- | --- |
| G1 Weapons fire on their own | Must | A bot with only the stick clears the first wave | |
| G2 A level-up pauses the game | Must | Test | |
| G3 4 weapons and 4 charms | Must | `WithAllSlotsFullOnlyUpgradesAreOffered` | |
| G4 Maps from a seed | Must | Test, with whole numbers only | A look at the same seed on an iPhone |
| G5 The boss gate can be reached | Must | 1,000 gardens of every map | |
| G6 Nobody survives past 15:00 | Must | The strongest builds, on every map | |
| G7 Chests and shrines | Must | 1,000 gardens of every map | |
| G8 A run survives a closed app | Must | Tests, and [by hand on the Android phone](milestone-4.md) | The same on an iPhone |
| G9 Help options | Must | A slow bot with only the stick beats every boss | **The youngest tester, against the first boss** |
| G10 Family seed | Should | Test | Two real phones side by side |
| G11 Recipes | Should | Test | |
| G12 The run summary | Should | It is on the end screen | A player who can name their best weapon |
| G13 Hats | Could | Test. The same seeds play exactly the same with them in the game | |
| G14 Grazing | Should | Test | Whether the children find it funny |
| G15 Pick a bunny | Should | Test | |
| G16 Digging | Should | Test | |
| G17 Settings | Must | Test | |

## Gates that need people

The [gates ledger](milestones-1-and-2.md#gates-ledger) has the full list. None of them is marked passed.

- [ ] The children run, jump and slide for 5 minutes with nothing to fight. Use the *Feel* build.
- [ ] Both children start a second run without being asked
- [ ] One idea card goes from paper to playable in a single sitting
- [ ] The youngest tester beats the first boss with help on
- [ ] Somebody listens to the stand-in noises, and a parent approves every recorded voice

## Choices for the family

- [ ] **Walls do not fade.** The PRD asks for walls between the camera and Radish to fade out. The camera climbs over them instead, and she is hidden for [about 1% of a run](look.md#walls). Is that good enough?
- [ ] **How far out to zoom.** 12 m is the limit now. It runs a little slower than 8 m when the phone is already having a slow spell. The limit is `Furthest` in `CameraOrbit.cs`

## Phones

- [ ] A mid-range phone at 60 fps with 300 enemies
- [ ] What makes the Galaxy S9+ drop to about 56 fps for [a few minutes at a time](look.md), and whether it still does with no cable plugged in
- [ ] An iPhone 11, or something like it. This needs a signing identity
- [ ] From the icon to playing in under 10 seconds on a mid-range phone. The Galaxy S9+ reached the title in 1.36, 1.20 and 1.17 seconds
- [ ] Two fingers pinching to zoom, tried by the children. So far only tests have done it. If a stray finger zooms by mistake, the game remembers that too
- [ ] A 20-minute session of the finished game that never drops below the target
- [ ] The network traffic of the final build, recorded on both kinds of phone. [What the Android build already refuses](milestone-5.md#nothing-leaves-the-phone) helps, but does not replace it

## Shops

- [ ] An Apple developer account and a Google Play account
- [ ] The application ID, because both stores reject `com.example`
- [ ] The real title
- [ ] The price, then [a real shop](milestone-5.md#the-shop-is-a-stand-in) in place of the pretend one
- [ ] A one-page privacy policy that says nothing is collected
- [ ] About 20 testers for Google's closed test
