# A special ability for each bunny

**State:** approved on 24 December 2026, and built. It still needs people to try it (point 6 [below](#how-we-will-know-it-works)).

## Why

Players said that each bunny should have a special ability. Until then the choice changed only how the bunny looked. It should change how you play, and each ability should suit that bunny.

## The four abilities

All of them work on their own, or through a move every bunny already has. There is no new button.

| Bunny | What they are like | Ability | Without it | With the ability |
| --- | --- | --- | --- | --- |
| Tuzi | Bossy, loving, adventurous. Looks after her sister | **Look out!** Bigger thumps, ready sooner | Reaches 8 m, ready after 25 splats | 10 m, and 19 splats |
| Tokkie | Relaxed and chill | **Chilled.** Rests sooner, heals faster | A loaf starts after 2 s, and gives a heart every 3 s | 1 s, and every 2 s |
| Pikachu | Cute and friendly, with soft ears | **Too cute.** Vegetables near him slow down to gaze | No slowing | A fifth slower within 6 m |
| Radish | Sure that she is the largest animal alive | **Show-off.** Higher jumps, bigger twists | A twist reaches 3.5 m | About a third higher, and 5 m, with a harder fling |

- The numbers are in each bunny's own file in `Assets/RadishRampage/Content/Bunnies`, so they can be tuned without code. Radish's went up by half after [the bot had played her](#is-one-bunny-the-best).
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

- The sister who hops along with Tuzi or Tokkie. She is not in version 1 at all, and may come in a much later one, perhaps version 5.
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

## Is one bunny the best?

The bot played whole runs with each bunny, and with one that has no ability. It walked into the boss gate at 5 minutes. The table counts how many times it beat the boss, in the same 96 gardens each time.

| Bunny | A new player's things | Everything unlocked |
| --- | --- | --- |
| No ability | 59 | 66 |
| Radish, with her first numbers | 54 | 68 |
| Radish now | 60 | 72 |
| Tuzi | 58 | 70 |
| Tokkie | 76 | 78 |
| Pikachu | 75 | 74 |
| **Gap between the four bunnies now** | **18** | **8** |

- **Played again once the vegetables [dug their heels in](milestone-4.md#powered-up-and-standing-still).** In the same 96 gardens, with a new player's things: Radish 55, Tuzi 66, Tokkie 74 and Pikachu 69, a gap of 19. With everything unlocked: 70, 70, 74 and 72, a gap of 4. No gap is over 20, so no numbers were changed. The table is from before that rule.
- **How this differs from the plan above.** The first go, with 24 gardens, broke the rule: Tokkie beat the boss in 16 and Pikachu in 9. But the bunny with no ability beat it in 15, more than three bunnies whose numbers are only ever better. That is luck, so 24 gardens are too few. The bot also stood up too soon to loaf, so Tokkie had not been tested. The builder chose to go on to 96 gardens with a bot that stays down, and to keep the rule in proportion: a gap over 20 changes the numbers.
- **The rule then changed Radish.** The gap was 22 with a new player's things, so she got half as much again. She went from 54 to 60, which is no more than luck could do, so this does not show that the change helped.
- **For the bot there are two groups.** With a new player's things, Tokkie and Pikachu are well ahead. Radish and Tuzi do about as well as a bunny with no ability.
- **The bot is a poor judge of Radish and Tuzi.** With a new player's things it thumped and twisted less often as them than as the bunny with no ability, and it never digs, which Tuzi can do more often. People choose their moment. So the next change to these numbers should come from watching people play, not from the bot.
- **Every run still ends.** Nobody lasted more than about 250 seconds into the Stampede with the strongest things.
- **Standing still still loses.** In three gardens with no help, Pikachu stood for 51 seconds at most, and the others for 37. With all the help turned on, Tokkie stood for 293 seconds in one garden of the three, where Radish lasted 75. Before the vegetables [dug their heels in](milestone-4.md#powered-up-and-standing-still), Tokkie and Pikachu could each stand for about 10 minutes.

To play it all again after changing a number, run the test `BunnyBalance` by name. It takes about a quarter of an hour in six copies of the project at once, and it never runs with the other tests.

## On the Galaxy S9+

The words fit, and Pikachu's hearts are pink because red ones are health. The game before the abilities and the game with them took turns, for three runs of 88 seconds each, both as Pikachu.

| | Frames a second, run by run | Average |
| --- | --- | --- |
| Before | 57.9, 57.1, 59.8 | 58.3 |
| With abilities | 59.9, 59.9, 59.9 | 59.9 |

So the abilities do not slow the game down. They probably do not speed it up either: this phone has [slow spells](look.md) that come and go by themselves.

## Left to the builder

The names of things in the code, how the hearts are drawn, and exactly where the words sit.
