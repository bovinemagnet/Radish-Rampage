// The relay of Radish Rampage: it brings phones in different homes together.
//
//	relay [-port number] [-ip address of this computer] [-local]
//
// Phones cannot call each other over the internet, so both call here. Every call begins with one line:
//
//	RADISH 1 OPEN room token     The host asks for a room, and keeps this line open. OK, or TAKEN when it is somebody
//	                             else's. Whenever it says something, it hears an empty line back. When a friend comes,
//	                             it hears KNOCK and a number. With the same token it gets its room again when its line
//	                             breaks.
//	RADISH 1 JOIN room           A friend wants to come in. OK, or NOBODY.
//	RADISH 1 ANSWER number       The host calls once more for this friend. OK.
//
// After OK the friend's line and the host's answer are one, and only bytes are passed on. The phones have scrambled them:
// nobody can read them here, and there is no need to trust whoever runs this. It keeps nothing and writes nothing down.
//
// See docs/design/playing-together.md.
package main

import (
	"crypto/rand"
	"crypto/subtle"
	"encoding/hex"
	"errors"
	"fmt"
	"net"
	"net/netip"
	"os"
	"path/filepath"
	"regexp"
	"slices"
	"strconv"
	"strings"
	"sync"
	"time"
)

const (
	allRooms    = 400
	longestLine = 100
	chunk       = 16 * 1024
	// Little, so that a phone soon notices when the other one cannot keep up.
	socketBuffer = 64 * 1024
	echoPause    = 50 * time.Millisecond
)

var isToken = regexp.MustCompile(`^[0-9a-f]{32}$`)

type limits struct {
	// Hangs up on everybody who calls from the internet.
	local bool

	// For the first line of a call, and for everything that the relay says itself.
	first time.Duration
	// For a host to come to the door.
	answer time.Duration
	// Without a word on a line.
	silence time.Duration
	// That a room is kept for a host whose line has broken.
	keep time.Duration
	// That the last words may take when one side has hung up.
	lastWords time.Duration

	lines, linesEach, roomsEach int
	// How many knocks at once, and how long until the next one.
	knocks     int
	knockEvery time.Duration

	// Bytes a second on one line, and how many before that counts. A garden takes up to 95,000 for each friend.
	speed, burst float64
	// Bytes that a home may pass on at once, and then every second.
	share, refill float64
}

var usual = limits{
	first: 5 * time.Second, answer: 10 * time.Second, silence: time.Minute, keep: 90 * time.Second, lastWords: 5 * time.Second,
	lines: 2000, linesEach: 32, roomsEach: 4,
	knocks: 20, knockEvery: 6 * time.Second,
	speed: 300_000, burst: 3_000_000,
	share: 2_000_000_000, refill: 50_000,
}

// household is who somebody is, as far as the limits go, and how many times as much it may have.
type household struct {
	net   netip.Prefix
	times int
}

// households is what an address counts for. A phone may change between any number of the new long addresses, and some homes
// get 65,536 networks full of them.
func households(address netip.Addr) []household {
	address = address.Unmap()
	if address.Is4() {
		return []household{{netip.PrefixFrom(address, 32), 1}}
	}
	home, _ := address.Prefix(64)
	block, _ := address.Prefix(48)
	return []household{{home, 1}, {block, 4}}
}

// Phone companies give these out, and so does Tailscale.
var shared = netip.MustParsePrefix("100.64.0.0/10")

// isLocal is true for addresses that nobody has on the internet: those of a home, or of a private network like Tailscale.
func isLocal(address netip.Addr) bool {
	address = address.Unmap()
	return address.IsLoopback() || address.IsPrivate() || address.IsLinkLocalUnicast() || shared.Contains(address)
}

type room struct {
	who   []household
	token string
	// The host's line, or nil when it has broken.
	host *hostLine
	left time.Time
}

// hostLine is where a host waits for friends. It hears echoes and knocks, one at a time.
type hostLine struct {
	sync.Mutex
	conn net.Conn
}

// side is one end of what the relay joins.
type side struct {
	who  []household
	conn net.Conn
}

