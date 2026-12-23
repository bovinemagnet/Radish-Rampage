using System.IO;
using System.Threading.Tasks;
using RadishRampage.Rules;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>The one unfinished run kept on this device.</summary>
    public static class SavedRun
    {
        private static Task _writing = Task.CompletedTask;

        /// <summary>Where the run is kept. Tests point this somewhere of their own.</summary>
        public static string Folder { get; set; }

        private static string FilePath => Path.Combine(Folder ?? Application.persistentDataPath, "run.save");

        /// <summary>Saves on another thread, so the game does not stutter while the phone writes.</summary>
        public static void Write(Run run)
        {
            // Still busy with the last one? The next save is only seconds away.
            if (!_writing.IsCompleted) return;
            byte[] data = run.Save();
            string path = FilePath;
            _writing = Task.Run(() => TryWrite(path, data));
        }

        /// <summary>Saves before returning. For when the app may be closed at any moment.</summary>
        public static void WriteNow(Run run)
        {
            _writing.Wait();
            TryWrite(FilePath, run.Save());
        }

        public static void Delete()
        {
            _writing.Wait();
            SaveFile.Delete(FilePath);
        }

        /// <summary>Returns null when there is nothing to carry on.</summary>
        public static Run Load(RunContent content)
        {
            _writing.Wait();
            return SaveFile.TryRead(FilePath, out byte[] data) ? Run.Load(content, data) : null;
        }

        internal static void TryWrite(string path, byte[] data)
        {
            try
            {
                SaveFile.Write(path, data);
            }
            catch (IOException problem)
            {
                // A full phone should not stop the game.
                Debug.LogWarning($"{Path.GetFileName(path)} could not be saved: {problem.Message}");
            }
        }
    }
}
