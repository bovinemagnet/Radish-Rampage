#!/usr/bin/env python3
"""python3 test_relay.py"""
import asyncio
import os
import socket
import subprocess
import sys
import time
import unittest

from relay import Relay, Room, households

TOKEN, OTHER = "a" * 32, "b" * 32


class Line:
    """One call to the relay."""

    def __init__(self, reader, writer):
        self.reader, self.writer = reader, writer

    async def say(self, text):
        self.writer.write(text.encode() + b"\n")
        await self.writer.drain()

    async def hear(self, seconds=2):
        """The next line that says something, or None when the relay has hung up."""
        while True:
            line = await asyncio.wait_for(self.reader.readline(), seconds)
            if not line:
                return None
            if line.strip():
                return line.decode().strip()


class RelayTest(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.lines = []
        await self.start()

    async def start(self, **limits):
        self.relay = Relay(**limits)
        self.port = await self.relay.listen(0, "127.0.0.1")
        self.addAsyncCleanup(self.relay.close)

    async def asyncTearDown(self):
        for line in self.lines:
            line.writer.close()

    async def call(self, text, protocol="RADISH 1 "):
        line = Line(*await asyncio.open_connection("127.0.0.1", self.port))
        self.lines.append(line)
        await line.say(protocol + text)
        return line

    async def open(self, room=7, token=TOKEN):
        host = await self.call(f"OPEN {room} {token}")
        self.assertEqual("OK", await host.hear())
        return host

    async def pair(self, host, room=7):
        friend = await self.call(f"JOIN {room}")
        what, knock = (await host.hear()).split()
        self.assertEqual("KNOCK", what)
        answer = await self.call(f"ANSWER {knock}")
        self.assertEqual(("OK", "OK"), (await answer.hear(), await friend.hear()))
        return answer, friend

    async def test_a_friend_and_the_host_are_joined(self):
        host = await self.open()
        answer, friend = await self.pair(host)
        friend.writer.write(b"\x00\xffhello\n\n")
        self.assertEqual(b"\x00\xffhello\n\n", await answer.reader.readexactly(9))
        answer.writer.write(bytes(range(256)) * 1000)
        self.assertEqual(bytes(range(256)) * 1000, await friend.reader.readexactly(256000))

        # Another one has a line of her own.
        answer2, friend2 = await self.pair(host)
        friend2.writer.write(b"me too")
        self.assertEqual(b"me too", await answer2.reader.readexactly(6))

    async def test_the_last_words_arrive(self):
        host = await self.open()
        for _ in range(20):
            answer, friend = await self.pair(host)
            friend.writer.write(b"not heard any more" * 100)
            answer.writer.write(b"x" * 100000 + b"goodbye")
            answer.writer.close()
            self.assertTrue((await asyncio.wait_for(friend.reader.read(-1), 3)).endswith(b"goodbye"))
            friend.writer.close()

    async def test_nobody_is_there(self):
        friend = await self.call("JOIN 7")
        self.assertEqual("NOBODY", await friend.hear())
        self.assertIsNone(await friend.hear())

    async def test_a_room_belongs_to_whoever_has_it(self):
        host = await self.open()
        self.assertEqual("TAKEN", await (await self.call(f"OPEN 7 {OTHER}")).hear())
        await self.open(8, OTHER)
        await self.pair(host)

        # Her line has broken, and the relay may not even know it yet.
        again = await self.open()
        self.assertIsNone(await host.hear())
        await self.pair(again)

    async def test_a_room_is_kept_for_a_while(self):
        await self.start(keep=0.5)
        host = await self.open()
        host.writer.close()
        await asyncio.sleep(0.1)
        self.assertEqual("NOBODY", await (await self.call("JOIN 7")).hear())
        self.assertEqual("TAKEN", await (await self.call(f"OPEN 7 {OTHER}")).hear())
        await self.pair(await self.open())

        self.lines[-3].writer.close()
        for line in self.lines:
            line.writer.close()
        await asyncio.sleep(0.8)
        await self.open(7, OTHER)

    async def test_a_host_that_does_not_come_to_the_door(self):
        await self.start(answer=0.3)
        await self.open()
        friend = await self.call("JOIN 7")
        self.assertEqual("NOBODY", await friend.hear())

    async def test_a_host_that_comes_as_the_friend_gives_up_is_let_go(self):
        """Its line counts against the limits, so it may not wait for a friend who has gone."""
        await self.start(answer=0.3)
        await self.open()
        friend = await self.call("JOIN 7")
        while not self.relay.waiting:
            await asyncio.sleep(0.01)
        phone, host = socket.socketpair()
        host.setblocking(False)
        answer = asyncio.ensure_future(self.relay.let_in(households("203.0.113.9"), next(iter(self.relay.waiting)), host))
        # Both happen before anybody gets to do anything about either.
        time.sleep(0.4)
        phone.close()
        friend.writer.close()
        await asyncio.wait_for(answer, 1)
        host.close()

    async def test_nobody_else_can_answer(self):
        host = await self.open()
        await self.call("JOIN 7")
        await host.hear()
        self.assertIsNone(await (await self.call("ANSWER " + "0" * 32)).hear())

    async def test_a_host_and_the_relay_hear_that_the_other_is_there(self):
        await self.start(silence=0.4)
        host = await self.open()
        for _ in range(8):
            await host.say("")
            self.assertEqual(b"\n", await asyncio.wait_for(host.reader.readline(), 1))
            await asyncio.sleep(0.1)
        began = time.monotonic()
        self.assertIsNone(await host.hear())
        self.assertLess(time.monotonic() - began, 1)
        self.assertEqual("NOBODY", await (await self.call("JOIN 7")).hear())

    async def test_a_silent_line_is_closed(self):
        await self.start(silence=0.3)
        host = await self.open()
        answer, friend = await self.pair(host)
        self.assertEqual(b"", await asyncio.wait_for(friend.reader.read(), 2))
        self.assertEqual(b"", await asyncio.wait_for(answer.reader.read(), 2))

    async def test_rubbish(self):
        await self.start(first=0.3)
        for text in ("OPEN", "OPEN 400 " + TOKEN, "OPEN -1 " + TOKEN, "OPEN x " + TOKEN, "OPEN 7 short", "JOIN", "JOIN 7 8", "JOIN 400", "ANSWER", "HELP", "", "x" * 100000):
            line = await self.call(text)
            try:
                self.assertIsNone(await line.hear(), text)
            except ConnectionError:
                pass
        self.assertIsNone(await (await self.call("OPEN 7 " + TOKEN, "RADISH 2 ")).hear())
        self.assertIsNone(await (await self.call(" / HTTP/1.1", "GET")).hear())
        quiet = Line(*await asyncio.open_connection("127.0.0.1", self.port))
        self.lines.append(quiet)
        self.assertIsNone(await quiet.hear())
        await self.open()

    async def test_one_address_has_only_so_many_rooms(self):
        await self.start(rooms_each=3)
        for room in range(3):
            await self.open(room, str(room) * 32)
        self.assertEqual("TAKEN", await (await self.call(f"OPEN 9 {TOKEN}")).hear())
        await self.open(1, "1" * 32)

    async def test_one_address_has_only_so_many_lines(self):
        await self.start(lines_each=4)
        for room in range(4):
            await self.open(room, str(room) * 32)
        more = await self.call("JOIN 1")
        try:
            self.assertIsNone(await more.hear())
        except ConnectionError:
            pass
        self.lines[0].writer.close()
        await asyncio.sleep(0.1)
        self.assertEqual("NOBODY", await (await self.call("JOIN 9")).hear())

    async def test_a_stranger_cannot_knock_at_every_door(self):
        await self.start(knocks=5, knock_every=0.4, answer=0.05, rooms_each=400, lines_each=400)
        hosts = [await self.open(room, f"{room:032}") for room in range(40)]
        for room in range(40):
            await (await self.call(f"JOIN {room}")).hear()
        self.assertLessEqual(sum([await self.knocked(host) for host in hosts]), 5 + 40 * 0.05 / 0.4 + 2)

        # Calling where nobody is costs nothing, or a friend whose host is away would use hers up.
        await asyncio.sleep(0.5)
        for _ in range(20):
            self.assertEqual("NOBODY", await (await self.call("JOIN 399")).hear())
        await self.pair(hosts[0], 0)

    async def knocked(self, host):
        try:
            return (await host.hear(0.02) or "").startswith("KNOCK")
        except asyncio.TimeoutError:
            return False

    async def test_a_slow_friend_holds_the_host_up(self):
        """Or the host would never find out, and the garden would reach her later and later."""
        host = await self.open()
        answer, friend = await self.pair(host)
        friend.writer.transport.pause_reading()
        for line in (answer, friend):
            # As little as on a phone.
            line.writer.transport.set_write_buffer_limits(high=16384)
        sent = 0
        try:
            while sent < 50_000_000:
                answer.writer.write(b"x" * 16384)
                await asyncio.wait_for(answer.writer.drain(), 0.5)
                sent += 16384
        except asyncio.TimeoutError:
            pass
        print(f"\n{sent // 1024} KB fit in between")
        self.assertLess(sent, 1_500_000)

    async def test_no_line_carries_more_than_a_game_needs(self):
        await self.start(speed=200_000, burst=100_000)
        host = await self.open()
        answer, friend = await self.pair(host)
        began = time.monotonic()
        answer.writer.write(b"x" * 400_000)
        await friend.reader.readexactly(400_000)
        self.assertGreater(time.monotonic() - began, 1.0)

    async def test_a_home_has_one_share_for_all_its_lines(self):
        """Somebody could fetch their own words through here all day, and somebody else pays for it."""
        await self.start(share=100_000, refill=200_000)
        host = await self.open()
        pairs = [await self.pair(host) for _ in range(3)]
        began = time.monotonic()
        for answer, _ in pairs:
            answer.writer.write(b"x" * 100_000)
        for _, friend in pairs:
            await friend.reader.readexactly(100_000)
        self.assertGreater(time.monotonic() - began, 0.8)
        # And it gets its share back.
        await asyncio.sleep(0.6)
        self.assertLess(self.relay.owes(households("127.0.0.1"), 0), -0.4)

    async def test_a_household_counts_as_one(self):
        self.assertEqual(households("203.0.113.9"), households("::ffff:203.0.113.9"))
        self.assertNotEqual(households("203.0.113.9"), households("203.0.113.10"))
        self.assertEqual(households("2001:db8:1:2:aaaa::1"), households("2001:db8:1:2:bbbb::2"))
        self.assertNotEqual(households("2001:db8:1:2::1"), households("2001:db8:1:3::1"))

    async def test_nobody_gets_more_by_changing_between_long_addresses(self):
        """Some homes get 65,536 networks of their own. They count one by one, and all together four times as much."""
        await self.start(lines_each=5, rooms_each=2, knocks=3, knock_every=100)
        for what, each in ((self.relay.may_call, 5), (self.relay.may_have_a_room, 2), (self.relay.may_knock, 3)):
            got = []
            for net in [0] * 10 + list(range(2000)):
                who = households(f"2001:db8:1:{net:x}::1")
                if not what(who):
                    continue
                got.append(net)
                if what == self.relay.may_call:
                    self.relay.count(who, 1)
                elif what == self.relay.may_have_a_room:
                    self.relay.rooms[len(self.relay.rooms)] = Room(who, TOKEN)
            self.assertEqual((4 * each, each), (len(got), got.count(0)))
            self.assertTrue(what(households("2001:db8:2::1")), "nobody else suffers for it")
            self.assertTrue(what(households("203.0.113.9")))
        for net in range(2000):
            self.relay.owes(households(f"2001:db8:1:{net:x}::1"), self.relay.share / 400)
        self.assertGreater(self.relay.owes(households("2001:db8:1:ffff::1"), 1), 0)
        self.assertLess(self.relay.owes(households("2001:db8:2::1"), 1), 0)

    async def test_it_listens_on_every_address(self):
        port = await self.relay.listen(0)
        for address in ("127.0.0.1", "::1"):
            _, writer = await asyncio.open_connection(address, port)
            writer.close()

    def test_it_starts_and_says_where(self):
        process = subprocess.Popen([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "relay.py"), "0", "127.0.0.1"], stdout=subprocess.PIPE, text=True)
        try:
            self.assertRegex(process.stdout.readline(), r"^Listening on port \d+$")
        finally:
            process.kill()
            process.wait()
            process.stdout.close()


if __name__ == "__main__":
    unittest.main()