// knock is a friend at the door.
type knock struct {
	host chan side
	over chan struct{}
}

type relay struct {
	usual limits

	// For everything below. Nobody may wait for a line while holding it.
	sync.Mutex
	rooms   map[int]*room
	waiting map[string]*knock
	lines   map[household]int
	all     int
	// When each of them will have all of its knocks and all of its share again.
	knocked, passed map[household]time.Time
}

func newRelay(usual limits) *relay {
	return &relay{usual: usual, rooms: map[int]*room{}, waiting: map[string]*knock{}, lines: map[household]int{}, knocked: map[household]time.Time{}, passed: map[household]time.Time{}}
}

// listen without an address listens on all of them, old and new.
func listen(port uint, only netip.Addr) (net.Listener, error) {
	kind, address := "tcp", ""
	if only.IsValid() {
		kind, address = "tcp6", only.String()
		if only.Is4() {
			kind = "tcp4"
		}
	}
	return net.Listen(kind, net.JoinHostPort(address, fmt.Sprint(port)))
}

// tcpLine is a *net.TCPConn, or in the tests one that seems to come from somewhere else.
type tcpLine interface {
	net.Conn
	SetReadBuffer(int) error
	SetWriteBuffer(int) error
}

func (r *relay) serve(door net.Listener) {
	for {
		line, err := door.Accept()
		if errors.Is(err, net.ErrClosed) {
			return
		}
		if err != nil {
			// Too many lines for this computer, or somebody who has hung up already.
			time.Sleep(100 * time.Millisecond)
			continue
		}
		go r.call(line.(tcpLine))
	}
}

func (r *relay) call(line tcpLine) {
	defer line.Close()
	address, _ := line.RemoteAddr().(*net.TCPAddr)
	from := address.AddrPort().Addr()
	who := households(from)
	if r.usual.local && !isLocal(from) || !r.mayCall(who) {
		return
	}
	defer r.hasCalled(who)
	line.SetReadBuffer(socketBuffer)
	line.SetWriteBuffer(socketBuffer)
	r.hear(who, line)
}

func (r *relay) hear(who []household, line net.Conn) {
	line.SetReadDeadline(time.Now().Add(r.usual.first))
	words := firstLine(line)
	if len(words) < 4 || words[0] != "RADISH" || words[1] != "1" {
		return
	}
	switch what := words[2]; {
	case what == "OPEN" && len(words) == 5 && isRoom(words[3]) && isToken.MatchString(words[4]):
		r.open(who, roomOf(words[3]), words[4], line)
	case what == "JOIN" && len(words) == 4 && isRoom(words[3]):
		r.join(who, roomOf(words[3]), line)
	case what == "ANSWER" && len(words) == 4:
		if friend := r.takeKnock(words[3]); friend != nil {
			friend.letIn(side{who, line})
		}
	}
}

func isRoom(word string) bool {
	number, err := strconv.Atoi(word)
	return err == nil && number >= 0 && number < allRooms
}

func roomOf(word string) int {
	number, _ := strconv.Atoi(word)
	return number
}

// firstLine takes nothing of what comes after it. It is nil when somebody hung up, said nothing, or does not play this game.
func firstLine(line net.Conn) []string {
	var said []byte
	next := make([]byte, 1)
	for len(said) < longestLine {
		if _, err := line.Read(next); err != nil {
			return nil
		}
		if next[0] == '\n' {
			return strings.Fields(string(said))
		}
		said = append(said, next[0])
	}
	return nil
}

// say hangs up when the words do not arrive, because half a line would spoil the next one.
func (r *relay) say(line net.Conn, words string) error {
	line.SetWriteDeadline(time.Now().Add(r.usual.first))
	_, err := line.Write([]byte(words + "\n"))
	if err != nil {
		line.Close()
	}
	return err
}

func (r *relay) tell(host *hostLine, words string) error {
	host.Lock()
	defer host.Unlock()
	return r.say(host.conn, words)
}

