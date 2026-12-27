# The relay

Two phones in two homes cannot call each other, so both call this small program and it joins the two calls. It cannot read or change what it passes on. How that works, and why there is a relay at all, is in [Playing together](../docs/design/playing-together.md#over-the-internet).

Without one the game only plays with friends on the same Wi-Fi, and does not mention the internet.

## Run it

Any computer at home will do, with macOS, Windows or Linux. It only has to be on while somebody plays.

The relay is a single file that needs nothing else. [Go](https://go.dev) 1.24 or newer makes it:

    cd relay
    go build
    ./relay -local

On Windows the last line is `.\relay -local`. To make the file for another computer, say which: `GOOS=windows GOARCH=amd64 go build`, or `GOOS=linux`, and `GOARCH=arm64` for a Raspberry Pi.

It says that it is listening and who may call, and nothing after that. It writes nothing down about who calls. Close its window, or press Ctrl-C, to stop it. Every game that goes through it then waits. Phones call again by themselves for up to a minute, so it can be restarted during a game.

- **The computer has to stay awake.** On a Mac, `caffeinate -i ./relay -local` sees to that while the lid is open. On Windows and Linux it is in the power settings.
- **A file from another computer** is not trusted at first. On a Mac, try to open it once, and then choose *Open Anyway* in *System Settings*, [*Privacy & Security*](https://support.apple.com/en-gb/102445). Windows may say that it has protected the computer: *More info*, *Run anyway*. The file that `go build` makes on the same computer does not have this.
- **The firewall may ask** whether the relay may take calls. Say yes, for private networks. On Windows only an administrator's yes counts. After a no, it [does not ask again](https://learn.microsoft.com/en-us/windows/security/operating-system-security/network-security/windows-firewall/rules) until the rules that this made are deleted.

## Settings

| Behind the command | In `.env` | |
| --- | --- | --- |
| `-port 9000` | `RELAY_PORT=9000` | Listen on another port than 47626 |
| `-ip 192.0.2.7` | `RELAY_IP=192.0.2.7` | Listen on this address of the computer only, and not on all of them. The relay does not start while the computer does not have it, for example because Tailscale is off |
| `-local` | `RELAY_LOCAL=true` | Take calls from the local network only, or from a private one such as Tailscale. It hangs up on everybody else |

`./relay -h` shows two more, which the tests use to slow it down.

The file `.env` has to be beside the program, so copy [`.env.example`](.env.example) to there. With it a double click is enough to start the relay. Some computers hide files that begin with a dot, and Notepad likes to call it `.env.txt`. The relay says which file it has read. A mistake in it stops the relay, and it says which line is wrong. If its window closes at once, start it from a terminal to read that. What is behind the command counts before the environment, and that before the file.

For `-local` an address counts as local if nobody on the internet can have it: `10.*`, `172.16.*` to `172.31.*`, `192.168.*`, `169.254.*`, `100.64.*` to `100.127.*`, and `fc00::/7` and `fe80::/10` of the long ones. Behind something that hides who is calling, as some containers do, everybody looks local.

## Friends in another home

A private network such as [Tailscale](https://tailscale.com) lets phones reach the computer at home from anywhere, and nobody else. No port has to be opened in the router. Nobody has tried this with real phones yet.

1. Put Tailscale on the computer and on each phone, all in the same network.
2. Give the computer a name in Tailscale's admin console: *Machines*, the menu beside it, *Edit machine name*. Untick *Auto-generate from OS hostname*, and call it `relay` for example. Its whole name is then like `relay.yak-bebop.ts.net`, and that is what [the game has to be told](#tell-the-game). If another computer takes over one day, give it the same name, and the game finds it there.
3. In the same menu, *Disable key expiry* for the computer and the phones. Otherwise each drops out after 180 days until somebody signs in again.
4. Start the relay with `-local`, and switch Tailscale on on the phones that play. On Android, *App split tunneling* in Tailscale can take in the game only, so that all other apps stay as they are.

Everything in such a network can reach everything else to begin with. If the children should only reach the relay, their phones need a login of their own in Tailscale. Then put this in *Access controls*, in place of the rule that lets everybody do everything. `100.64.0.9` stands for the computer's address in Tailscale, and has to be changed if another computer takes over:

    "grants": [
        {"src": ["parent@example.com"], "dst": ["*"], "ip": ["*"]},
        {"src": ["child@example.com"], "dst": ["100.64.0.9"], "ip": ["tcp:47626"]}
    ],
    "tests": [
        {"src": "child@example.com", "accept": ["100.64.0.9:47626"], "deny": ["100.64.0.9:22"]}
    ]

The old rule really has to go, because [rules only ever add to each other](https://tailscale.com/docs/reference/syntax/grants). This is put together from Tailscale's pages, and nobody has tried it either. The `tests` are there so that Tailscale itself checks it.

## Tell the game

Put the computer's name in a file called `relay.txt` in the top folder of the project, and a port behind a colon if it is not the usual one:

    relay.yak-bebop.ts.net

The file is not in git, because this repository is public. Then make a build with *Build Run with friends* from the *Radish Rampage* menu, and switch on *Friends far away* on the page *For grown-ups*, on each phone. That page shows the name, so keep the build in the family.

## When it does not work

| The game says | Look at |
| --- | --- |
| The gate to the internet will not open | Is the relay running, is the computer awake, and is Tailscale on, there and on this phone? Did a firewall say no? |
| Nobody answered | Is Tailscale on on this phone as well? Are the words right, and is the friend's garden still open? |
| Nothing about friends far away | This build has not been told where the relay is |

## How much goes through it

For each friend about 10 KB a second at the start of a run, and up to 95 KB when the garden is full. The eight minutes until the gate opens come to about 20 MB for a single friend, and about 30 MB for each of three. That is once in and once out for the relay, and the host has to send it to every friend.

## For the whole internet

Without `-local` the relay takes calls from anywhere. Then a small rented computer is better than one at home, because the relay's address is in every copy of the game. Choose one that gets slow or stops when its traffic is used up, not one that then costs more. Give the relay a user of its own there that may do nothing else. Give the game a name and not a number like 192.0.2.7: some phone companies only have the new long addresses, and find their way to the old ones by name.

Each home, which is each address, may have 32 lines and 4 gardens open, and knock at 20 doors at once and then at one more every 6 seconds. One line carries 300 KB a second. All lines of a home together may pass on 2 GB, and then 50 KB a second, which is about 4 GB a day. That is enough for a host with three friends to play for four hours without a break. After that it gets slow. Homes with a whole block of the new long addresses get up to four times as much of everything. Some phone companies put many homes behind one address, and those share all of this: a stranger among them can use it up for the others. Silent lines are closed after a minute, and a host who says a lot is answered at most 20 times a second. All of these are numbers in `usual`, near the top of `relay.go`.

## Test it

    go test -race

GitHub does the same on macOS, Windows and Linux whenever something here changes. The game's own tests build this same program and play whole runs through it. They skip that where there is no Go.
