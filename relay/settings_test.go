package main

import (
	"bufio"
	"bytes"
	"io"
	"net"
	"net/netip"
	"os"
	"os/exec"
	"path/filepath"
	"strings"
	"testing"
	"time"
)

func write(t *testing.T, folder, text string) {
	t.Helper()
	if err := os.WriteFile(filepath.Join(folder, ".env"), []byte(text), 0o600); err != nil {
		t.Fatal(err)
	}
}

// said is what somebody said about the relay, and nothing where they said nothing.
type said struct {
	port  uint
	ip    string
	local bool
	speed float64
	burst float64
}

func TestSettings(t *testing.T) {
	asUsual := func(change func(*said)) said {
		s := said{port: 47626, speed: usual.speed, burst: usual.burst}
		if change != nil {
			change(&s)
		}
		return s
	}
	for _, c := range []struct {
		name, arguments, file string
		environment           map[string]string
		want                  said
	}{
		{name: "nothing", want: asUsual(nil)},
		{name: "arguments", arguments: "-port 9000 -ip 192.0.2.7 -local -speed 5 -burst 6", want: said{9000, "192.0.2.7", true, 5, 6}},
		{name: "two dashes", arguments: "--port=9000 --local=true", want: asUsual(func(s *said) { s.port, s.local = 9000, true })},
		{name: "a file", file: "RELAY_PORT=9000\nRELAY_IP=2001:db8::1\nRELAY_LOCAL=true\nRELAY_SPEED=5\nRELAY_BURST=6\n", want: said{9000, "2001:db8::1", true, 5, 6}},
		{name: "a file from Windows", file: "\ufeffRELAY_PORT=9000\r\n\r\nRELAY_LOCAL=true\r\n", want: asUsual(func(s *said) { s.port, s.local = 9000, true })},
		{name: "remarks, spaces and quotes", file: "# ours\n  RELAY_PORT = \"9000\"  # the port\nRELAY_IP='192.0.2.7'", want: asUsual(func(s *said) { s.port, s.ip = 9000, "192.0.2.7" })},
		{name: "nothing behind the =", file: "RELAY_PORT=\nRELAY_IP= # all of them\nRELAY_LOCAL=\n", want: asUsual(nil)},
		{name: "the last one counts", file: "RELAY_PORT=1\nRELAY_PORT=9000\n", want: asUsual(func(s *said) { s.port = 9000 })},
		{name: "the environment", environment: map[string]string{"RELAY_PORT": "9000", "RELAY_LOCAL": "1"}, want: asUsual(func(s *said) { s.port, s.local = 9000, true })},
		{name: "arguments before the environment before the file", arguments: "-port 1",
			environment: map[string]string{"RELAY_PORT": "2", "RELAY_SPEED": "2"}, file: "RELAY_PORT=3\nRELAY_SPEED=3\nRELAY_BURST=3\n",
			want: said{port: 1, speed: 2, burst: 3}},
		{name: "arguments can take back what the file says", arguments: "-local=false", file: "RELAY_LOCAL=true", want: asUsual(nil)},
	} {
		t.Run(c.name, func(t *testing.T) {
			folder := t.TempDir()
			if c.file != "" {
				write(t, folder, c.file)
			}
			for name, value := range c.environment {
				t.Setenv(name, value)
			}
			s, err := readSettings(strings.Fields(c.arguments), folder)
			if err != nil {
				t.Fatal(err)
			}
			got := said{s.port, "", s.local, s.speed, s.burst}
			if s.ip.IsValid() {
				got.ip = s.ip.String()
			}
			if got != c.want {
				t.Fatalf("%v, not %v", got, c.want)
			}
			if (s.file != "") != (c.file != "") {
				t.Fatalf("it says that it has read %q", s.file)
			}
		})
	}
}

// Whoever makes a mistake here would otherwise think that only the family can call.
func TestASettingThatMakesNoSenseIsNotPassedOver(t *testing.T) {
	for file, says := range map[string]string{
		"RELAY_LOCAL=yes please":         "RELAY_LOCAL",
		"# ours\nRELAY_LOCAL true":       "line 2",
		"RELAY_PORT=9000\nRELAY_LOCAL":   "line 2",
		"RELAY_LOCL=true":                "RELAY_LOCL",
		"RELAY_PORT=one":                 "RELAY_PORT",
		"RELAY_PORT=-1":                  "RELAY_PORT",
		"RELAY_IP=the living room":       "RELAY_IP",
		"RELAY_SPEED=0":                  "speed",
		"R\x00E\x00L\x00A\x00Y\x00=\x00": "line 1",
	} {
		folder := t.TempDir()
		write(t, folder, file)
		if _, err := readSettings(nil, folder); err == nil || !strings.Contains(err.Error(), says) {
			t.Errorf("%q: %v", file, err)
		}
	}
	t.Setenv("RELAY_LOCAL", "yes please")
	if _, err := readSettings(nil, t.TempDir()); err == nil || !strings.Contains(err.Error(), "RELAY_LOCAL") {
		t.Error(err)
	}
}