func (r *relay) open(who []household, number int, token string, line net.Conn) {
	host := &hostLine{conn: line}
	// Friends may knock as soon as the room is there, but OK comes first.
	host.Lock()
	mine := r.takeRoom(who, number, token, host)
	if mine == nil {
		host.Unlock()
		r.say(line, "TAKEN")
		return
	}
	defer r.leaveRoom(mine, host)
	err := r.say(line, "OK")
	host.Unlock()
	for some := make([]byte, longestLine); err == nil; {
		line.SetReadDeadline(time.Now().Add(r.usual.silence))
		if _, err = line.Read(some); err == nil {
			err = r.tell(host, "")
			// A host has little to say here, and a stranger may not keep the relay busy with more.
			time.Sleep(echoPause)
		}
	}
}

// takeRoom returns nil when the room is somebody else's, or there are no more for this home.
func (r *relay) takeRoom(who []household, number int, token string, host *hostLine) *room {
	r.Lock()
	defer r.Unlock()
	for n, one := range r.rooms {
		if one.host == nil && time.Since(one.left) >= r.usual.keep {
			delete(r.rooms, n)
		}
	}
	mine := r.rooms[number]
	if mine == nil {
		if !r.mayHaveARoom(who) {
			return nil
		}
		mine = &room{who: who, token: token}
		r.rooms[number] = mine
	}
	if subtle.ConstantTimeCompare([]byte(mine.token), []byte(token)) != 1 {
		return nil
	}
	if mine.host != nil {
		mine.host.conn.Close()
	}
	mine.host = host
	return mine
}

func (r *relay) leaveRoom(mine *room, host *hostLine) {
	r.Lock()
	defer r.Unlock()
	if mine.host == host {
		mine.host, mine.left = nil, time.Now()
	}
}

func (r *relay) hostOf(number int) *hostLine {
	r.Lock()
	defer r.Unlock()
	if there := r.rooms[number]; there != nil {
		return there.host
	}
	return nil
}

func (r *relay) join(who []household, number int, line net.Conn) {
	host := r.hostOf(number)
	if host == nil || !r.mayKnock(who) {
		r.say(line, "NOBODY")
		return
	}
	friend := &knock{make(chan side), make(chan struct{})}
	name := r.leaveKnock(friend)
	defer close(friend.over)
	defer r.takeKnock(name)
	if r.tell(host, "KNOCK "+name) == nil {
		select {
		case answer := <-friend.host:
			r.connect(side{who, line}, answer)
			return
		case <-time.After(r.usual.answer):
		}
	}
	r.say(line, "NOBODY")
}

func (r *relay) leaveKnock(friend *knock) string {
	number := make([]byte, 16)
	rand.Read(number)
	name := hex.EncodeToString(number)
	r.Lock()
	defer r.Unlock()
	r.waiting[name] = friend
	return name
}

// takeKnock returns nil when nobody knocks, or somebody else has answered.
func (r *relay) takeKnock(name string) *knock {
	r.Lock()
	defer r.Unlock()
	friend := r.waiting[name]
	delete(r.waiting, name)
	return friend
}

// letIn returns when the friend has gone, which may be at this very moment.
func (k *knock) letIn(host side) {
	select {
	case k.host <- host:
		<-k.over
	case <-k.over:
	}
}

func (r *relay) connect(friend, host side) {
	if r.say(friend.conn, "OK") != nil || r.say(host.conn, "OK") != nil {
		return
	}
	over, ended := make(chan struct{}), make(chan struct{}, 2)
	for _, way := range [][2]side{{friend, host}, {host, friend}} {
		go func() {
			r.passOn(way[0], way[1].conn, over)
			ended <- struct{}{}
		}()
	}
	<-ended
	select {
	case <-ended:
	case <-time.After(r.usual.lastWords):
		close(over)
		friend.conn.Close()
		host.conn.Close()
		<-ended
	}
}

