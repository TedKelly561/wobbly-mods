using System;
using UnityEngine;
using WobblyMods.Core;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// Giant / Tiny / Normal size for each local player (Fun page).
    ///
    /// STATUS: DRAFT, NOT BUILT, NOT TRIED IN GAME. Nothing here is known to work on the real ragdoll.
    /// The facts it depends on are listed in docs/research/player-size-open-questions.md and must be checked on
    /// ROADWS3 with the decompiled game before this ships (hub task 527).
    ///
    /// How it is kept safe:
    ///  - Nothing happens unless the Giant/Tiny switch in the config is on ("Fun" / "EnablePlayerSize", default false).
    ///  - It prefers a size setter the game itself has (probed by name, logged once). Only if none is found, and
    ///    only if the second switch ("UseTransformFallback", default false) is on, does it scale the character's
    ///    transform, which is the part that may break the ragdoll joints.
    ///  - The original scale is remembered per character and put back by Normal size, when the character is
    ///    replaced (respawn), and when the plugin is destroyed.
    ///  - Any error is logged once, the size is put back, and that player's sizing is switched off.
    /// </summary>
    internal static class PlayerSize
    {
        private sealed class State
        {
            public Component Character;
            public Transform Root;
            public Vector3 OriginalScale;
            public float Factor = PlayerSizes.Normal;
            public string GameSetter; // name of the game's own setter, if one was found
            public bool Failed;
        }

        // Names to look for on the character. These are GUESSES, not seen in the game. Probing is harmless:
        // GameReflection returns null when a method does not exist.
        private static readonly string[] SetterGuesses = { "SetPlayerScale", "SetCharacterScale", "SetScale" };

        private static readonly State[] States = new State[8];
        private static BepInEx.Configuration.ConfigEntry<bool> _enabled;
        private static BepInEx.Configuration.ConfigEntry<bool> _fallback;

        public static void Init(BepInEx.Configuration.ConfigFile config)
        {
            _enabled = config.Bind("Fun", "EnablePlayerSize", false,
                "Turns on the Giant, Tiny and Normal size buttons. Off until they have been checked in game.");
            _fallback = config.Bind("Fun", "UseTransformFallback", false,
                "Only if the game has no size call of its own: scale the character's transform. May break the ragdoll; test first.");
        }

        /// <summary>The Fun page buttons call this. Returns the status line for the player.</summary>
        public static string Set(int player, float factor)
        {
            factor = PlayerSizes.Clamp(factor);
            if (_enabled == null || !_enabled.Value)
                return "Size buttons are switched off until they have been tested in game.";

            int i = player & 7;
            State s = States[i];
            try
            {
                Component character = CharacterOf(player);
                if (character == null) return "Can't find your character yet.";

                if (s == null || s.Character != character)
                {
                    if (s != null) Restore(s); // the old one may still be alive: put it back before forgetting it
                    // New character (first use, or after a respawn): the old record no longer applies.
                    s = new State { Character = character, Root = character.transform, OriginalScale = character.transform.localScale };
                    States[i] = s;
                }
                if (s.Failed) return "Size is switched off for you after an error (see the log).";
                if (PlayerSizes.IsNormal(factor) && PlayerSizes.IsNormal(s.Factor)) return "You are already normal size.";

                if (!Apply(s, factor))
                    return "This game version has no size call I can use yet.";
                s.Factor = factor;
                Plugin.Log.LogInfo("PlayerSize: player " + (player + 1) + " is now " + factor.ToString("0.00") + "x.");
                return PlayerSizes.IsNormal(factor) ? "Back to normal size." : (factor > 1f ? "Giant!" : "Tiny!");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("PlayerSize: player " + (player + 1) + " failed, putting size back: " + e);
                if (s != null) { s.Failed = true; Restore(s); }
                return "Size didn't work, so you're back to normal.";
            }
        }

        private static bool Apply(State s, float factor)
        {
            foreach (string name in SetterGuesses)
            {
                // One-argument call by name; CallWith says false when no such method exists.
                if (GameReflection.CallWith(s.Character, name, factor))
                {
                    s.GameSetter = name;
                    return true;
                }
            }
            if (_fallback == null || !_fallback.Value) return false;
            if (s.Root == null) return false;
            s.Root.localScale = s.OriginalScale * factor;
            return true;
        }

        private static void Restore(State s)
        {
            try
            {
                // A destroyed character component can leave its transform alive, so the transform is still put back.
                if (s.GameSetter != null && s.Character != null)
                {
                    if (!GameReflection.CallWith(s.Character, s.GameSetter, PlayerSizes.Normal))
                    {
                        Plugin.Log.LogWarning("PlayerSize: the game's size call failed while putting size back; trying the transform.");
                        if (s.Root != null) s.Root.localScale = s.OriginalScale;
                    }
                }
                else if (s.Root != null) s.Root.localScale = s.OriginalScale;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("PlayerSize: could not put size back: " + e.Message);
            }
            s.Factor = PlayerSizes.Normal;
        }

        /// <summary>Call every frame (Plugin.Update): forgets a size when the character was replaced by a respawn.</summary>
        public static void Tick()
        {
            for (int i = 0; i < States.Length; i++)
            {
                State s = States[i];
                if (s == null || s.Character != null) continue;
                // Unity says the old character is destroyed: the new one starts at normal size.
                Restore(s);
                States[i] = null;
                Plugin.Log.LogInfo("PlayerSize: player " + (i + 1) + "'s character was replaced; size reset.");
            }
        }

        /// <summary>Plugin.OnDestroy calls this so nobody is left giant or tiny.</summary>
        public static void RestoreAll()
        {
            for (int i = 0; i < States.Length; i++)
            {
                if (States[i] != null) Restore(States[i]);
                States[i] = null;
            }
        }

        private static Component CharacterOf(int player)
        {
            var locals = GameReflection.LocalPlayerControllers();
            if (player < 0 || player >= locals.Count) return null;
            return (GameReflection.Call(locals[player], "GetPlayerCharacter")
                    ?? GameReflection.Get(locals[player], "playerCharacter")) as Component;
        }
    }
}