func TestWhoIsLocal(t *testing.T) {
	for address, local := range map[string]bool{
		"127.0.0.1": true, "::1": true,
		"10.1.2.3": true, "172.16.0.1": true, "172.31.255.255": true, "192.168.1.20": true, "169.254.3.4": true, "fe80::1%en0": true, "fd12:3456::1": true,
		"100.64.0.1": true, "100.127.255.254": true, "fd7a:115c:a1e0::1": true,
		"::ffff:192.168.1.20": true, "::ffff:100.64.0.1": true, "::ffff:203.0.113.9": false,
		"203.0.113.9": false, "172.32.0.1": false, "100.63.255.255": false, "100.128.0.1": false, "192.169.0.1": false, "2001:db8::1": false,
	} {
		if isLocal(netip.MustParseAddr(address)) != local {
			t.Error(address)
		}
	}
}

// farDoor is a door to which everybody comes from the same address, wherever they are.
type farDoor struct {
	net.Listener
	from string
}

type farLine struct {
	*net.TCPConn
	from string
}

func (d farDoor) Accept() (net.Conn, error) {
	line, err := d.Listener.Accept()
	if err != nil {
		return nil, err
	}
	return farLine{line.(*net.TCPConn), d.from}, nil
}

func (l farLine) RemoteAddr() net.Addr {
	return net.TCPAddrFromAddrPort(netip.AddrPortFrom(netip.MustParseAddr(l.from), 9))
}

func TestOnlyTheLocalNetworkMayCall(t *testing.T) {
	for _, c := range []struct {
		from   string
		local  bool
		answer string
	}{{"192.168.1.20", true, "OK"}, {"100.101.102.103", true, "OK"}, {"203.0.113.9", true, ""}, {"203.0.113.9", false, "OK"}} {
		door, err := net.Listen("tcp", "127.0.0.1:0")
		if err != nil {
			t.Fatal(err)
		}
		defer door.Close()
		most := usual
		most.local = c.local
		r := newRelay(most)
		go r.serve(farDoor{door, c.from})
		l := place{t, r, door.Addr().String()}.dial()
		// It may have hung up before anything is said.
		io.WriteString(l, "RADISH 1 OPEN 7 "+token+"\n")
		if answer := l.hear(); answer != c.answer {
			t.Errorf("%v: %q", c, answer)
		}
	}
}

// elsewhere is the program in a folder of its own, as somebody would copy it to another computer.
func elsewhere(t *testing.T) (folder string, relay *exec.Cmd) {
	t.Helper()
	whole, err := os.ReadFile(os.Args[0])
	if err != nil {
		t.Fatal(err)
	}
	folder = t.TempDir()
	copied := filepath.Join(folder, filepath.Base(os.Args[0]))
	if err := os.WriteFile(copied, whole, 0o700); err != nil {
		t.Fatal(err)
	}
	relay = program()
	relay.Path, relay.Args[0] = copied, copied
	return folder, relay
}

// Whoever double-clicks a program does not start it in its own folder.
func TestTheFileBesideTheProgramCounts(t *testing.T) {
	folder, relay := elsewhere(t)
	write(t, folder, "RELAY_PORT=0\nRELAY_IP=127.0.0.1\nRELAY_LOCAL=true\n")
	relay.Dir = t.TempDir()
	write(t, relay.Dir, "RELAY_PORT=nonsense\n")
	out, err := relay.StdoutPipe()
	if err != nil {
		t.Fatal(err)
	}
	if err := relay.Start(); err != nil {
		t.Fatal(err)
	}
	defer relay.Wait()
	defer relay.Process.Kill()
	// It never ends by itself, however little it says.
	defer time.AfterFunc(3*time.Second, func() { relay.Process.Kill() }).Stop()
	lines := bufio.NewScanner(out)
	var all []string
	for len(all) < 3 && lines.Scan() {
		all = append(all, lines.Text())
	}
	if len(all) != 3 || !strings.HasPrefix(all[0], "Listening on port ") || all[0] == "Listening on port 47626" ||
		!strings.HasPrefix(all[1], "For the local network only") || !strings.HasSuffix(all[2], ".env") {
		t.Fatalf("%q", all)
	}
	place{T: t, address: "127.0.0.1:" + strings.TrimPrefix(all[0], "Listening on port ")}.open(7, token)
}

func TestItSaysWhenEverybodyMayCall(t *testing.T) {
	relay := program("-port", "0", "-ip", "127.0.0.1")
	out, err := relay.StdoutPipe()
	if err != nil {
		t.Fatal(err)
	}
	if err := relay.Start(); err != nil {
		t.Fatal(err)
	}
	defer relay.Wait()
	defer relay.Process.Kill()
	defer time.AfterFunc(3*time.Second, func() { relay.Process.Kill() }).Stop()
	lines := bufio.NewScanner(out)
	lines.Scan()
	if lines.Scan(); !strings.Contains(lines.Text(), "everybody") {
		t.Fatalf("%q", lines.Text())
	}
}

func TestAMistakeInTheFileStopsTheProgram(t *testing.T) {
	folder, relay := elsewhere(t)
	write(t, folder, "RELAY_PORT=0\nRELAY_LOCAL=perhaps\n")
	var wrong bytes.Buffer
	relay.Stderr = &wrong
	defer time.AfterFunc(3*time.Second, func() { relay.Process.Kill() }).Stop()
	if err := relay.Run(); err == nil || !strings.Contains(wrong.String(), "RELAY_LOCAL") {
		t.Fatalf("%v, %q", err, wrong.String())
	}
}