// passOn is one way of a line, until somebody hangs up or it is over.
func (r *relay) passOn(from side, to net.Conn, over <-chan struct{}) {
	defer hangUp(to)
	began, passed, some := time.Now(), 0, make([]byte, chunk)
	for {
		from.conn.SetReadDeadline(time.Now().Add(r.usual.silence))
		count, err := from.conn.Read(some)
		if err != nil {
			return
		}
		// Nothing more is taken from one side until the other has room for it.
		to.SetWriteDeadline(time.Now().Add(r.usual.silence))
		if _, err := to.Write(some[:count]); err != nil {
			return
		}
		passed += count
		early := seconds((float64(passed)-r.usual.burst)/r.usual.speed) - time.Since(began)
		if wait := max(early, r.owes(from.who, count)); wait > 0 {
			select {
			case <-time.After(wait):
			case <-over:
				return
			}
		}
	}
}

// hangUp lets what has been said still arrive.
func hangUp(line net.Conn) {
	if half, can := line.(interface{ CloseWrite() error }); can {
		half.CloseWrite()
	}
}

// mayCall counts the line, if there may be one more.
func (r *relay) mayCall(who []household) bool {
	r.Lock()
	defer r.Unlock()
	if r.all >= r.usual.lines {
		return false
	}
	for _, one := range who {
		if r.lines[one] >= r.usual.linesEach*one.times {
			return false
		}
	}
	r.all++
	for _, one := range who {
		r.lines[one]++
	}
	return true
}

func (r *relay) hasCalled(who []household) {
	r.Lock()
	defer r.Unlock()
	r.all--
	for _, one := range who {
		if r.lines[one]--; r.lines[one] == 0 {
			delete(r.lines, one)
		}
	}
}

func (r *relay) count() int {
	r.Lock()
	defer r.Unlock()
	return r.all
}

// mayHaveARoom is for whoever holds the lock.
func (r *relay) mayHaveARoom(who []household) bool {
	for _, one := range who {
		has := 0
		for _, there := range r.rooms {
			if slices.Contains(there.who, one) {
				has++
			}
		}
		if has >= r.usual.roomsEach*one.times {
			return false
		}
	}
	return true
}

// mayKnock counts the knock, if there may be one more. Every one costs a host's phone some work, and a wrong one uses up its
// patience.
func (r *relay) mayKnock(who []household) bool {
	r.Lock()
	defer r.Unlock()
	now := time.Now()
	forget(r.knocked, now)
	forget(r.passed, now)
	then := func(one household) time.Time {
		return later(r.knocked[one], now).Add(r.usual.knockEvery / time.Duration(one.times))
	}
	for _, one := range who {
		if then(one).After(now.Add(time.Duration(r.usual.knocks) * r.usual.knockEvery)) {
			return false
		}
	}
	for _, one := range who {
		r.knocked[one] = then(one)
	}
	return true
}

// owes is how long a home has to wait before it may pass on more than this. Whoever runs the relay may have to pay for what
// goes through it.
func (r *relay) owes(who []household, amount int) time.Duration {
	r.Lock()
	defer r.Unlock()
	now := time.Now()
	var most time.Duration
	for _, one := range who {
		r.passed[one] = later(r.passed[one], now).Add(seconds(float64(amount) / r.usual.refill / float64(one.times)))
		most = max(most, r.passed[one].Sub(now))
	}
	return most - seconds(r.usual.share/r.usual.refill)
}

func forget(free map[household]time.Time, now time.Time) {
	for one, then := range free {
		if !then.After(now) {
			delete(free, one)
		}
	}
}

func later(one, other time.Time) time.Time {
	if one.After(other) {
		return one
	}
	return other
}

func seconds(count float64) time.Duration {
	return time.Duration(count * float64(time.Second))
}

func main() {
	var folder string
	program, err := os.Executable()
	if err == nil {
		folder = filepath.Dir(program)
	}
	how, err := readSettings(os.Args[1:], folder)
	var door net.Listener
	if err == nil {
		door, err = listen(how.port, how.ip)
	}
	if err != nil {
		fmt.Fprintln(os.Stderr, err)
		os.Exit(1)
	}
	fmt.Println("Listening on port", door.Addr().(*net.TCPAddr).Port)
	if how.local {
		fmt.Println("For the local network only, or a private one such as Tailscale")
	} else {
		fmt.Println("For everybody who can reach this computer. With -local it is for the local network only")
	}
	if how.file != "" {
		fmt.Println("As it says in", how.file)
	}
	newRelay(how.limits).serve(door)
}
