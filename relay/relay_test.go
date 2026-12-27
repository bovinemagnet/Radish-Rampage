package main

import (
	"bufio"
	"bytes"
	"errors"
	"fmt"
	"io"
	"net"
	"net/netip"
	"os"
	"os/exec"
	"strings"
	"sync"
	"testing"
	"time"
)

var token, other = strings.Repeat("a", 32), strings.Repeat("a", 31) + "b"

// place is a relay that listens on this machine only.
type place struct {
	*testing.T
	*relay
	address string
}

func start(t *testing.T, change func(*limits)) place {
	t.Helper()
	most := usual
	if change != nil {
		change(&most)
	}
	door, err := net.Listen("tcp", "127.0.0.1:0")
	if err != nil {
		t.Fatal(err)
	}
	r := newRelay(most)
	go r.serve(door)
	t.Cleanup(func() { door.Close() })
	return place{t, r, door.Addr().String()}
}

// line is one call to the relay.
type line struct {
	*testing.T
	*net.TCPConn
	in *bufio.Reader
}

func (p place) dial() line {
	p.Helper()
	conn, err := net.Dial("tcp", p.address)
	if err != nil {
		p.Fatal(err)
	}
	p.Cleanup(func() { conn.Close() })
	return line{p.T, conn.(*net.TCPConn), bufio.NewReader(conn)}
}

func (p place) call(words string) line {
	p.Helper()
	l := p.dial()
	l.say("RADISH 1 " + words + "\n")
	return l
}

func (l line) say(words string) {
	l.Helper()
	if _, err := io.WriteString(l, words); err != nil {
		l.Fatal(err)
	}
}

// hear is the next line that says something, or "" when the relay has hung up.
func (l line) hear() string {
	l.Helper()
	l.SetReadDeadline(time.Now().Add(3 * time.Second))
	for {
		said, err := l.in.ReadString('\n')
		if isTimeout(err) {
			l.Fatal("nothing comes")
		}
		if err != nil {
			return ""
		}
		if said = strings.TrimSpace(said); said != "" {
			return said
		}
	}
}

func (l line) expect(words string) {
	l.Helper()
	if said := l.hear(); said != words {
		l.Fatalf("%q, not %q", said, words)
	}
}

func (l line) receive(count int) []byte {
	l.Helper()
	got := make([]byte, count)
	l.SetReadDeadline(time.Now().Add(5 * time.Second))
	if n, err := io.ReadFull(l.in, got); err != nil {
		l.Fatalf("%d of %d bytes, then %v", n, count, err)
	}
	return got
}

func isTimeout(err error) bool {
	var timeout net.Error
	return errors.As(err, &timeout) && timeout.Timeout()
}

func (p place) open(room int, token string) line {
	p.Helper()
	host := p.call(fmt.Sprintf("OPEN %d %s", room, token))
	host.expect("OK")
	return host
}

func (p place) pair(host line, room int) (answer, friend line) {
	p.Helper()
	friend = p.call(fmt.Sprintf("JOIN %d", room))
	knock, isKnock := strings.CutPrefix(host.hear(), "KNOCK ")
	if !isKnock {
		p.Fatal("nobody knocks")
	}
	answer = p.call("ANSWER " + knock)
	answer.expect("OK")
	friend.expect("OK")
	return answer, friend
}

func soon(t *testing.T, what string, happens func() bool) {
	t.Helper()
	for end := time.Now().Add(3 * time.Second); !happens(); time.Sleep(5 * time.Millisecond) {
		if time.Now().After(end) {
			t.Fatal(what)
		}
	}
}

