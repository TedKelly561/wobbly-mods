using System;
using System.IO;
using UnityEngine;
using WobblyMods.Core;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// Saves the house and the build by themselves every couple of minutes, so a crash or a closed game doesn't
    /// lose what Skylar made. The rules are in Core/AutoSaver.cs. Where it writes: slot 0, which the menu never
    /// uses: WobblyHouse\house0.txt (things placed with the menu) and WobblyBuilds\build0.txt (blocks), with the
    /// last 10 kept as house0.bak1 (newest) to .bak10. The numbered slots Skylar saves to are never touched.
    /// To get the house autosave back: Load house > Autosave (see Restore). That never touches slots 1 to 3.
    /// Nothing here can throw into the game: every step is caught and logged.
    /// </summary>
    internal static class AutoSave
    {
        private const double IntervalSeconds = 120;
        private const int Generations = 10;

        private static readonly AutoSaver House = new AutoSaver(IntervalSeconds, Generations);
        private static readonly AutoSaver Blocks = new AutoSaver(IntervalSeconds, Generations);
        private static bool _seeded;
        private static string _lastHouseError, _lastBlocksError;

        /// <summary>Where the house standing right before "Load autosave" is kept (slot 9: the menu has only 1 to 3, the autosave is 0).</summary>
        private const int BeforeRestoreSlot = 9;

        /// <summary>Is there a house autosave to load?</summary>
        public static bool Exists()
        {
            return HouseSave.SlotExists(0);
        }

        /// <summary>
        /// Loads the house autosave (slot 0). Loading replaces what's placed now, so first the house standing now is
        /// saved to slot 9 (kept with 3 older copies): a press by accident loses nothing. If that copy can't be
        /// written, nothing is loaded and nothing is removed.
        /// </summary>
        public static string Restore(int playerIndex, UndoStack undo)
        {
            if (!HouseSave.SlotExists(0)) return "There is no autosave yet.";
            try
            {
                HouseLayout now = GameBindings.Snapshot();
                if (now.Items.Count > 0)
                {
                    string path = HouseSave.SlotPath(BeforeRestoreSlot);
                    SaveFiles.WriteWithBackups(path, now.Save() + "# placed-as-given\n", 3);
                    Plugin.Log.LogInfo("Autosave: kept the house standing now (" + now.Items.Count + " things) in " + path + " before loading the autosave.");
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Autosave: couldn't keep the current house before loading the autosave, so nothing was loaded: " + e);
                return "Couldn't keep your house safe first, so nothing was changed.";
            }
            try
            {
                return HouseSave.Load(0, playerIndex, undo);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Autosave: loading the autosave failed: " + e);
                return "Couldn't load the autosave. Your house before it is kept in a backup file.";
            }
        }

        public static void Tick(float now)
        {
            try
            {
                if (House.Due(now)) CheckHouse(now);
                if (Blocks.Due(now)) CheckBlocks(now);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Autosave: " + e.Message);
            }
        }

        private static void CheckHouse(double now)
        {
            string path = HouseSave.SlotPath(0);
            if (!_seeded)
            {
                try
                {
                    // How big the last autosave was, so a house that is still being put back after a load isn't mistaken for a small one.
                    if (File.Exists(path))
                    {
                        int items = 0;
                        foreach (string line in File.ReadAllText(path).Split('\n'))
                        {
                            if (line.StartsWith("item ", StringComparison.Ordinal)) items++;
                        }
                        House.Seed(items);
                    }
                    _seeded = true; // only once it worked, so a hiccup at start is tried again next round
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Autosave: couldn't read the last house autosave: " + e.Message);
                }
            }
            HouseLayout layout = GameBindings.Snapshot();
            string text = layout.Items.Count == 0 ? null : layout.Save() + "# placed-as-given\n";
            Report("house", House.Offer(now, path, text, layout.Items.Count), House, path, layout.Items.Count, ref _lastHouseError);
        }

        private static void CheckBlocks(double now)
        {
            Build.BuildWorld world = Build.BuildWorld.Instance;
            if (world == null) return;
            int count;
            string text = world.AutoSaveText(out count);
            string path = Build.BuildWorld.SlotPath(0);
            Report("build", Blocks.Offer(now, path, text, count), Blocks, path, count, ref _lastBlocksError);
        }

        private static void Report(string what, AutoSaveResult r, AutoSaver saver, string path, int count, ref string lastError)
        {
            if (r == AutoSaveResult.Saved)
            {
                Plugin.Log.LogInfo("Autosave: " + what + " (" + count + ") saved to " + path + ".");
                lastError = null;
            }
            else if (r == AutoSaveResult.Held)
            {
                Plugin.Log.LogInfo("Autosave: " + what + " has far fewer things than the last autosave (" + count + "); waiting until it has looked the same for a few rounds before replacing it.");
            }
            else if (r == AutoSaveResult.Failed && saver.LastError != lastError)
            {
                lastError = saver.LastError; // log a new problem once, not every round
                Plugin.Log.LogWarning("Autosave: couldn't save the " + what + " to " + path + ": " + saver.LastError + ". The earlier autosave is untouched.");
            }
        }
    }
}
