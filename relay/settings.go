package main

import (
	"errors"
	"flag"
	"fmt"
	"io/fs"
	"net/netip"
	"os"
	"path/filepath"
	"strings"
)

const usualPort = 47626

// settings is how a relay is run. Each can be said behind the command (-port), in the environment (RELAY_PORT) and in a file
// called .env beside the program. The first of these that says something counts.
type settings struct {
	port uint
	ip   netip.Addr
	limits
	// The .env that it has read, or "".
	file string
}

// readSettings ends the program when the arguments make no sense, as Go programs do.
func readSettings(arguments []string, folder string) (settings, error) {
	s := settings{limits: usual}
	flags := flag.NewFlagSet("relay", flag.ExitOnError)
	flags.UintVar(&s.port, "port", usualPort, "the `number` of the port that it listens on")
	flags.TextVar(&s.ip, "ip", netip.Addr{}, "listen on this `address` of the computer only")
	flags.BoolVar(&s.local, "local", false, "take calls from the local network only, or from a private one such as Tailscale")
	flags.Float64Var(&s.speed, "speed", usual.speed, "how many `bytes` a second one line carries")
	flags.Float64Var(&s.burst, "burst", usual.burst, "how many `bytes` a line carries before that counts")
	flags.Usage = func() {
		fmt.Fprintln(flags.Output(), "Each of these can also be in a file called .env beside the program, as in RELAY_PORT=47626:")
		flags.PrintDefaults()
	}
	flags.Parse(arguments)
	if flags.NArg() > 0 {
		flags.Usage()
		os.Exit(2)
	}

	file := filepath.Join(folder, ".env")
	written, err := readFile(file, flags)
	if err != nil {
		return s, err
	}
	if written != nil {
		s.file = file
	}
	given := map[string]bool{}
	flags.Visit(func(one *flag.Flag) { given[one.Name] = true })
	flags.VisitAll(func(one *flag.Flag) {
		name := inCapitals(one)
		value, where := os.Getenv(name), "the environment"
		if value == "" {
			value, where = written[name], file
		}
		if value != "" && !given[one.Name] && one.Value.Set(value) != nil && err == nil {
			err = fmt.Errorf("%s: %s cannot be %q", where, name, value)
		}
	})
	if err == nil && !(s.speed > 0) {
		err = errors.New("the speed has to be more than 0")
	}
	return s, err
}

func inCapitals(one *flag.Flag) string { return "RELAY_" + strings.ToUpper(one.Name) }

// readFile returns nil when there is no such file. A name that means nothing is a mistake that somebody wants to know about.
func readFile(path string, flags *flag.FlagSet) (map[string]string, error) {
	text, err := os.ReadFile(path)
	if errors.Is(err, fs.ErrNotExist) {
		return nil, nil
	}
	if err != nil {
		return nil, err
	}
	known, written := map[string]bool{}, map[string]string{}
	flags.VisitAll(func(one *flag.Flag) { known[inCapitals(one)] = true })
	// Some editors on Windows begin a file with this mark.
	for n, line := range strings.Split(strings.TrimPrefix(string(text), "\ufeff"), "\n") {
		line, _, _ = strings.Cut(line, "#")
		if line = strings.TrimSpace(line); line == "" {
			continue
		}
		name, value, says := strings.Cut(line, "=")
		if !says {
			return nil, fmt.Errorf("%s, line %d: there is no = in %q", path, n+1, line)
		}
		if name = strings.TrimSpace(name); !known[name] {
			return nil, fmt.Errorf("%s, line %d: there is no setting called %q", path, n+1, name)
		}
		written[name] = strings.Trim(strings.TrimSpace(value), `"'`)
	}
	return written, nil
}