func TestAFriendAndTheHostAreJoined(t *testing.T) {
	p := start(t, nil)
	host := p.open(7, token)
	answer, friend := p.pair(host, 7)
	friend.say("\x00\xffhello\n\n")
	if got := answer.receive(9); string(got) != "\x00\xffhello\n\n" {
		t.Fatalf("%q", got)
	}
	garden := bytes.Repeat([]byte("every kind of byte \x00\x01\n\xfe\xff"), 12000)
	go answer.Write(garden)
	if !bytes.Equal(garden, friend.receive(len(garden))) {
		t.Fatal("a garden has been changed on the way")
	}

	// Another one has a line of her own.
	answer2, friend2 := p.pair(host, 7)
	friend2.say("me too")
	if got := answer2.receive(6); string(got) != "me too" {
		t.Fatalf("%q", got)
	}
}

func TestTheLastWordsArrive(t *testing.T) {
	p := start(t, nil)
	host := p.open(7, token)
	for i := 0; i < 20; i++ {
		answer, friend := p.pair(host, 7)
		friend.say(strings.Repeat("not heard any more", 100))
		answer.say(strings.Repeat("x", 100000) + "goodbye")
		answer.CloseWrite()
		friend.SetReadDeadline(time.Now().Add(3 * time.Second))
		got, err := io.ReadAll(friend.in)
		if err != nil || !bytes.HasSuffix(got, []byte("goodbye")) {
			t.Fatalf("%d bytes, %v", len(got), err)
		}
		answer.Close()
		friend.Close()
	}
}

func TestNobodyIsThere(t *testing.T) {
	friend := start(t, nil).call("JOIN 7")
	friend.expect("NOBODY")
	friend.expect("")
}

func TestARoomBelongsToWhoeverHasIt(t *testing.T) {
	p := start(t, nil)
	host := p.open(7, token)
	p.call("OPEN 7 " + other).expect("TAKEN")
	p.open(8, other)
	p.pair(host, 7)

	// Her line has broken, and the relay may not even know it yet.
	again := p.open(7, token)
	host.expect("")
	p.pair(again, 7)
}

func TestARoomIsKeptForAWhile(t *testing.T) {
	p := start(t, func(l *limits) { l.keep = 500 * time.Millisecond })
	host := p.open(7, token)
	host.Close()
	time.Sleep(100 * time.Millisecond)
	p.call("JOIN 7").expect("NOBODY")
	p.call("OPEN 7 " + other).expect("TAKEN")
	again := p.open(7, token)
	p.pair(again, 7)
	again.Close()
	time.Sleep(800 * time.Millisecond)
	p.open(7, other)
}

func TestAHostThatDoesNotComeToTheDoor(t *testing.T) {
	p := start(t, func(l *limits) { l.answer = 300 * time.Millisecond })
	p.open(7, token)
	p.call("JOIN 7").expect("NOBODY")
	soon(t, "the knock is forgotten", func() bool {
		p.Lock()
		defer p.Unlock()
		return len(p.waiting) == 0
	})
}

// Its line counts against the limits, so it may not wait for a friend who has gone.
func TestAHostThatComesAsTheFriendGivesUpIsLetGo(t *testing.T) {
	p := start(t, func(l *limits) { l.answer = 200 * time.Millisecond })
	host := p.open(7, token)
	friend := p.call("JOIN 7")
	name := strings.TrimPrefix(host.hear(), "KNOCK ")
	found := p.takeKnock(name)
	if found == nil {
		t.Fatal("nobody knocks")
	}
	friend.expect("NOBODY")
	phone, relays := net.Pipe()
	defer phone.Close()
	left := make(chan bool)
	go func() {
		found.letIn(side{conn: relays})
		close(left)
	}()
	select {
	case <-left:
	case <-time.After(time.Second):
		t.Fatal("it still waits")
	}
}

func TestNobodyElseCanAnswer(t *testing.T) {
	p := start(t, nil)
	host := p.open(7, token)
	p.call("JOIN 7")
	host.hear()
	p.call("ANSWER " + strings.Repeat("0", 32)).expect("")
}

