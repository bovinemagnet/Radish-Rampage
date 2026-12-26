#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;

namespace RadishRampage.Tests
{
    /// <summary>The very relay that a family would run, on this machine only.</summary>
    public sealed class RealRelay : IDisposable
    {
        private Process _process;

        // What /usr/bin/env says when there is no python3.
        private const int NoSuchProgram = 127;

        private readonly string _program;

        /// <param name="speed">How many bytes a second go each way, if it should be slower than usual.</param>
        public RealRelay(int speed = 0)
        {
            string file = Path.GetFullPath("relay/relay.py");
            _program = speed == 0 ? $"\"{file}\""
                : $"-c \"import sys, asyncio, functools; sys.path.insert(0, '{Path.GetDirectoryName(file)}'); import relay; relay.Relay = functools.partial(relay.Relay, speed={speed}, burst=1); asyncio.run(relay.main())\"";
            Start(0);
        }

        public int Port { get; private set; }

        public Relay Address => new Relay("127.0.0.1", Port);

        /// <summary>It forgets everything, and every line breaks.</summary>
        public void Restart()
        {
            Stop();
            Start(Port);
        }

        public void Dispose() => Stop();

        private void Start(int port)
        {
            _process = Process.Start(new ProcessStartInfo("/usr/bin/env", $"python3 {_program} {port} 127.0.0.1") { UseShellExecute = false, RedirectStandardOutput = true });
            string said = _process.StandardOutput.ReadLine();
            if (said == null)
            {
                _process.WaitForExit();
                if (_process.ExitCode == NoSuchProgram) Assert.Ignore("The relay needs python3");
                Assert.Fail("The relay has not started");
            }
            Port = int.Parse(said.Substring(said.LastIndexOf(' ') + 1));
        }

        private void Stop()
        {
            if (_process == null) return;
            if (!_process.HasExited) _process.Kill();
            _process.WaitForExit();
            _process.Dispose();
            _process = null;
        }
    }
}
#endif
