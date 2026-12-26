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

        public RealRelay() => Start(0);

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
            try
            {
                _process = Process.Start(new ProcessStartInfo("/usr/bin/env", $"python3 \"{Path.GetFullPath("relay/relay.py")}\" {port} 127.0.0.1") { UseShellExecute = false, RedirectStandardOutput = true });
            }
            catch (System.ComponentModel.Win32Exception)
            {
                Assert.Ignore("The relay needs python3");
            }
            string said = _process.StandardOutput.ReadLine();
            Assert.IsNotNull(said, "the relay has started");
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