func TestAKnockIsAnsweredOnce(t *testing.T) {
	p := start(t, nil)
	host := p.open(7, token)
	friend := p.call("JOIN 7")
	knock := strings.TrimPrefix(host.hear(), "KNOCK ")
	p.call("ANSWER " + knock).expect("OK")
	friend.expect("OK")
	p.call("ANSWER " + knock).expect("")
}

func TestAHostAndTheRelayHearThatTheOtherIsThere(t *testing.T) {
	p := start(t, func(l *limits) { l.silence = 400 * time.Millisecond })
	host := p.open(7, token)
	for i := 0; i < 8; i++ {
		host.say("\n")
		if got := host.receive(1); got[0] != '\n' {
			t.Fatalf("%q", got)
		}
		time.Sleep(100 * time.Millisecond)
	}
	began := time.Now()
	host.expect("")
	if took := time.Since(began); took > time.Second {
		t.Fatal(took)
	}
	p.call("JOIN 7").expect("NOBODY")
}

func TestASilentLineIsClosed(t *testing.T) {
	p := start(t, func(l *limits) { l.silence = 300 * time.Millisecond })
	host := p.open(7, token)
	answer, friend := p.pair(host, 7)
	friend.expect("")
	answer.expect("")
	soon(t, "all lines are given back", func() bool { return p.count() == 0 })
}

func TestRubbish(t *testing.T) {
	p := start(t, func(l *limits) { l.first = 300 * time.Millisecond })
	for _, words := range []string{"OPEN", "OPEN 400 " + token, "OPEN -1 " + token, "OPEN x " + token, "OPEN 7 short", "OPEN 7 " + strings.ToUpper(token), "JOIN", "JOIN 7 8", "JOIN 400", "ANSWER", "HELP", "", strings.Repeat("x", 90)} {
		p.call(words).expect("")
	}
	for _, words := range []string{"RADISH 2 OPEN 7 " + token + "\n", "GET / HTTP/1.1\r\n\r\n", "\n", "RADISH", ""} {
		l := p.dial()
		l.say(words)
		l.expect("")
	}
	// The relay does not listen to the end of this, so the line may break before it is said.
	l := p.dial()
	go l.Write(bytes.Repeat([]byte("x"), 1_000_000))
	l.expect("")
	soon(t, "all lines are given back", func() bool { return p.count() == 0 })
	p.open(7, token)
}

func TestNobodyWaitsForTheEndOfALongLine(t *testing.T) {
	l := start(t, nil).dial()
	l.say(strings.Repeat("x", longestLine))
	l.expect("")
}

func TestThereAreOnlySoManyLinesInAll(t *testing.T) {
	p := start(t, func(l *limits) { l.lines = 2 })
	p.open(1, token)
	p.open(2, token)
	l := p.dial()
	io.WriteString(l, "RADISH 1 JOIN 1\n")
	l.expect("")
}

// badDoor is a door at which something goes wrong a few times first, as when a computer has no more lines to give.
type badDoor struct {
	net.Listener
	wrong int
}

func (d *badDoor) Accept() (net.Conn, error) {
	if d.wrong--; d.wrong >= 0 {
		return nil, errors.New("too many open files")
	}
	return d.Listener.Accept()
}

func TestTheRelayStaysWhenALineCannotBeTaken(t *testing.T) {
	door, err := net.Listen("tcp", "127.0.0.1:0")
	if err != nil {
		t.Fatal(err)
	}
	defer door.Close()
	r := newRelay(usual)
	go r.serve(&badDoor{door, 3})
	place{t, r, door.Addr().String()}.open(7, token)
}

func TestOneAddressHasOnlySoManyRooms(t *testing.T) {
	p := start(t, func(l *limits) { l.roomsEach = 3 })
	for room := 0; room < 3; room++ {
		p.open(room, strings.Repeat(fmt.Sprint(room), 32))
	}
	p.call("OPEN 9 " + token).expect("TAKEN")
	p.open(1, strings.Repeat("1", 32))
}

