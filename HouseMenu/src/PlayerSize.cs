using System;
using System.Collections.Generic;
using UnityEngine;
using WobblyMods.Core;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// Giant / Tiny / Normal size for each local player (Fun page).
    ///
    /// What the decompiled game showed (Game.dll, read by the "fun features" thread, Dec 26):
    ///  - The game has NO size call of its own, so this scales the character's transform itself.
    ///  - The lstwoMODS PlayerScaleManager sets one root's localScale before the character spawns, then multiplies
    ///    positionSpring, positionDamper and maximumForce of the ragdoll's joint drives by the same factor. It
    ///    changes no mass and no joint anchors. This file does the same, but on the live joints.
    ///  - Respawn destroys the character and makes a new one, so a runtime size is lost: Tick forgets it.
    ///  - Size is not networked by default, so other players do not see it.
    ///
    /// STATUS: built on ROADWS3 as part of the combined branch, but NOT tried in game. Off by default
    /// (config "Fun" / "EnablePlayerSize"). Scaling a live ragdoll (rather than before spawn) is unproven.
    ///
    /// Safety: the original scale and every joint drive are remembered per character and put back by Normal size,
    /// when the character is replaced, and when the plugin is destroyed. An error is logged once, the size is put
    /// back, and that player's sizing is switched off.
    /// A costume is parented with SetParent(bone, true), which keeps its world scale: pick the size, then dress.
    /// </summary>
    internal static class PlayerSize
    {
        private sealed class JointRecord
        {
            public ConfigurableJoint Joint;
            public JointDrive X, YZ, Slerp;
        }

        private sealed class State
        {
            public Component Character;
            public Transform Root;
            public Vector3 OriginalScale;
            public List<JointRecord> Joints = new List<JointRecord>();
            public float Factor = PlayerSizes.Normal;
            public bool Failed;
        }

        private static readonly State[] States = new State[8];
        private static BepInEx.Configuration.ConfigEntry<bool> _enabled;

        public static void Init(BepInEx.Configuration.ConfigFile config)
        {
            _enabled = config.Bind("Fun", "EnablePlayerSize", false,
                "Turns on the Giant, Tiny and Normal size buttons. Off until they have been checked in game.");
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
                    s = Remember(character);
                    States[i] = s;
                }
                if (s.Failed) return "Size is switched off for you after an error (see the log).";
                if (PlayerSizes.IsNormal(factor) && PlayerSizes.IsNormal(s.Factor)) return "You are already normal size.";

                Apply(s, factor);
                Plugin.Log.LogInfo("PlayerSize: player " + (player + 1) + " is now " + factor.ToString("0.00") + "x ("
                                   + s.Joints.Count + " joints).");
                return PlayerSizes.IsNormal(factor) ? "Back to normal size." : (factor > 1f ? "Giant!" : "Tiny!");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("PlayerSize: player " + (player + 1) + " failed, putting size back: " + e);
                if (s != null) { s.Failed = true; Restore(s); }
                return "Size didn't work, so you're back to normal.";
            }
        }

        private static State Remember(Component character)
        {
            var s = new State { Character = character, Root = character.transform, OriginalScale = character.transform.localScale };
            foreach (ConfigurableJoint j in character.GetComponentsInChildren<ConfigurableJoint>(true))
                s.Joints.Add(new JointRecord { Joint = j, X = j.angularXDrive, YZ = j.angularYZDrive, Slerp = j.slerpDrive });
            return s;
        }

        private static void Apply(State s, float factor)
        {
            s.Root.localScale = s.OriginalScale * factor;
            // Same as the mod pack: spring, damper and maximum force all follow the size.
            foreach (JointRecord r in s.Joints)
            {
                if (r.Joint == null) continue;
                r.Joint.angularXDrive = Scaled(r.X, factor);
                r.Joint.angularYZDrive = Scaled(r.YZ, factor);
                r.Joint.slerpDrive = Scaled(r.Slerp, factor);
            }
            s.Factor = factor;
        }

        private static JointDrive Scaled(JointDrive d, float factor)
        {
            d.positionSpring *= factor;
            d.positionDamper *= factor;
            d.maximumForce *= factor;
            return d;
        }

        private static void Restore(State s)
        {
            try
            {
                // A destroyed character component can leave its transform alive, so the transform is still put back.
                if (s.Root != null) s.Root.localScale = s.OriginalScale;
                foreach (JointRecord r in s.Joints)
                {
                    if (r.Joint == null) continue;
                    r.Joint.angularXDrive = r.X;
                    r.Joint.angularYZDrive = r.YZ;
                    r.Joint.slerpDrive = r.Slerp;
                }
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
                // The game destroys the character on respawn and spawns a new one at normal size.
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
