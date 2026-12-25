using System;
using System.Text.RegularExpressions;

namespace WobblyMods.Core
{
    /// <summary>
    /// Removes Steam and Epic sign-in secrets from a log line before the house menu copies it to
    /// %LOCALAPPDATA%\WobblyMods\game-logs (task 612).
    ///
    /// The game logs its own sign-in at startup, for example
    ///   "Generated Ticket: 14000000A1B2..."            (the Steam session ticket)
    ///   "EOSSDKManager.SignIn: authToken: 14000000..."  (the same ticket handed to Epic Online Services)
    /// Anyone holding that text can try to sign in as the player, so it must never land in a kept file.
    ///
    /// Rule: when a line contains a marker (any case), keep everything up to and including the marker
    /// and drop everything after it, putting "[removed]" in its place. Dropping the whole rest of the
    /// line also covers a ticket that runs onto the next line of a multi-line message.
    /// </summary>
    public static class LogScrub
    {
        public const string Removed = "[removed]";

        /// <summary>Text that comes right before a secret in the game's log.</summary>
        public static readonly string[] Markers = { "Generated Ticket", "authToken", "SteamTicket", "Session Ticket", "access_token", "refresh_token", "Bearer " };

        // A long unbroken run of hex digits is a ticket even without a label (e.g. on a continuation line).
        private static readonly Regex HexRun = new Regex("\\b[0-9A-Fa-f]{40,}\\b", RegexOptions.Compiled);

        /// <summary>The line with any secret replaced by "[removed]". Null stays null.</summary>
        public static string Clean(string line)
        {
            if (string.IsNullOrEmpty(line)) return line;

            int cut = -1;
            foreach (string marker in Markers)
            {
                int at = line.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                if (at < 0) continue;
                int end = at + marker.Length;
                if (cut < 0 || end < cut) cut = end;
            }
            if (cut < 0) return HexRun.Replace(line, Removed);

            // keep the "marker:" label so the line still says what happened
            if (cut < line.Length && line[cut] == ':') cut++;
            return line.Substring(0, cut) + " " + Removed;
        }
    }
}