func TestOneAddressHasOnlySoManyLines(t *testing.T) {
	p := start(t, func(l *limits) { l.linesEach = 4 })
	first := p.open(0, token)
	for room := 1; room < 4; room++ {
		p.open(room, token)
	}
	more := p.dial()
	io.WriteString(more, "RADISH 1 JOIN 1\n")
	more.expect("")
	first.Close()
	soon(t, "a line is given back", func() bool { return p.count() == 3 })
	p.call("JOIN 9").expect("NOBODY")
}

func TestAStrangerCannotKnockAtEveryDoor(t *testing.T) {
	p := start(t, func(l *limits) {
		l.knocks, l.knockEvery, l.answer, l.roomsEach, l.linesEach = 5, 400*time.Millisecond, 300*time.Millisecond, 400, 400
	})
	var hosts []line
	for room := 0; room < 40; room++ {
		hosts = append(hosts, p.open(room, token))
	}
	began := time.Now()
	var friends []line
	for room := range hosts {
		friends = append(friends, p.call(fmt.Sprintf("JOIN %d", room)))
	}
	for _, friend := range friends {
		friend.expect("NOBODY")
	}
	most, knocked := 5+int(time.Since(began)/(400*time.Millisecond))+1, 0
	for _, host := range hosts {
		host.SetReadDeadline(time.Now().Add(10 * time.Millisecond))
		if _, err := host.in.ReadString('\n'); err == nil {
			knocked++
		}
	}
	if knocked < 5 || knocked > most {
		t.Fatalf("%d doors, not 5 to %d", knocked, most)
	}

	// Calling where nobody is costs nothing, or a friend whose host is away would use hers up.
	time.Sleep(500 * time.Millisecond)
	for i := 0; i < 20; i++ {
		p.call("JOIN 399").expect("NOBODY")
	}
	p.pair(hosts[39], 39)
}

// Or the host would never find out, and the garden would reach her later and later.
func TestASlowFriendHoldsTheHostUp(t *testing.T) {
	p := start(t, nil)
	host := p.open(7, token)
	answer, friend := p.pair(host, 7)
	// As little as on a phone.
	answer.SetWriteBuffer(32 * 1024)
	friend.SetReadBuffer(32 * 1024)
	sent := 0
	for chunk := make([]byte, 16*1024); sent < 50_000_000; {
		answer.SetWriteDeadline(time.Now().Add(500 * time.Millisecond))
		n, err := answer.Write(chunk)
		sent += n
		if isTimeout(err) {
			break
		}
		if err != nil {
			t.Fatal(err)
		}
	}
	t.Logf("%d KB fit in between", sent/1024)
	if sent > 1_500_000 {
		t.Fatal(sent)
	}
	friend.receive(sent)
}

// A game is longer than any of the limits, as long as somebody talks.
func TestAGameGoesOn(t *testing.T) {
	p := start(t, func(l *limits) { l.first, l.silence = 200*time.Millisecond, 300*time.Millisecond })
	host := p.open(7, token)
	answer, friend := p.pair(host, 7)
	for i := 0; i < 15; i++ {
		friend.say("step")
		answer.receive(4)
		answer.say("garden")
		friend.receive(6)
		time.Sleep(100 * time.Millisecond)
	}
}

func TestTheOtherWayGoesOnForAWhileWhenOneHangsUp(t *testing.T) {
	p := start(t, func(l *limits) { l.lastWords = 500 * time.Millisecond })
	host := p.open(7, token)
	answer, friend := p.pair(host, 7)
	friend.CloseWrite()
	answer.expect("")
	answer.say("goodbye")
	friend.receive(7)
	// The host says no more, and does not hang up either.
	friend.SetReadDeadline(time.Now().Add(2 * time.Second))
	if _, err := io.ReadAll(friend.in); isTimeout(err) {
		t.Fatal("still open")
	}
}

