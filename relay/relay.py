#!/usr/bin/env python3
"""The relay of Radish Rampage: it brings phones in different homes together. It needs Python 3.9 or later, and nothing else.

    python3 relay.py [port] [address of this computer]

Phones cannot call each other over the internet, so both call here. Every call begins with one line:

    RADISH 1 OPEN room token     The host asks for a room, and keeps this line open. OK, or TAKEN when it is somebody
                                 else's. Whenever it says something, it hears an empty line back. When a friend comes, it
                                 hears KNOCK and a number. With the same token it gets its room again when its line breaks.
    RADISH 1 JOIN room           A friend wants to come in. OK, or NOBODY.
    RADISH 1 ANSWER number       The host calls once more for this friend. OK.

After OK the friend's line and the host's answer are one, and only bytes are passed on. The phones have scrambled them:
nobody can read them here, and there is no need to trust whoever runs this. It keeps nothing and writes nothing down.

See docs/design/playing-together.md.
"""
import asyncio
import collections
import ipaddress
import re
import secrets
import socket
import sys
import time

PORT = 47626
ROOMS = 400
TOKEN = re.compile("[0-9a-f]{32}")
CHUNK = 16 * 1024
FIRST_LINE = 100
# Little, so that a phone soon notices when the other one cannot keep up.
SOCKET_BUFFER = 64 * 1024
# How long the last words may take when one side has hung up.
LAST_WORDS = 5


def households(address):
    """Who somebody is, as far as the limits go, and how many times as much each of these may have. A phone may change
    between any number of the new long addresses, and some homes get 65,536 networks full of them."""
    address = ipaddress.ip_address(address.split("%")[0])
    address = getattr(address, "ipv4_mapped", None) or address
    if address.version == 4:
        return ((address, 1),)
    return tuple((ipaddress.ip_network((address, bits), strict=False), times) for bits, times in ((64, 1), (48, 4)))


class Room:
    def __init__(self, who, token):
        self.who, self.token = who, token
        # The host's line, or None when it has broken.
        self.line, self.left = None, 0


