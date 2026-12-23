# Milestone 5: Everything else

Paul Snow · version 0.0.0 · 23 December 2026

PRD scope: the other two maps, the Burrow, assists, the purchase and sound. Gate: every Must requirement passes, along with the network traffic check. The Burrow, assists and sound came early and are in [milestone 4](milestone-4.md).

## What is in

| Part | What it does |
| --- | --- |
| For grown-ups | A page off the title screen that says what the full game adds, and unlocks it |

**Still to do in this milestone:** a real shop, recipes, Compost Canyon, the Midnight Greenhouse, and hats if there is time.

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

Then one class that talks to the stores takes the place of `PretendShop`. Check whichever store package it uses for data collection before adding it. The store purchase is the only network traffic the PRD allows.
