# Playing together

**State:** asked for on 26 December 2026, after v1.0.0. Playing on one Wi-Fi network and [over the internet](#over-the-internet) are both built and tested on a Mac. On 31 December 2026 two real phones also played together on one Wi-Fi network, [by themselves](#on-two-real-phones). On 1 January 2027 they did so through the relay as well, but all in one home. Two people have not played together yet, and nothing has gone over the real internet: see [what is left](#what-is-left). The [PRD](../prd/Radish_Rampage_PRD.md) leaves multiplayer out of version 1, so none of this is in v1.0.0. It is in version 1.1.0.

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

One phone, the host, plays the real run. The others send what their thumbs are doing, and get back what the garden looks like about 20 times a second, or 10 over the internet.

Between two of those words a friend's phone plays on by itself. Words on a home network do not arrive evenly, so three things keep the picture steady:

- Whatever moves is moved on by how late the word was, so nothing is thrown back when one is slow.
- A vegetable that turns out to be somewhere else is still drawn where it was, and slips over in about a fifth of a second.
- The other bunnies are pulled along behind what they really did, as if by a soft spring.

Bunnies can run through each other, as pushing would let one shove another into the crowd. It is hardly ever seen: on each phone a friend who comes nearer than a metre is drawn going round, at the speed at which the two pass, and whoever comes up out of a tunnel in the same place glides aside. A bunny who has flopped stays where she lies, so whoever stands right on top of her to help is still seen inside her. The rules never hear of it, so each phone may show her on another side.

| | Good | Bad |
| --- | --- | --- |
| **One phone decides** (chosen) | One set of rules, and the phones can never disagree | Everybody's bunny would move a moment late, so each phone also moves its own at once and is put right when the host answers |
| Every phone plays the same steps | Very little to send | Steps are as long as a frame, and the crowd is worked out on several threads, so two phones soon disagree |
| Each phone decides about its own bunny | Moves at once | Two sets of rules to keep the same |

The rules do not know about the network. `Run` holds a list of players, and a test can play one with several bots and no phone at all.

**What a friend's phone does by itself.** It moves its own bunny at once and lets everything else carry on the way it was going. Each answer from the host puts it all right: the biggest is about 8 KB.

**Waiting.** Nobody plays on while somebody picks a card, pauses, answers the door or has not been heard for 2 seconds. Everybody sees who they are waiting for, and the host can go on without them. After a minute without a word, a phone is out. A phone that is put away says so in the same moment, because it does nothing any more afterwards. At the start nobody sets off before the host's first word about the garden, because the host lays out its own only after it has told the others to start. Without these two rules a friend's phone played on alone for up to 2 seconds, and then jumped back. Nobody is told about a wait at the start unless it takes longer than 3 seconds.

**When a link breaks.** Recent Android phones close every link of a game that has been put away for a few seconds, for instance to read a message. So a broken link is not a goodbye. The friend's phone calls the host again by itself, for up to a minute, and has its place in the run back when it gets through. In the lobby it just comes in again. Leaving on purpose says goodbye, so nobody waits then.

**Whose things.** A shared run is played by the host's rules: its map, its tunnel settings, its sliders, and the weapons and charms that the host has unlocked. Everybody is paid the same Clover.

## Over the internet

Two phones in two homes cannot call each other: routers and phone companies let nobody in from outside. So both call a small helper on the internet, the **relay**, which joins the two calls and passes the bytes on.

| | Good | Bad |
| --- | --- | --- |
| **A relay of our own** (chosen) | One small program, [`relay/relay.go`](../../relay/relay.go). No account, no name and nothing kept | The family has to run it somewhere |
| A ready-made service, such as Unity's | Nothing to run | It signs every player in with another company, which the game promises not to do |
| Straight from phone to phone | Fast, and nothing in between | Often blocked, needs a helper to begin with, and shows each home's address to the other |

How a friend gets in:

1. The host's phone calls the relay and asks for a room. It keeps that line open.
2. A friend's phone calls and asks for the same room. The relay tells the host that somebody knocks.
3. The host's phone calls once more, for this friend. The relay joins the two lines, and from then on it only passes bytes on.

From there on everything is as on one Wi-Fi network, with the same messages, waiting and coming back. When the host's game has been put away for a while, the relay keeps the room for it for 90 seconds.

**Half as many words.** A full garden is up to 9 KB each time it is told. Over the internet the host tells it 10 times a second and not 20, because somebody may pay for it by the megabyte or have a thin line. Until the gate opens, a run comes to about 20 MB with one friend, and about 30 MB for each of three. A host with three friends sends up to 2.3 Mbit/s when the garden is full, which not every home line can. Packing the words more tightly was tried, and would save only another quarter.

**A thin line.** Words that cannot get through would pile up on the way, each later than the last. So a friend's phone says when it has heard one, and the host never has more than 0.4 seconds of them on the way. On a line that carries a third of what the game wants, a word then arrives about a second late. Without that rule it was five after a quarter of a minute, and growing.

**The relay is not trusted.** Without guessing the words it cannot read what it passes on, change it or come into a garden, because [the lock](#the-lock) is between the phones. Whoever runs it has [a few more guesses](#how-many-guesses) than a stranger. It does see the internet address of each home and when somebody plays, as anything on the internet does. It writes none of that down.

**Strangers.** At home the relay is started with `-local`, and hangs up on everybody who does not call from the home or from a private network such as Tailscale. Without that it is open to the whole internet, so it limits how many rooms and lines one home may have, how often it may knock, how much it may pass on and how long a silent line stays.

**A grown-up decides.** Playing over the internet is off until somebody switches it on under *Friends far away*, behind the sum on the page *For grown-ups*. That page says where the game then goes and what can be seen there. A phone on which it is off neither opens a garden to the internet nor calls anybody there, and a child who taps six words is told to ask a grown-up. A build that has not been given a relay's address does not even mention it. The address comes from a file that is not in the repository, `relay.txt`, because the repository is public.

How to run the relay is on [its own page](../../relay/README.md).

## The game key

Words from the family seed's list, tapped on the same kind of screen: four on one Wi-Fi network, and six over the internet. The friend taps whatever is on the host's screen. The places for a fifth and a sixth word only appear when somebody taps a fifth. The four do two things:

- **They say which phone to call:** the last number of the host's address. Phones on one Wi-Fi network share the rest of it, so nothing has to be looked up and nobody else is asked.
- **They are a lock.** Each address has 625 different sets of words, and the host picks one by chance every time. A phone that does not know the words is not let in, and after ten wrong tries nobody else is.

The two together use up all 160,000 combinations of four words. Over the internet the first two words say which of the relay's 400 rooms it is. The other four are the lock, so there are 160,000 of those. As that is far more to guess from, the host puts up with a hundred wrong tries there. Ten would let one stranger lock every garden in no time.

## The lock

The words are too few to be a password. Whoever listened in could try all of them at home in a second. So the two phones first work out a long secret together, in such a way that it only comes out the same if both know the same words. This is called a password-authenticated key exchange. All that is sent looks like chance to anybody else, now and later, and a stranger learns from one call only whether one guess was right.

- **The sum** is the one that is known as SPEKE or CPace: a number made from the words, raised to a secret power, in the 2048-bit group of RFC 3526.
- **After that** every message is scrambled with AES and sealed with HMAC-SHA256. Each direction has its own keys, and the seal counts the messages, so none can be changed, left out or sent twice.
- **The friend proves it first.** Until her first sealed message has been opened, the host sends her its own number and "no", and nothing else.
- **A "no" gives nothing away.** Somebody who cannot come in anyway, because the others are playing or the garden is full, hears the same whether her words were right or wrong, or her message was crooked.

It is used at home as well, so nobody on the same Wi-Fi network can listen in without guessing the words.

### How many guesses

| Who | At home, 625 locks | Over the internet, 160,000 locks |
| --- | --- | --- |
| A stranger who knocks | 10 tries, so once in about 60 gardens | 100 tries, so once in 1,600 gardens |
| Somebody on the way, who can answer in the host's place: whoever runs the relay, or a clever neighbour on the Wi-Fi | Up to 10 more each time a friend taps *Join* | The same |

The second row is there because the friend proves first. Whoever answers her learns whether one guess was right. Her phone calls again by itself when a link breaks, so it counts how often nobody proved anything in return, and gives up after ten. Then somebody has to tap *Join* again. An impostor who guessed right would be between the two phones and could read and change everything.

The game puts this lock together itself, from parts that Unity's own libraries have. No expert has looked at it. A review found two ways to guess without a limit, a crooked message during a run and a friend's phone that never stopped calling. Both are closed, and [tests](../../Assets/RadishRampage/Tests/EditMode/PartyTests.cs) try them. The lock is good enough to keep strangers out of a garden with bunnies, and it would not be for anything that matters more.

## What a phone believes

Another phone may be broken, or somebody may have tampered with the game on it. So the host gives a friend only as many seconds of walking as have gone by, and a friend's phone turns away numbers that cannot be. Anything that makes no sense ends the link, not the game.

One thing is left as it is: a host that has been tampered with could give its friends a few Clover too many for each run. Clover is only on that friend's own phone, is never sold and is compared with nobody's.

A stranger can still be a nuisance: use up the wrong tries, so that the host has to open the garden again, stand in the door and say nothing, so that friends have to wait, or keep the relay busy. At home that takes somebody on the same network. The host takes calls from any address of the kind that homes give out, and some phone companies give out the same kind. One who did guess the words would take a place in the garden, which the host sees in the lobby before the run starts. They would find bunnies, hats and carrots, and no names.

## What has been tested

- Whole runs with bots, over a pretend network that takes a fifth of a second there and back: both phones end with the same splats, clock and Clover.
- Two copies on one Mac with a pretend busy Wi-Fi between them, which holds every word up by 6 to 200 ms: the crowd changes its speed from one picture to the next by at most 0.5 m/s in 95 of 100 cases on the friend's screen, against 0.4 on the host's. Before the three things above it was 5.1, and it showed as a constant twitch.
- Two copies of the game on one Mac, each with all its screens, for 75 seconds at 60 frames a second. A bunny was mostly 8 to 23 cm from where the other copy showed her, and never much more than a metre.
- A pretend Android phone against a Mac, each as the host and as the friend. That is how the closing of links came to light.
- Whole games through the real relay, on one Mac: with both screens, with every line breaking at once in the middle of a run, with rooms that are taken, with strangers at the door, and with something else listening at the relay's address.
- The pretend Android phone against a Mac through the relay, over that pretend internet, each as the host and as the friend: switched on behind the sum, joined by six words, turned away for a wrong one. The game was put away for 18 seconds in the middle of a run and carried on. The relay was switched off for six seconds and forgot everything, and two seconds after it was back, both played on. The sums of the lock take that phone 43 ms, and the Mac 6 ms. The relay was an earlier version in Python then. With the one in Go this was done again, both ways round: at most three seconds after the relay was back, both played on. With the phone as the host, that is also how the friend's jumps came to light: 1 second at the start, and 1.9 seconds when the host's phone was put away. Now it is at most 0.4 seconds, in two starts and five times that the phone was put away in the middle of play. That is about as long as this pretend internet holds a word up.
- The same two copies with a pretend internet in between, which holds every word up by 45 to 100 ms and now and then by 300: at 10 words a second the crowd moves as evenly as at 20. The number from above is 0.7 m/s for both.
- The relay by itself, with everything watched for two things touching the same number at once: a stranger who walks past all the rooms, changes between thousands of addresses, says nothing, or sends rubbish, and forty gardens with friends coming and going.
- The same tests on Windows, macOS and Linux, on GitHub's computers, every time the relay changes.
- Ten full gardens with four players each, through one relay on this Mac: it needs 1% of one processor core and 9 MB of memory, and holds a word up by 0.3 ms.
- Version 1.1.0 installed over 1.0.0 on the pretend phone: the chosen bunny and the Clover are still there, and a run left half finished in the old version carries on in the new one.
- Playing alone is as it was in v1.0.0. All 12 whole runs that were compared take the same number of steps and end with the same splats, clock and save. In the first run after a fresh start, the crowd's exact places can differ in the last digits, and they do in v1.0.0 as well.

### On two real phones

A Galaxy S9+ and a Galaxy S21 Ultra on one Wi-Fi network, on 31 December 2026. They ran a test version of 1.1.0 that plays by itself, keeps its own saves and writes down what it sees. The code for playing together is the real one, except that a run may last as long as the test likes.

- **Joining:** the friend was in after 0.2 to 0.7 seconds, every time out of 22.
- **Speed:** with up to 300 enemies and the camera right out, the S9+ as the host made 59.5 to 60 frames a second and the S21 Ultra 60. That was with one friend, not three.
- **A longer game:** seven minutes of one run, without an error or a lost link. Both phones made 60 frames a second and ended 6 splats apart, which is what falls between two words. Heat and memory were not measured.
- **Put away:** each phone was put away for 6 seconds in the middle of play, once only. The other one waited, and both went on from the very moment at which they had stopped.
- **Late words:** the S9+ was on the slower kind of Wi-Fi, 2.4 GHz, and held up more than a quarter of what was sent to it, mostly by 0.1 to 0.2 seconds. The S21 Ultra held up nothing. So the friend's game is put back now and then, by 0.2 seconds as a rule and 0.5 at most. The bunnies do not show it: over the seven minutes they changed their speed from one picture to the next by at most about 1.1 m/s in 95 of 100 cases, on both phones alike. The crowd was only measured on the Mac.
- **Keeping the Wi-Fi awake made no difference.** Android lets a game ask for that in two ways. On 1 January 2027 the S9+ played twelve short games with the Mac, four with each of them and four without, in turn, and ten seconds of each were measured. Each time one word in twenty came after a gap of about a quarter of a second, whichever it was, and single gaps of about a second came with and without. So the game does not ask.

The real 1.1.0 has played one short run between the S9+ and a Galaxy S25 Ultra on the same day, joined by tapping the four words. That join took more than 2.5 seconds. The first call probably got no answer, and the game [calls again sooner](#calling-again-sooner) now.

### On a Mac and two real phones

On 1 January 2027 a test copy of [the Mac version](mac.md) played with the Galaxy S9+ and the S21 Ultra on the home network, three bunnies in one garden. All three played by themselves, with the same rules and messages as version 1.1.0 and with saves of their own. The Mac's copy had no window, and the key was agreed beforehand, so nobody tapped any words.

- **Both ways round:** the Mac opened the garden for the two phones, and the S21 Ultra opened it for the S9+ and the Mac.
- **Joining:** 30 of 30, each in 0.12 to 0.38 seconds. The two phones joined the Mac ten times each, and the Mac joined the S21 Ultra ten times.
- **Speed:** with up to 300 enemies, the Mac as the host and the camera right out, both phones made 60 frames a second. In its first half minute after the game was installed, the S9+ made 57 to 58.
- **Closing the Mac's game in the middle:** when it was a friend, the others waited for about 0.1 seconds. When it was the host, both phones were told within half a second.
- **Late words:** the S9+ gets them as late from a Mac as from a phone. One in twenty came after a gap of more than a quarter of a second, and the longest gap was 0.9 seconds.

### On real phones through the relay

On 1 January 2027 the S9+ and the S21 Ultra played through [the relay](../../relay/README.md), which ran on a Mac in the same home and was started with `-local`. They played by themselves, as above, and were told at the start where the relay was. So nobody switched on *Friends far away* or tapped six words, and no real internet was in between.

- **Everything went through the relay:** the Mac had two lines open for each friend and one for the garden, and none from game to game.
- **Joining:** 29 of 29, each in 0.15 to 0.5 seconds: the S21 Ultra and the S9+ into the Mac's garden, and the Mac into the S21 Ultra's.
- **The relay switched off for six seconds** in the middle of a game: both phones waited, called again by themselves, and played on less than a second after it was back.
- **Put away:** the friend's phone for 9 seconds, then the host's for 18. The other one waited each time, and both went on from the moment at which they had stopped. When the host came back, one bunny jumped 3 metres on the friend's screen, once. Most likely her last few steps before the break were lost with the line, but nobody has looked further.
- **Four players:** the S9+ as the host, with the S21 Ultra and two games on the Mac as friends, a full garden and the camera right out. With up to 300 enemies the S9+ made 59.6 to 60 frames a second, and it was the same without the relay. Each game lasted about half a minute, so this says nothing about heat.
- **A slow moment:** in the first game after it was installed, the S9+ fell to 53 and 56 frames a second for twenty seconds. It did not do so again that day.

### Calling again sooner

A call to an address that did not answer used to hold everything up: the game waited 2 seconds for it and another 0.4 before it called again. That showed on 1 January 2027, when the Mac called the S9+ 0.7 seconds before its garden was open. The Mac is on two networks at home, so it calls an address on each. The S9+ said no at once, the other address said nothing, and the Mac was in 2.1 seconds after the garden had opened, and so was a second game on it.

Since that evening `PatientCall` calls an address that said no again after 0.4 seconds, whatever the others do. An address that says nothing gets one more call beside the first, in case the first was lost on the way. It never gets a third, because a phone that wakes up gets them all at once.

- **The Mac and the S9+ again:** six times the Mac called 0.1 to 1.5 seconds too early. It was in 0.2 to 0.9 seconds after the garden had opened.
- **Joining in general:** 67 of 67, in every direction between the Mac and each phone, at home and through the relay, each in 0.1 to 1.2 seconds. Nine took more than half a second, all with the S9+. Most of them waited where no new call is made, and the S21 Ultra joined at the same moments in less than a quarter of a second, so it is the S9+ or its Wi-Fi and not this change.
- **The second call to an address that says nothing** is only known to be made, from a test on the Mac. A phone at home usually calls one address, and every host answered these phones in time, so none of this has been needed on a real phone yet. Nobody knows whether it would have helped the S25 Ultra.
- **Callers who hang up at once,** as the spare call does, keep nobody out and do not count as wrong guesses.

The messages are the same, so a phone with the 1.1.0 of 31 December 2026 can still play with the newer one. It only calls as slowly as before.

## What it changes about the promises

- **Android's internet permission.** v1.0.0 refuses it, so [the phone itself stops the game from sending anything](milestone-5.md#nothing-leaves-the-phone). Android wants that permission even for two phones on one Wi-Fi network. The family said yes to it on 27 December 2026, so version 1.1.0 is built with `PhoneBuild.AndroidTogether`, which asks for it. Android gives it when the game is installed and asks nobody. `PhoneBuild.AndroidRun` still refuses it, and has no button for playing together.
- **An iPhone** asks its owner whether the game may look for other phones, and only the phone that joins has to ask. `PhoneBuild.IPhoneTogether` says why. It builds, but it has never been on an iPhone.
- **The game only talks to addresses that homes give out,** and to the relay if a grown-up has switched that on. It does so only after somebody has tapped *Open my garden*, *Open it far and wide* or *Join*.
- **Everything else stays:** no accounts, names, chat, ads or collected data, and the game still plays with no network at all.
- **The PRD** used to allow a connection to the store and nothing else. Since 27 December 2026 it also allows phones to play together, at home or through the relay, and so does its release check.

## What is left

- [x] The family's yes or no to the internet permission: yes, on 27 December 2026.
- [ ] Version 1.1.0 on the family's phones. The Galaxy S9+ and S21 Ultra have the one of 1 January 2027, which [calls again sooner](#calling-again-sooner). The S25 Ultra has the one of the day before, and the Note 8 has none.
- [x] Two real phones on one Wi-Fi network, [playing by themselves](#on-two-real-phones).
- [ ] The same with a person on each.
- [x] [Calling again sooner](#calling-again-sooner), when the first call hears no or nothing.
- [ ] Whether the S25 Ultra and the S9+ find each other faster now. Nobody knows for certain what held them up.
- [x] Whether it helps the S9+ to be asked to keep its Wi-Fi awake: [it made no difference](#on-two-real-phones).
- [x] The speed on the Galaxy S9+ as the host with three friends, which is the most work a phone can get: [60 frames a second](#on-real-phones-through-the-relay), for half a minute at a time.
- [ ] The same for a whole run, and with four phones.
- [ ] Do children find the words, the waiting and the helping up by themselves?
- [ ] An iPhone on either side.
- [x] [The family's Mac](mac.md) and [two real phones](#on-a-mac-and-two-real-phones), playing by themselves.
- [ ] The same with a person at each, who taps the words.
- [ ] **The relay on a computer at home,** with the phones in [one private network](../../relay/README.md#friends-in-another-home) with it. The family chose that on 27 December 2026. Its name goes into `relay.txt`. Real phones [have played through a relay](#on-real-phones-through-the-relay) at home, but not through a private network, and nobody has tapped the switch and the six words on one.
- [ ] Two phones in two homes, one of them on mobile data. Real lines have delays, gaps and routers that no pretend one has.
- [ ] Somebody who knows about such things to look at [the lock](#the-lock).
- [ ] When the game goes to the stores: Apple asks about scrambling like this, and both stores ask what leaves the phone.
