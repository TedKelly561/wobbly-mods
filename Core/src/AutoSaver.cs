using System;
using System.IO;

namespace WobblyMods.Core
{
    /// <summary>What one autosave check did.</summary>
    public enum AutoSaveResult
    {
        /// <summary>Too soon since the last check; nothing looked at.</summary>
        NotDue,
        /// <summary>Nothing is placed: an autosave is never replaced by an empty house.</summary>
        Empty,
        /// <summary>Same as what is already saved; nothing written.</summary>
        Unchanged,
        /// <summary>Far fewer things than last time: waited a round, in case a load is still putting things back.</summary>
        Held,
        /// <summary>Written (the one before it kept as .bak1, .bak2...).</summary>
        Saved,
        /// <summary>Couldn't write. The old autosave is untouched. Tried again next round.</summary>
        Failed
    }

    /// <summary>
    /// Saves a house by itself every so often, to a file of its own (never one of the numbered slots Skylar
    /// saves to by hand). Pure C#, no Unity, so it is unit-tested. The rules that keep her house safe:
    /// - it only writes when something changed, and never writes an empty house;
    /// - a sudden drop to under three quarters of the things last saved is held until it has looked exactly the same for
    ///   <see cref="HoldRounds"/> checks in a row (a house still being put back after a load looks small and keeps
    ///   growing; this is not a guarantee against a load that stalls for minutes, which is why 10 backups are kept);
    /// - writing goes through <see cref="SaveFiles.WriteWithBackups"/>, so a power cut can't leave half a file and
    ///   the last several autosaves are kept;
    /// - any error is caught and kept in <see cref="LastError"/>; the game is never interrupted.
    /// </summary>
    public sealed class AutoSaver
    {
        private readonly double _interval;
        private readonly int _generations;
        private double _nextCheck;
        private string _lastText;
        private int _lastCount;
        private string _heldText;
        private int _heldSeen;

        /// <summary>How many checks in a row a much smaller house must look exactly the same before it is believed.</summary>
        public const int HoldRounds = 3;

        /// <param name="intervalSeconds">Time between checks.</param>
        /// <param name="generations">How many older autosaves to keep (.bak1 is newest).</param>
        public AutoSaver(double intervalSeconds, int generations)
        {
            if (intervalSeconds <= 0) throw new ArgumentOutOfRangeException("intervalSeconds");
            if (generations < 1) throw new ArgumentOutOfRangeException("generations");
            _interval = intervalSeconds;
            _generations = generations;
            _nextCheck = intervalSeconds;
        }

        /// <summary>The error from the last failed write, or null.</summary>
        public string LastError { get; private set; }

        /// <summary>How many things the last autosave held.</summary>
        public int LastCount
        {
            get { return _lastCount; }
        }

        /// <summary>Tells the saver how many things the autosave already on disk holds (so a half-loaded house is held back).</summary>
        public void Seed(int countOnDisk)
        {
            if (_lastCount == 0) _lastCount = Math.Max(0, countOnDisk);
        }

        /// <summary>True when it is time to look (so the caller only builds the text then).</summary>
        public bool Due(double now)
        {
            return now >= _nextCheck;
        }

        /// <summary>
        /// Counts the "item ..." lines of a saved house: what is really in the text. Use this, not the number of
        /// things in memory: HouseLayout.Save() leaves out an item whose id has a space in it, so the two can differ.
        /// </summary>
        public static int CountItems(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int n = 0;
            foreach (string line in text.Split('\n'))
            {
                if (line.StartsWith("item ", StringComparison.Ordinal)) n++;
            }
            return n;
        }

        /// <summary>Counts the things in a house file (lines that aren't blank or # comments).</summary>
        public static int CountLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int n = 0;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length > 0 && line[0] != '#') n++;
            }
            return n;
        }

        /// <summary>The copy kept of the autosave as it was before a much smaller house replaced it (a stalled load can look like a real delete).</summary>
        public static string BiggerPath(string path)
        {
            return path + ".bigger";
        }

        private static void KeepBigger(string path)
        {
            try
            {
                if (File.Exists(path)) File.Copy(path, BiggerPath(path), true);
            }
            catch (Exception)
            {
                // Only an extra copy; the normal backups still happen.
            }
        }

        /// <summary>
        /// One check. Call when <see cref="Due"/>; text is the house as it is now (null or empty = nothing placed),
        /// count how many things it holds, path the autosave file.
        /// </summary>
        public AutoSaveResult Offer(double now, string path, string text, int count)
        {
            if (now < _nextCheck) return AutoSaveResult.NotDue;
            _nextCheck = now + _interval;

            if (string.IsNullOrEmpty(text) || count <= 0)
            {
                _heldText = null;
                _heldSeen = 0;
                return AutoSaveResult.Empty;
            }
            if (text == _lastText)
            {
                _heldText = null;
                _heldSeen = 0;
                return AutoSaveResult.Unchanged;
            }
            if (_lastCount >= 4 && count * 4 < _lastCount * 3)
            {
                if (text != _heldText)
                {
                    _heldText = text;
                    _heldSeen = 1;
                }
                else
                {
                    _heldSeen++;
                }
                if (_heldSeen < HoldRounds) return AutoSaveResult.Held; // unchanged for HoldRounds checks: things really were deleted
                KeepBigger(path);
            }

            try
            {
                SaveFiles.WriteWithBackups(path, text, _generations);
            }
            catch (Exception e)
            {
                LastError = e.Message;
                return AutoSaveResult.Failed;
            }
            LastError = null;
            _heldText = null;
            _heldSeen = 0;
            _lastText = text;
            _lastCount = count;
            return AutoSaveResult.Saved;
        }
    }
}
