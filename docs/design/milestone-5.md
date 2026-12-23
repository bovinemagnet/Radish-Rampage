# Milestone 5: Everything else

Paul Snow · version 0.0.0 · 23 December 2026

PRD scope: the other two maps, the Burrow, assists, the purchase and sound. Gate: every Must requirement passes, along with the network traffic check. The Burrow, assists and sound came early and are in [milestone 4](milestone-4.md).

## What is in

| Part | What it does |
| --- | --- |
| For grown-ups | A page off the title screen that says what the full game adds, and unlocks it |
| Recipes (G11) | A weapon at level 5 joins up with the right charm and turns into something new. There are six |

**Still to do in this milestone:** a real shop, Compost Canyon, the Midnight Greenhouse, and hats if there is time.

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

## Recipes

| Weapon at level 5 | Charm, any level | Makes | What it does |
| --- | --- | --- | --- |
| Carrot Boomerang | Big Ears | The Whole Bunch | 8 carrots in every direction, out and back |
| Watering Can | Second Breakfast | Soup of the Day | 4 wide dollops that shove |
| Muddy Paws | Spring Boots | Muddy Puddles | Bigger puddles that last longer |
| Acorn Sling | Lucky Foot | Lucky Conker | Hits hard, then bursts |
| Dandelion Puff | Alarm Clock | Dandelion Clock | 10 seeds all the way round |
| Bee Escort (full game) | Angry Compost (full game) | Angry Hive | The bees leave their ring, and fly out of hives that Radish leaves behind |

- It happens by itself, whichever half comes last. Radish keeps the charm.
- The card that finishes one has a gold *Recipe!* tag and says what it makes.
- In the Burrow, tapping something Radish has says what it goes with. A recipe that needs the full game is not mentioned until that is bought.
- Every free weapon has a recipe made only of free things, so family seeds have them too.

### How to add a recipe

1. In `Assets/RadishRampage/Content/Recipes`, copy a recipe that behaves the way you want.
2. Change its name, *From* and *With*, then its numbers. It has one level, so these are the finished numbers. It never uses *Price*, *Full Game* or anything called *Bonus*.
3. Add it to *Recipes* in `Run content`, and give it a noise. No code is needed.

- A weapon can be in only one recipe. A charm can be in several.
- It may behave differently from its weapon, as the hive does.
- A test checks that it does 1.25 to 4 times the damage of the level 5 weapon in a crowd.
- A build fails, and says why, if a half is missing or a weapon is used twice.

## Choices

| Decision | Chosen | Why |
| --- | --- | --- |
| Whether a recipe has been made | Worked out from what Radish holds, never stored | Old saves still load, and it cannot disagree with her weapons |
| The charm afterwards | She keeps it | Taking it away would take its hearts or speed too, in the middle of a fight |
| A recipe's file | A kind of weapon file | Everything that draws, sounds or checks a weapon already works for it |