// Each word on a host's line costs the relay an answer, and slows down everybody else's garden.
func TestAHostThatNeverStopsTalkingIsNotHeardOut(t *testing.T) {
	p := start(t, nil)
	host := p.open(7, token)
	host.SetWriteDeadline(time.Now().Add(time.Second))
	go host.Write(make([]byte, 20_000_000))
	answers, buffer := 0, make([]byte, 1024)
	for host.SetReadDeadline(time.Now().Add(time.Second)); ; {
		n, err := host.in.Read(buffer)
		if answers += n; err != nil {
			break
		}
	}
	if answers == 0 || answers > 30 {
		t.Fatalf("%d answers in a second", answers)
	}
	p.pair(host, 7)
}

func TestAHostHearsOKBeforeAnyKnock(t *testing.T) {
	p := start(t, func(l *limits) {
		l.knocks, l.linesEach, l.roomsEach, l.answer = 100_000, 2000, 400, 10*time.Millisecond
	})
	for room := 0; room < 40; room++ {
		var friends []line
		for i := 0; i < 4; i++ {
			friends = append(friends, p.dial())
		}
		host := p.dial()
		for i, friend := range friends {
			go fmt.Fprintf(friend, "RADISH 1 JOIN %d\n", room)
			if i == 1 {
				go fmt.Fprintf(host, "RADISH 1 OPEN %d %s\n", room, token)
			}
		}
		host.expect("OK")
	}
}

// Half a line would spoil the next one.
func TestWhoeverDoesNotListenIsHungUpOn(t *testing.T) {
	p := start(t, func(l *limits) { l.first = 100 * time.Millisecond })
	phone, relays := net.Pipe()
	if err := p.say(relays, "KNOCK"); !isTimeout(err) {
		t.Fatal(err)
	}
	if _, err := phone.Read(make([]byte, 1)); err != io.EOF {
		t.Fatal(err)
	}
}

func TestNoLineCarriesMoreThanAGameNeeds(t *testing.T) {
	p := start(t, func(l *limits) { l.speed, l.burst = 200_000, 100_000 })
	host := p.open(7, token)
	answer, friend := p.pair(host, 7)
	began := time.Now()
	go answer.Write(make([]byte, 400_000))
	friend.receive(400_000)
	if took := time.Since(began); took < time.Second || took > 3*time.Second {
		t.Fatal(took)
	}
}

// Somebody could fetch their own words through here all day, and somebody else pays for it.
func TestAHomeHasOneShareForAllItsLines(t *testing.T) {
	p := start(t, func(l *limits) { l.share, l.refill = 100_000, 200_000 })
	host := p.open(7, token)
	var friends []line
	began := time.Now()
	for i := 0; i < 3; i++ {
		answer, friend := p.pair(host, 7)
		friends = append(friends, friend)
		go answer.Write(make([]byte, 100_000))
	}
	for _, friend := range friends {
		friend.receive(100_000)
	}
	if took := time.Since(began); took < 800*time.Millisecond {
		t.Fatal(took)
	}
	// And it gets its share back.
	time.Sleep(600 * time.Millisecond)
	if owes := p.owes(households(netip.MustParseAddr("127.0.0.1")), 0); owes > -400*time.Millisecond {
		t.Fatal(owes)
	}
}

// A line that waits for its home's share would otherwise keep its place long after everybody has gone.
func TestALineThatWaitsForItsShareCanBeHungUp(t *testing.T) {
	p := start(t, func(l *limits) { l.share, l.refill, l.lastWords = 1, 100, 200*time.Millisecond })
	host := p.open(7, token)
	answer, friend := p.pair(host, 7)
	answer.say(strings.Repeat("x", 10_000))
	friend.receive(10_000)
	friend.Close()
	answer.Close()
	host.Close()
	soon(t, "all lines are given back", func() bool { return p.count() == 0 })
}

