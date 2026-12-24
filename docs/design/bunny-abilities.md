# A special ability for each bunny

**State:** proposed on 24 December 2026, and waiting to be approved. Nothing here is built.

## Why

Players said that each bunny should have a special ability. Today the choice changes only how the bunny looks. It should change how you play, and each ability should suit that bunny.

## The four abilities

All of them work on their own, or through a move every bunny already has. There is no new button.

| Bunny | What they are like | Ability | Now, for everybody | With the ability |
| --- | --- | --- | --- | --- |
| Tuzi | Bossy, loving, adventurous. Looks after her sister | **Look out!** Bigger thumps, ready sooner | Reaches 8 m, ready after 25 splats | 10 m, and 19 splats |
| Tokkie | Relaxed and chill | **Chilled.** Rests sooner, heals faster | A loaf starts after 2 s, and gives a heart every 3 s | 1 s, and every 2 s |
| Pikachu | Cute and friendly, with soft ears | **Too cute.** Vegetables near him slow down to gaze | No slowing | A fifth slower within 6 m |
| Radish | Sure that she is the largest animal alive | **Show-off.** Higher jumps, bigger twists | A twist reaches 3.5 m | About a fifth higher, and 4.5 m, with a harder fling |

- These are starting numbers. They go in each bunny's own file, so they can be tuned without code.
- Digging costs a thump, so Tuzi also gets to dig more often.
- Pikachu slows walking and rolling. A vegetable that has begun its charge has made up its mind, and bosses are too cross to notice. Nobody can see him in a tunnel.
- A few small hearts float up from Pikachu while somebody is gazing. Without them, players would not know that it was working.

## On the title screen

The ability goes under the name, and changes with the arrows.

```
            Tuzi: Look out!
      Bigger thumps, ready sooner

      [<]        (bunny)        [>]

    [ Play ]   [ Quick Hop ]   [ Burrow ]
```

## Rules

- **The same family seed still gives the same map and the same cards**, whichever bunny is playing. How the run goes can differ.
- That changes the pass test of G15 in the [PRD](../prd/Radish_Rampage_PRD.md). "The same seed plays the same for every bunny" becomes "the same seed gives the same map and cards for every bunny".
- Every bunny is free and there from the start, as now. No ability is sold or unlocked.
- The best score still counts every bunny alike.
- A run that is waiting on the title screen carries on with whichever bunny is picked, and that bunny's ability. Help and tunnels already work this way, so saved runs do not change.

## Not in this step

- The sister who hops along with Tuzi or Tokkie. That comes next.
- Levels or upgrades for abilities, and new sounds.

## What would make it a failure

- One bunny is plainly the best, so nobody picks the others.
- A player cannot tell what their bunny does.
- An ability breaks a promise the game already keeps, such as every run ending.

## Approaches

| Approach | For | Against |
| --- | --- | --- |
| **One ability each, now** (chosen) | Mostly numbers the game already has. Players get it soon | The sisters are not together yet |
| Abilities and the sister together | Truest to Tuzi and Tokkie | Much more work, because she has to follow over hills, jumps and tunnels. Players wait longer |
| A different first weapon each | Common in games like this | It changes the cards, so a family seed would no longer match |

## How we will know it works

1. A test for each ability, written before the ability.
2. The same seed gives the same map and cards with all four bunnies.
3. Every run still ends before 15:00, and standing still still loses, with every bunny. Tokkie and Pikachu are the ones to watch, because both help a bunny who stays put.
4. The bot plays the same 24 gardens with each bunny. If one beats the boss in over 5 more gardens than another, the numbers change. The bot has to learn to rest and to twist first, or it would not use what Tokkie and Radish are good at.
5. The words fit on the Galaxy S9+, and the game is no slower on it.
6. Somebody who has not been told can say what their bunny is good at. That one needs people.

## Left to the builder

The names of things in the code, how the hearts are drawn, and exactly where the words sit.
