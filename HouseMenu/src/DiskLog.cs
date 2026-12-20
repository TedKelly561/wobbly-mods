using System;
using System.IO;
using System.Linq;
using BepInEx.Logging;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// Keeps a copy of every game session's log (everything BepInEx logs once this mod has loaded, from every mod and
    /// Unity) in %LOCALAPPDATA%\WobblyMods\game-logs\session-YYYYMMDD-HHMMSS.log, newest 20 kept.
    ///
    /// Why: BepInEx replaces LogOutput.log every time the game starts, so a test's lines were gone once the game was
    /// started again (test 26 lost the first aquarium's "Fish tank: couldn't load" lines this way).
    /// Steam and Epic sign-in tickets the game logs at startup are replaced with "[removed]" (Core LogScrub, task 612).
    /// Never throws: if the folder can't be written, the game just runs without the copy.
    /// </summary>
    internal sealed class DiskLog : ILogListener
    {
        private const int KeepSessions = 20;
        private readonly object _gate = new object();
        private StreamWriter _writer;

        public static string Folder
        {
            get
            {
                string root = Environment.GetEnvironmentVariable("LOCALAPPDATA");
                if (string.IsNullOrEmpty(root)) root = BepInEx.Paths.BepInExRootPath;
                return Path.Combine(Path.Combine(root, "WobblyMods"), "game-logs");
            }
        }

        public static DiskLog Start()
        {
            try
            {
                string folder = Folder;
                Directory.CreateDirectory(folder);
                Prune(folder);
                string path = Path.Combine(folder, "session-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
                var log = new DiskLog
                {
                    _writer = new StreamWriter(new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true }
                };
                log._writer.WriteLine("Wobbly Life session started " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " (copy of the BepInEx log).");
                BepInEx.Logging.Logger.Listeners.Add(log);
                return log;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void Prune(string folder)
        {
            try
            {
                foreach (FileInfo old in new DirectoryInfo(folder).GetFiles("session-*.log")
                             .OrderByDescending(f => f.Name).Skip(KeepSessions - 1))
                {
                    old.Delete();
                }
            }
            catch (Exception)
            {
                // a file in use or a permissions problem: keep the old ones
            }
        }

        public void LogEvent(object sender, LogEventArgs eventArgs)
        {
            if (eventArgs == null) return;
            lock (_gate)
            {
                if (_writer == null) return;
                try
                {
                    string source = eventArgs.Source != null ? eventArgs.Source.SourceName : "?";
                    // the game logs its Steam sign-in ticket at startup: never copy it to disk (task 612)
                    string message = WobblyMods.Core.LogScrub.Clean(eventArgs.Data != null ? eventArgs.Data.ToString() : "");
                    _writer.WriteLine(DateTime.Now.ToString("HH:mm:ss") + " [" + eventArgs.Level.ToString().PadRight(7) + ":" + source + "] " + message);
                }
                catch (Exception)
                {
                    // disk full or similar: stop copying rather than fail every line
                    try { _writer.Dispose(); } catch (Exception) { }
                    _writer = null;
                }
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_writer == null) return;
                try { _writer.Dispose(); } catch (Exception) { }
                _writer = null;
            }
        }
    }
}
