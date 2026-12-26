# The relay

Two phones in two homes cannot call each other, so both call this small program and it joins the two calls. It cannot read or change what it passes on. How that works, and why there is a relay at all, is in [Playing together](../docs/design/playing-together.md#over-the-internet).

Nobody runs one yet. Without one the game only plays with friends on the same Wi-Fi, and does not mention the internet.

## Run it

It needs a computer that is always on and that the internet can reach. The relay is a single file that needs nothing else there. [Go](https://go.dev) 1.24 or newer makes it, on any computer:

    cd relay
    go build
    ./relay

For another kind of computer, say which: `GOOS=linux GOARCH=arm64 go build` makes the file for a small Linux computer such as a Raspberry Pi, and `GOARCH=amd64` for most others.

It listens on TCP port 47626, on every address the computer has. Another port, or only one address, goes behind it: `./relay 9000 192.0.2.7`. The port has to be open in the firewall. Give the relay a user of its own that may do nothing else.

Many strangers together could still send a lot through it. So choose a computer that gets slow or stops when its traffic is used up, not one that then costs more.

A small rented computer is better than one at home: the relay's address is in every copy of the game, and at home that would be the family's own. That does not matter when all phones are in one private network, such as Tailscale: then nobody else can reach the relay, and its address says nothing about the home. Nobody has tried that yet.

It says one line when it starts, and nothing after that. It writes nothing down about who calls. Whoever rents out the computer may keep their own notes about its traffic.

When it stops, every game that goes through it waits. Phones call again by themselves for up to a minute, so it can be restarted during a game.

## Tell the game

Put its name in a file called `relay.txt` in the top folder of the project, and a port behind a colon if it is not the usual one:

    relay.example.org

Give it a name, not a number like 192.0.2.7: some phone companies only have the new long addresses, and find their way to the old ones by name. The file is not in git, because this repository is public. Then make a build with *Build Run with friends* from the *Radish Rampage* menu, and switch on *Friends far away* on the page *For grown-ups*, on each phone.

## How much goes through it

For each friend about 10 KB a second at the start of a run, and up to 95 KB when the garden is full. The eight minutes until the gate opens come to about 20 MB for a single friend, and about 30 MB for each of three. That is once in and once out for the relay, and the host has to send it to every friend.

## Limits against strangers

Each home, which is each address, may have 32 lines and 4 gardens open, and knock at 20 doors at once and then at one more every 6 seconds. One line carries 300 KB a second. All lines of a home together may pass on 2 GB, and then 50 KB a second, which is about 4 GB a day. That is enough for a host with three friends to play for four hours without a break. After that it gets slow. Homes with a whole block of the new long addresses get up to four times as much of everything. Some phone companies put many homes behind one address, and those share all of this: a stranger among them can use it up for the others. Silent lines are closed after a minute, and a host who says a lot is answered at most 20 times a second. All of these are numbers in `usual`, near the top of `relay.go`.

## Test it

    go test -race

The game's own tests build this same program and play whole runs through it. They skip that where there is no Go.