func TestAHouseholdCountsAsOne(t *testing.T) {
	who := func(address string) string { return fmt.Sprint(households(netip.MustParseAddr(address))) }
	for _, c := range []struct {
		one, two string
		same     bool
	}{
		{"203.0.113.9", "::ffff:203.0.113.9", true},
		{"203.0.113.9", "203.0.113.10", false},
		{"2001:db8:1:2:aaaa::1", "2001:db8:1:2:bbbb::2", true},
		{"2001:db8:1:2::1", "2001:db8:1:3::1", false},
		{"fe80::1%en0", "fe80::1", true},
	} {
		if (who(c.one) == who(c.two)) != c.same {
			t.Error(c)
		}
	}
}

// Some homes get 65,536 networks of their own. They count one by one, and all together four times as much.
func TestNobodyGetsMoreByChangingBetweenLongAddresses(t *testing.T) {
	most := usual
	most.linesEach, most.roomsEach, most.knocks, most.knockEvery = 5, 2, 3, 100*time.Second
	r := newRelay(most)
	who := func(address string) []household { return households(netip.MustParseAddr(address)) }
	rooms := 0
	for _, c := range []struct {
		name string
		each int
		may  func([]household) bool
	}{
		{"lines", 5, r.mayCall},
		{"rooms", 2, func(who []household) bool {
			if !r.mayHaveARoom(who) {
				return false
			}
			r.rooms[rooms] = &room{who: who}
			rooms++
			return true
		}},
		{"knocks", 3, r.mayKnock},
	} {
		got, gotFirst := 0, 0
		for i := 0; i < 2010; i++ {
			net := max(i-10, 0)
			if c.may(who(fmt.Sprintf("2001:db8:1:%x::1", net))) {
				got++
				if net == 0 {
					gotFirst++
				}
			}
		}
		if got != 4*c.each || gotFirst != c.each {
			t.Errorf("%s: %d in all and %d for the first", c.name, got, gotFirst)
		}
		if !c.may(who("2001:db8:2::1")) || !c.may(who("203.0.113.9")) {
			t.Errorf("%s: somebody else suffers for it", c.name)
		}
	}
	for net := 0; net < 2000; net++ {
		r.owes(who(fmt.Sprintf("2001:db8:1:%x::1", net)), int(most.share/400))
	}
	if r.owes(who("2001:db8:1:ffff::1"), 1) <= 0 || r.owes(who("2001:db8:2::1"), 1) >= 0 {
		t.Error("the share")
	}
}

// What the relay remembers about somebody is forgotten when it does not matter any more.
func TestTheRelayForgets(t *testing.T) {
	p := start(t, func(l *limits) { l.knockEvery, l.refill = 10*time.Millisecond, 1_000_000 })
	host := p.open(7, token)
	answer, friend := p.pair(host, 7)
	friend.say("hello")
	answer.receive(5)
	friend.Close()
	answer.Close()
	time.Sleep(100 * time.Millisecond)
	p.mayKnock(households(netip.MustParseAddr("203.0.113.9")))
	p.Lock()
	defer p.Unlock()
	if len(p.knocked) != 1 || len(p.passed) != 0 || len(p.waiting) != 0 {
		t.Fatal(p.knocked, p.passed, p.waiting)
	}
}

func TestManyAtOnce(t *testing.T) {
	p := start(t, func(l *limits) { l.linesEach, l.roomsEach, l.knocks = 2000, 400, 2000 })
	var all sync.WaitGroup
	for room := 0; room < 40; room++ {
		host := p.open(room, token)
		all.Add(1)
		go func() {
			defer all.Done()
			for i := 0; i < 5; i++ {
				friend, err := net.Dial("tcp", p.address)
				if err != nil {
					t.Error(err)
					return
				}
				fmt.Fprintf(friend, "RADISH 1 JOIN %d\n", room)
				knock, _ := host.in.ReadString('\n')
				answer, err := net.Dial("tcp", p.address)
				if err != nil {
					t.Error(err)
					return
				}
				fmt.Fprintf(answer, "RADISH 1 ANSWER %s\n", strings.TrimPrefix(strings.TrimSpace(knock), "KNOCK "))
				fmt.Fprintf(answer, "from room %d", room)
				answer.(*net.TCPConn).CloseWrite()
				said, err := io.ReadAll(friend)
				if want := fmt.Sprintf("OK\nfrom room %d", room); err != nil || string(said) != want {
					t.Errorf("%q, %v", said, err)
				}
				friend.Close()
				answer.Close()
			}
			host.Close()
		}()
	}
	all.Wait()
	soon(t, "all lines are given back", func() bool { return p.count() == 0 })
}

