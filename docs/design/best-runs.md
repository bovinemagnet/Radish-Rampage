# The ten best runs on each map

**State:** approved and built on 25 December 2026, for v1.0.0. It works on the Galaxy S9+, with a save from before it and with full lists. The children have not tried it yet.

## Why

The game kept one number, the most splats ever, over every map and every bunny. A list gives a player who will never beat the best run something to aim for, and a reason to have another go.

## What it does

- Each map has a list of its ten best runs, by splats. A row has the place, the bunny who played, the splats, and how long the run lasted.
- *Best runs* in the Burrow opens it, at the map of the last run, or of the one that is waiting. *Next map* goes round the others.
- The end of a run says when it is on the list: "Number 3 on The Allotment!"

## Rules

- **Every run counts**, with help or without, a Quick Hop or a family seed. The best score has always worked this way. So does a run that was left waiting and then thrown away.
- A run with no splats is never on a list.
- A run that is only as good goes below the one that was there first.
- **Whoever has only the free map sees only that list.** The *Next map* button is not there, so nobody is told about what they do not have.
- **Nobody types a name.** The bunny shows who played, for as long as each child sticks to one. A name would be something to look after, and typing gets in the way of playing again.
- **The lists never leave the phone.** The [PRD](../prd/Radish_Rampage_PRD.md) leaves online leaderboards out of version 1.

## Older saves

The lists went on the end of the Burrow's save, as version 5. A save from before keeps its Clover, its hats and its best score, and starts with empty lists. The game had never written down which map that best score came from, so it cannot go on one. That is why an empty list says that there are no runs on it yet, and not that nobody has played.

A list is kept under the name of the map's file, and the bunny by its place in the bunny list. Neither may change.

## The bunnies' pictures

*Radish Rampage > Create missing content* draws one for any bunny that has none, from its model. *Draw the art again* does them all. A build stops if a bunny has no picture, and a test fails if one comes out as a black shape.

## The end of a run

A family seed, a new hat, a place on the list and four weapons can now all come at once. To make room, those lines are closer together, and the clock and hearts from the run are hidden behind that page. It says the time, the splats and the level itself.

## Approaches

| Approach | For | Against |
| --- | --- | --- |
| **A list for each map, in the Burrow** (chosen) | The maps are not equally hard, so one list would fill up with the easiest | One more page |
| One list for everything, with the map in each row | No page to turn | The map that gives the most splats would fill it |
| A button on the title screen | Quicker to find | All of its corners are taken |

## How it is checked

- `ARunTakesItsPlaceAmongTheBestOnItsMap`, `OnlyTheTenBestRunsStay`, `TheBestRunsAreKeptOnTheDevice` and `ABurrowFromBeforeTheBestRunsKeepsEverything` for the rules and the save.
- `ARunAmongTheBestIsSaidAtTheEndAndListedInTheBurrow` plays it through.
- `EveryPageFitsEveryPhone` lays out a full list, and the tallest end of a run there can be, on 14 sizes of screen.
