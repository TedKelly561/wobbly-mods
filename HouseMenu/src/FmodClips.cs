using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// Plays a sound FILE (WAV) through the game's FMOD core system, by reflection like <see cref="FmodSounds"/>
    /// (no FMOD DLL reference). Needed because Wobbly Life has Unity audio switched off, so AudioSource is silent.
    /// Plays 2D on this PC, so every local player hears it (it does not follow the acting player).
    ///
    /// NOT TESTED IN GAME: written against FMOD's C# API (RuntimeManager.CoreSystem, System.createSound,
    /// System.playSound, Channel.setVolume/stop). Any failure is logged once and TryPlay returns false, so the
    /// caller falls back. Nothing here throws into the game.
    /// </summary>
    internal static class FmodClips
    {
        private const int Mode2DLoopOffSample = 0x1 | 0x8 | 0x100; // LOOP_OFF | _2D | CREATESAMPLE

        private static bool _tried;
        private static bool _ready;
        private static object _core;
        private static MethodInfo _createSound;
        private static MethodInfo _playSound;
        private static Type _modeType;
        private static Type _channelGroupType;
        private static readonly Dictionary<string, object> Sounds = new Dictionary<string, object>();
        private static object _channel;

        public static bool TryPlay(string path, float volume)
        {
            try
            {
                if (!_tried) { _tried = true; _ready = Setup(); }
                if (!_ready) return false;
                Stop();

                object sound;
                if (!Sounds.TryGetValue(path, out sound))
                {
                    var args = new object[] { path, Enum.ToObject(_modeType, Mode2DLoopOffSample), OutValue(_createSound, 2) };
                    object result = _createSound.Invoke(_core, args);
                    if (!IsOk(result))
                    {
                        Plugin.Log.LogWarning("Tile voice (FMOD): createSound failed for " + Path.GetFileName(path) + ": " + result);
                        Sounds[path] = null;
                        return false;
                    }
                    sound = args[2];
                    Sounds[path] = sound;
                }
                if (sound == null) return false;

                var play = new object[] { sound, (_channelGroupType.IsValueType ? Activator.CreateInstance(_channelGroupType) : null), false, OutValue(_playSound, 3) };
                object played = _playSound.Invoke(_core, play);
                if (!IsOk(played))
                {
                    Plugin.Log.LogWarning("Tile voice (FMOD): playSound failed: " + played);
                    return false;
                }
                _channel = play[3];
                MethodInfo setVolume = _channel.GetType().GetMethod("setVolume", new[] { typeof(float) });
                try { if (setVolume != null) setVolume.Invoke(_channel, new object[] { volume }); }
                catch (Exception) { } // already playing: keep going at the clip's own volume
                return true;
            }
            catch (Exception e)
            {
                Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                Plugin.Log.LogWarning("Tile voice (FMOD) switched off: " + inner.GetType().Name + ": " + inner.Message);
                _ready = false;
                return false;
            }
        }

        public static void Stop()
        {
            if (_channel == null) return;
            try
            {
                MethodInfo stop = _channel.GetType().GetMethod("stop", Type.EmptyTypes);
                if (stop != null) stop.Invoke(_channel, null);
            }
            catch (Exception) { }
            _channel = null;
        }

        private static bool Setup()
        {
            Type runtime = GameReflection.FindType("FMODUnity.RuntimeManager");
            if (runtime == null) { Plugin.Log.LogWarning("Tile voice (FMOD): RuntimeManager not found."); return false; }
            PropertyInfo prop = runtime.GetProperty("CoreSystem", BindingFlags.Public | BindingFlags.Static);
            _core = prop != null ? prop.GetValue(null, null) : null;
            if (_core == null) { Plugin.Log.LogWarning("Tile voice (FMOD): CoreSystem not available."); return false; }

            Type sys = _core.GetType();
            _createSound = sys.GetMethods().FirstOrDefault(m =>
            {
                ParameterInfo[] p = m.Name == "createSound" ? m.GetParameters() : null;
                return p != null && p.Length == 3 && p[0].ParameterType == typeof(string) && p[1].ParameterType.Name == "MODE";
            });
            _playSound = sys.GetMethods().FirstOrDefault(m =>
            {
                ParameterInfo[] p = m.Name == "playSound" ? m.GetParameters() : null;
                return p != null && p.Length == 4 && p[2].ParameterType == typeof(bool);
            });
            if (_createSound == null || _playSound == null)
            {
                Plugin.Log.LogWarning("Tile voice (FMOD): createSound/playSound not found.");
                return false;
            }
            _modeType = _createSound.GetParameters()[1].ParameterType;
            _channelGroupType = _playSound.GetParameters()[1].ParameterType;
            Plugin.Log.LogInfo("Tile voice (FMOD): ready.");
            return true;
        }

        /// <summary>A starting value for an out parameter (FMOD's Sound and Channel are structs).</summary>
        private static object OutValue(MethodInfo method, int index)
        {
            Type t = method.GetParameters()[index].ParameterType.GetElementType();
            return t != null && t.IsValueType ? Activator.CreateInstance(t) : null;
        }

        private static bool IsOk(object result)
        {
            return result != null && result.ToString() == "OK";
        }
    }
}