func TestItListensOnEveryAddressOrOnOne(t *testing.T) {
	for _, c := range []struct {
		only, address string
		answers       bool
	}{{"", "127.0.0.1", true}, {"", "::1", true}, {"127.0.0.1", "127.0.0.1", true}, {"127.0.0.1", "::1", false}, {"::1", "::1", true}, {"0.0.0.0", "127.0.0.1", true}, {"0.0.0.0", "::1", false}, {"::", "::1", true}, {"::", "127.0.0.1", false}} {
		var only netip.Addr
		if c.only != "" {
			only = netip.MustParseAddr(c.only)
		}
		door, err := listen(0, only)
		if err != nil {
			t.Fatal(err)
		}
		conn, err := net.Dial("tcp", net.JoinHostPort(c.address, fmt.Sprint(door.Addr().(*net.TCPAddr).Port)))
		if (err == nil) != c.answers {
			t.Error(c, err)
		}
		if err == nil {
			conn.Close()
		}
		door.Close()
	}
}

// The test program is the relay itself when it is asked to be.
func TestMain(m *testing.M) {
	if os.Getenv("BE_THE_RELAY") != "" {
		main()
		return
	}
	os.Exit(m.Run())
}

func program(arguments ...string) *exec.Cmd {
	relay := exec.Command(os.Args[0], arguments...)
	relay.Env = append(os.Environ(), "BE_THE_RELAY=yes")
	return relay
}

// The game's own tests read this line, and slow the relay down like this.
func TestItStartsAndSaysWhere(t *testing.T) {
	relay := program("-speed", "20000", "-burst", "1", "-port", "0", "-ip", "127.0.0.1")
	out, err := relay.StdoutPipe()
	if err != nil {
		t.Fatal(err)
	}
	if err := relay.Start(); err != nil {
		t.Fatal(err)
	}
	defer relay.Wait()
	defer relay.Process.Kill()
	said, _ := bufio.NewReader(out).ReadString('\n')
	port, isPort := strings.CutPrefix(strings.TrimSpace(said), "Listening on port ")
	if !isPort {
		t.Fatalf("%q", said)
	}
	p := place{T: t, address: "127.0.0.1:" + port}
	host := p.open(7, token)
	answer, friend := p.pair(host, 7)
	began := time.Now()
	go answer.Write(make([]byte, 20_000))
	friend.receive(20_000)
	if took := time.Since(began); took < 150*time.Millisecond {
		t.Fatal("as fast as ever: ", took)
	}
}

func TestItSaysWhatIsWrong(t *testing.T) {
	for _, arguments := range [][]string{{"nonsense"}, {"-port", "nonsense"}, {"-port", "70000"}, {"-port", "0", "-ip", "nowhere.invalid"}, {"-port", "0", "-ip", "192.0.2.7"}, {"-port", "0", "more"}, {"-port", "0", "-speed", "0"}} {
		relay := program(arguments...)
		var wrong bytes.Buffer
		relay.Stderr = &wrong
		stop := time.AfterFunc(3*time.Second, func() { relay.Process.Kill() })
		if err := relay.Run(); err == nil || wrong.Len() == 0 {
			t.Errorf("%q: %v, %q", arguments, err, wrong.String())
		}
		stop.Stop()
	}
}
