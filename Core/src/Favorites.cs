using System;
using System.Collections.Generic;
using System.Text;

namespace WobblyMods.Core
{
    /// <summary>
    /// One player's starred pieces: a short list of catalog ids, kept in the order they were starred.
    /// Pure C# (no Unity), so it is unit-tested. The mod saves <see cref="Serialize"/> to a file per player
    /// and reads it back with <see cref="Parse"/>; ids the catalog no longer knows are dropped on load.
    /// </summary>
    public sealed class Favorites
    {
        /// <summary>Most pieces one player can star (keeps the Favorites page to a few rows of tiles).</summary>
        public const int DefaultMax = 12;

        private readonly List<string> _ids = new List<string>();
        private readonly int _max;

        public Favorites(int max = DefaultMax)
        {
            _max = max < 1 ? 1 : max;
        }

        public int Max
        {
            get { return _max; }
        }

        public int Count
        {
            get { return _ids.Count; }
        }

        public bool IsFull
        {
            get { return _ids.Count >= _max; }
        }

        /// <summary>The starred ids, oldest star first. A copy: changing it changes nothing here.</summary>
        public IList<string> Ids
        {
            get { return _ids.ToArray(); }
        }

        public bool Contains(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && _ids.Contains(id.Trim());
        }

        /// <summary>Stars a piece. False (and nothing changes) if the id is empty, starts with '#', has a line break, is already starred, or the list is full.</summary>
        public bool Add(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || Contains(id) || IsFull) return false;
            string clean = id.Trim();
            // An id that starts with '#' or spans lines would not survive Serialize then Parse.
            if (clean[0] == '#' || clean.IndexOf('\n') >= 0 || clean.IndexOf('\r') >= 0) return false;
            _ids.Add(clean);
            return true;
        }

        /// <summary>Takes a star off. False if it wasn't starred.</summary>
        public bool Remove(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && _ids.Remove(id.Trim());
        }

        /// <summary>Stars the piece if it isn't starred, otherwise unstars it. Returns true if it is starred afterwards.</summary>
        public bool Toggle(string id)
        {
            if (Contains(id))
            {
                Remove(id);
                return false;
            }
            return Add(id);
        }

        /// <summary>One id per line.</summary>
        public string Serialize()
        {
            var sb = new StringBuilder();
            foreach (string id in _ids) sb.Append(id).Append('\n');
            return sb.ToString();
        }

        /// <summary>
        /// Reads a saved list. Blank lines, '#' comment lines and repeats are skipped; ids that
        /// <paramref name="isKnown"/> rejects (a piece taken out of the catalog) are dropped; extra lines past the limit are ignored.
        /// Never throws: null text gives an empty list.
        /// </summary>
        public static Favorites Parse(string text, Func<string, bool> isKnown = null, int max = DefaultMax)
        {
            var result = new Favorites(max);
            if (string.IsNullOrEmpty(text)) return result;
            foreach (string raw in text.Split('\n'))
            {
                string id = raw.Trim();
                if (id.Length == 0 || id[0] == '#') continue;
                if (isKnown != null && !isKnown(id)) continue;
                result.Add(id);
            }
            return result;
        }
    }
}
