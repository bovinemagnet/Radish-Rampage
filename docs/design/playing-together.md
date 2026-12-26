# Playing together

**State:** asked for on 26 December 2026, after v1.0.0, and being built. First on one Wi-Fi network, and later over the internet, joined with a shared game key. The [PRD](../prd/Radish_Rampage_PRD.md) leaves multiplayer out of version 1, so none of this is in v1.0.0.

## How it plays

These are first choices, made so that building could start. Any of them can change once people have played.

| | Choice | Why |
| --- | --- | --- |
| How many | 2 to 4 bunnies in one garden | The phones a family has |
| Shared | The garden, the clock, the vegetables, the boss, crumbs and levels | Nobody falls behind, and nobody argues over crumbs |
| Each their own | Bunny, hearts, weapons, charms, Thump, tunnel, droppings | Everybody builds their own rabbit |
| Level-up cards | Everybody levels up at once. The game waits until all have picked | G2: nothing moves while a card is open |
| Crates | One bunny opens it, and everybody finds something | No racing for crates |
| Flopping | A bunny who flops lies there until a friend stands beside her for 3 seconds. The run ends when all of them have flopped | Nobody sits out for long |
| Vegetables | Each one goes for the bunny who is nearest on foot | |
| Difficulty | More vegetables, and tougher ones, for each extra bunny, never over 300 | The Galaxy S9+ already dips a little at 300 |
| Help options | *Slower vegetables* counts for everyone if anyone has it on. The rest are each their own | |
| Names | None. A player is a bunny and a colour | No typing, so nothing to chat with and nothing about anybody |
| Records | A run together earns Clover, but does not go in the ten best runs | More bunnies splat more, so the lists would mean nothing |
| A solo run that is waiting | Stays where it is, and can still be carried on | Joining a friend must not cost anybody a run |

## How it works

One phone, the host, plays the real run. The others send what their thumbs are doing, and get back what the garden looks like about 20 times a second.

| | Good | Bad |
| --- | --- | --- |
| **One phone decides** (chosen) | One set of rules, and the phones can never disagree | Everybody's bunny would move a moment late, so each phone also moves its own at once and is put right when the host answers |
| Every phone plays the same steps | Very little to send | Steps are as long as a frame, and the crowd is worked out on several threads, so two phones soon disagree |
| Each phone decides about its own bunny | Moves at once | Two sets of rules to keep the same |

The rules do not know about the network. `Run` holds a list of players, and a test can play one with several bots and no phone at all.

## The game key

Four words from the family seed's list, tapped on the same kind of screen. On one Wi-Fi network they say which phone is the host, so nothing has to be looked up and nobody else is asked.

## What it changes about the promises

- **Android's internet permission.** v1.0.0 refuses it, so [the phone itself stops the game from sending anything](milestone-5.md#nothing-leaves-the-phone). Android wants that permission even for two phones on one Wi-Fi network. Until the family says yes to it, no build asks for it.
- **Everything else stays:** no accounts, names, chat, ads or collected data, and the game still plays with no network at all.
- **Over the internet** two phones cannot usually find each other, so something in the middle has to pass messages on. Somebody has to run it. That is a choice for the family, later.