class Relay:
    def __init__(self, first=5, answer=10, silence=60, keep=90, lines=2000, lines_each=32, rooms_each=4, knocks=20, knock_every=6, speed=300_000, burst=3_000_000, share=2_000_000_000, refill=50_000):
        """Seconds: for the first line of a call, for a host to come to the door, without a word, and that a room is kept.
        Then how many lines and rooms there may be, how many knocks at once and how long until the next one, how many
        bytes a second on one line, and how many a home may pass on at once and then every second. A garden takes up to
        95,000 for each friend."""
        self.first, self.answer, self.silence, self.keep = first, answer, silence, keep
        self.most_lines, self.lines_each, self.rooms_each = lines, lines_each, rooms_each
        self.knocks, self.knock_every, self.speed, self.burst = knocks, knock_every, speed, burst
        self.share, self.refill = share, refill
        self.rooms = {}
        self.waiting = {}
        self.lines = collections.Counter()
        self.all_lines = 0
        self.knocked = {}
        self.passed = {}
        self.calls = set()
        self.loop = asyncio.get_running_loop()

    async def listen(self, port, address=""):
        """Returns the port, which matters when it was asked for 0. Without an address it listens on all of them."""
        if not address and socket.has_dualstack_ipv6():
            self.door = socket.create_server(("", port), family=socket.AF_INET6, dualstack_ipv6=True, backlog=100)
        else:
            self.door = socket.create_server((address, port), family=socket.AF_INET6 if ":" in address else socket.AF_INET, backlog=100)
        self.door.setblocking(False)
        for size in (socket.SO_RCVBUF, socket.SO_SNDBUF):
            self.door.setsockopt(socket.SOL_SOCKET, size, SOCKET_BUFFER)
        self.calls.add(asyncio.ensure_future(self.stand_at_the_door()))
        return self.door.getsockname()[1]

    async def close(self):
        for call in self.calls:
            call.cancel()
        await asyncio.wait(self.calls)
        self.door.close()

    async def stand_at_the_door(self):
        while True:
            try:
                line, address = await self.loop.sock_accept(self.door)
            except OSError:
                # Too many lines for this computer, or somebody who has hung up already.
                await asyncio.sleep(0.1)
                continue
            call = asyncio.ensure_future(self.call(line, address[0]))
            self.calls.add(call)
            call.add_done_callback(self.calls.discard)

    async def call(self, line, address):
        who = households(address)
        if not self.may_call(who):
            line.close()
            return
        self.count(who, 1)
        try:
            line.setblocking(False)
            line.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
            await self.hear(who, line)
        except (OSError, ValueError, asyncio.TimeoutError):
            # Somebody hung up, said nothing, or does not play this game.
            pass
        finally:
            line.close()
            self.count(who, -1)

    async def say(self, line, words):
        await asyncio.wait_for(self.loop.sock_sendall(line, words + b"\n"), self.first)

    async def first_line(self, line):
        said = b""
        while not said.endswith(b"\n"):
            some = await self.loop.sock_recv(line, FIRST_LINE)
            said += some
            if not some or len(said) > FIRST_LINE:
                raise ValueError
        return said.decode("ascii").split()

    async def hear(self, who, line):
        words = await asyncio.wait_for(self.first_line(line), self.first)
        if words[:2] != ["RADISH", "1"]:
            return
        if words[2:3] == ["OPEN"] and len(words) == 5 and TOKEN.fullmatch(words[4]):
            await self.open(who, number(words[3]), words[4], line)
        elif words[2:3] == ["JOIN"] and len(words) == 4:
            await self.join(who, number(words[3]), line)
        elif words[2:3] == ["ANSWER"] and len(words) == 4 and words[3] in self.waiting:
            await self.let_in(who, words[3], line)

    async def let_in(self, who, knock, line):
        answered, over = self.waiting.pop(knock)
        if not answered.done():
            answered.set_result((who, line))
            await over.wait()

    async def open(self, who, number, token, line):
        now = time.monotonic()
        self.rooms = {n: room for n, room in self.rooms.items() if room.line or now - room.left < self.keep}
        room = self.rooms.get(number)
        if room is None and self.may_have_a_room(who):
            room = self.rooms[number] = Room(who, token)
        if room is None or not secrets.compare_digest(room.token, token):
            await self.say(line, b"TAKEN")
            return
        if room.line:
            # Whoever listens there hears that nothing more comes, and closes it.
            hang_up(room.line)
        room.line = line
        try:
            await self.say(line, b"OK")
            while await asyncio.wait_for(self.loop.sock_recv(line, CHUNK), self.silence):
                await self.say(line, b"")
        finally:
            if room.line is line:
                room.line, room.left = None, time.monotonic()

    async def join(self, who, number, line):
        room = self.rooms.get(number)
        if room is None or room.line is None or not self.may_knock(who):
            await self.say(line, b"NOBODY")
            return
        knock, answered, over = secrets.token_hex(16), self.loop.create_future(), asyncio.Event()
        self.waiting[knock] = answered, over
        try:
            await self.say(room.line, b"KNOCK " + knock.encode())
            host = await asyncio.wait_for(answered, self.answer)
        except (OSError, asyncio.TimeoutError):
            # The host may have come at this very moment.
            over.set()
            await self.say(line, b"NOBODY")
            return
        finally:
            self.waiting.pop(knock, None)
        try:
            await self.connect((who, line), host)
        finally:
            over.set()

    async def connect(self, friend, host):
        both = []
        try:
            for _, line in (friend, host):
                await self.say(line, b"OK")
            both = [asyncio.ensure_future(self.pass_on(*one, other)) for one, (_, other) in ((friend, host), (host, friend))]
            await asyncio.wait(both, return_when=asyncio.FIRST_COMPLETED)
            await asyncio.wait(both, timeout=LAST_WORDS)
        finally:
            for way in both:
                way.cancel()
            if both:
                # Neither line may be closed while somebody still listens on it.
                await asyncio.wait(both)

    def may_call(self, who):
        return self.all_lines < self.most_lines and all(self.lines[one] < self.lines_each * times for one, times in who)

    def count(self, who, change):
        self.all_lines += change
        for one, _ in who:
            self.lines[one] += change
            if not self.lines[one]:
                del self.lines[one]

    def may_have_a_room(self, who):
        return all(sum(one in room.who for room in self.rooms.values()) < self.rooms_each * one[1] for one in who)

    def may_knock(self, who):
        """Every knock costs a host's phone some work, and a wrong one uses up its patience."""
        now = time.monotonic()
        # When each of them will have all of its knocks again.
        self.knocked = {one: free for one, free in self.knocked.items() if free > now}
        self.passed = {one: free for one, free in self.passed.items() if free > now}
        then = {one: max(self.knocked.get(one, now), now) + self.knock_every / times for one, times in who}
        if max(then.values()) > now + self.knocks * self.knock_every:
            return False
        self.knocked.update(then)
        return True

    def owes(self, who, amount):
        """How many seconds a home has to wait before it may pass on more than this. Whoever runs the relay may have to pay
        for what goes through it."""
        now = time.monotonic()
        # When each of them will have all of its share again.
        self.passed.update({one: max(self.passed.get(one, now), now) + amount / self.refill / times for one, times in who})
        return max(self.passed[one] for one, _ in who) - now - self.share / self.refill

    async def pass_on(self, who, line, other):
        began, passed = time.monotonic(), 0
        try:
            while True:
                some = await asyncio.wait_for(self.loop.sock_recv(line, CHUNK), self.silence)
                if not some:
                    break
                # Nothing more is taken from one side until the other has room for it.
                await asyncio.wait_for(self.loop.sock_sendall(other, some), self.silence)
                passed += len(some)
                early = (passed - self.burst) / self.speed - (time.monotonic() - began)
                await asyncio.sleep(max(early, self.owes(who, len(some)), 0))
        except (OSError, asyncio.TimeoutError):
            pass
        hang_up(other)


def hang_up(line):
    """What has been said still arrives."""
    try:
        line.shutdown(socket.SHUT_WR)
    except OSError:
        pass


def number(word):
    room = int(word)
    if not 0 <= room < ROOMS:
        raise ValueError(word)
    return room


async def main():
    relay = Relay()
    port, address = (sys.argv[1:] + [PORT, ""][len(sys.argv) - 1:])[:2]
    print("Listening on port", await relay.listen(int(port), address), flush=True)
    await asyncio.Event().wait()


if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass
