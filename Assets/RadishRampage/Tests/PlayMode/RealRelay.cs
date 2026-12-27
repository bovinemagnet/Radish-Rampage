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
        // What /usr/bin/env says when there is no Go.
        private const int NoSuchProgram = 127;

        private static string _program;

        private readonly string _limits;
        private Process _process;

        /// <param name="speed">How many bytes a second go each way, if it should be slower than usual.</param>
        public RealRelay(int speed = 0)
        {
            _program ??= Build();
            _limits = speed == 0 ? "" : $"-speed {speed} -burst 1 ";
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

        private static string Build()
        {
            string program = Path.GetFullPath("Temp/relay");
            var go = new ProcessStartInfo("/usr/bin/env", $"go build -buildvcs=false -o \"{program}\" .") { WorkingDirectory = Path.GetFullPath("relay"), UseShellExecute = false };
            // An editor that was not started from a terminal does not look here.
            go.Environment["PATH"] += ":/opt/homebrew/bin:/usr/local/go/bin:/usr/local/bin";
            using Process build = Process.Start(go);
            build.WaitForExit();
            if (build.ExitCode == NoSuchProgram) Assert.Ignore("The relay needs Go");
            Assert.AreEqual(0, build.ExitCode, "The relay cannot be built");
            return program;
        }

        private void Start(int port)
        {
            _process = Process.Start(new ProcessStartInfo(_program, $"{_limits}-port {port} -ip 127.0.0.1") { UseShellExecute = false, RedirectStandardOutput = true });
            string said = _process.StandardOutput.ReadLine();
            Assert.IsNotNull(said, "The relay has not started");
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
