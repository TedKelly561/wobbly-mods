using System;

namespace WobblyMods.Core
{
    /// <summary>
    /// Guesses, from an object's name alone, whether it is a whole train car (engine, carriage, wagon) and not a
    /// part of one (wheel, door, seat). The game's real train object names are NOT confirmed yet: the in-game scan
    /// (TrainCatfish.Scan) logs them so these words can be corrected after a check on the game PC.
    /// </summary>
    public static class TrainCarNames
    {
        private static readonly string[] CarWords =
            { "train", "locomotive", "carriage", "wagon", "railcar", "rail_car", "boxcar", "caboose", "tender" };

        private static readonly string[] PartWords =
            { "wheel", "bogie", "bogey", "door", "seat", "light", "lamp", "window", "glass", "track", "rail_", "station",
              "signal", "bridge", "coupl", "link", "smoke", "steam", "particle", "collider", "trigger", "audio", "sound",
              "decal", "shadow", "ui", "label", "icon", "sign", "ticket", "stop", "gate", "barrier", "crossing" };

        /// <summary>True if the name looks like a whole train car.</summary>
        public static bool LooksLikeCar(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.Replace("(Clone)", "").Trim().ToLowerInvariant();
            if (n.Length == 0) return false;
            bool car = false;
            foreach (string w in CarWords) if (n.IndexOf(w, StringComparison.Ordinal) >= 0) { car = true; break; }
            if (!car) return false;
            foreach (string w in PartWords) if (n.IndexOf(w, StringComparison.Ordinal) >= 0) return false;
            return true;
        }
    }
}
