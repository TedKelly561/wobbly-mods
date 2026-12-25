using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WobblyMods.Core;
using Object = UnityEngine.Object;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// Says a tile's name aloud when focus rests on it, for players who can't read yet.
    /// Clips are pre-made spoken WAV files named after the label (see <see cref="TileVoiceNames.Slug"/>) in
    /// BepInEx/plugins/WobblyMods/voice/. A tile with no clip is simply silent. Made by tools/voice/.
    ///
    /// NOT TESTED IN GAME. Wobbly Life has Unity audio switched off (it uses FMOD), so clips go through the
    /// game's FMOD first (<see cref="FmodClips"/>, 2D, every local player hears it) and Unity's AudioSource is only the
    /// fallback. Nothing here ever throws into the game.
    /// Turn off with the config entry [Sounds] TileVoice = false.
    /// </summary>
    internal static class TileVoice
    {
        private static bool _enabled;
        private static float _volume = 0.9f;
        private static bool _broken;
        private static string _folder;
        private static readonly TileSpeakGate Gate = new TileSpeakGate(0.3f);
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
        private static readonly HashSet<string> Missing = new HashSet<string>();
        private static GameObject _host;
        private static AudioSource _source;
        private static bool _namesWritten;
        private static float _checkAt = -1f;
        private static bool _checked;

        public static void Init(bool enabled, float volume)
        {
            _enabled = enabled;
            _volume = Mathf.Clamp01(volume);
            try
            {
                _folder = Path.Combine(Path.Combine(BepInEx.Paths.PluginPath, "WobblyMods"), "voice");
            }
            catch (Exception e)
            {
                _broken = true;
                Plugin.Log.LogWarning("Tile voice off: " + e.Message);
            }
            if (!_enabled) Plugin.Log.LogInfo("Tile voice is off (config).");
        }

        public static void Attach(PlayerSession session)
        {
            try
            {
                MenuModel menu = session.Menu;
                menu.Feedback += (feedback, picked) => OnFeedback(feedback, menu);
                WriteNamesOnce(session);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Tile voice couldn't attach: " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static void OnFeedback(MenuFeedback feedback, MenuModel menu)
        {
            if (!_enabled || _broken) return;
            try
            {
            float now = Time.unscaledTime;
            switch (feedback)
            {
                case MenuFeedback.Moved:
                case MenuFeedback.TabChanged:
                case MenuFeedback.PageOpened:
                case MenuFeedback.PageBack:
                    // The menu's focused tile: the menu updates it before raising these (also after a page opens or closes).
                    MenuItem item = menu.FocusedItem;
                    Gate.Focus(item != null ? item.Label : null, now);
                    break;
                case MenuFeedback.Closed:
                case MenuFeedback.Selected:
                    Gate.Cancel();
                    Stop();
                    break;
            }
            }
            catch (Exception e)
            {
                _broken = true;
                Plugin.Log.LogWarning("Tile voice switched off: " + e.GetType().Name + ": " + e.Message);
            }
        }

        /// <summary>Call every frame (from Plugin.Update).</summary>
        public static void Tick()
        {
            if (!_enabled || _broken) return;
            try
            {
                CheckAudio();
                string label = Gate.Tick(Time.unscaledTime);
                if (label != null) Speak(label);
            }
            catch (Exception e)
            {
                _broken = true;
                Plugin.Log.LogWarning("Tile voice switched off: " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static void Speak(string label)
        {
            string slug = TileVoiceNames.Slug(label);
            if (slug.Length == 0 || Missing.Contains(slug)) return;
            string file = Path.Combine(_folder, slug + ".wav");
            if (!File.Exists(file)) { Missing.Add(slug); return; }
            // The game's own FMOD first: Unity audio is switched off in Wobbly Life.
            if (FmodClips.TryPlay(file, _volume)) return;
            AudioClip clip;
            if (!Cache.TryGetValue(slug, out clip))
            {
                clip = Load(file);
                if (clip == null) { Missing.Add(slug); return; }
                Cache[slug] = clip;
            }
            if (!EnsureSource()) return;
            _source.Stop();
            _source.clip = clip;
            _source.volume = _volume;
            _source.Play();
            if (_checkAt < 0f) _checkAt = Time.unscaledTime + 0.05f;
        }

        private static void Stop()
        {
            FmodClips.Stop();
            try { if (_source != null) _source.Stop(); } catch (Exception) { }
        }

        private static bool EnsureSource()
        {
            if (_source != null) return true;
            _host = new GameObject("WobblyMods.TileVoice");
            Object.DontDestroyOnLoad(_host);
            _source = _host.AddComponent<AudioSource>();
            _source.spatialBlend = 0f; // 2D
            if (Object.FindObjectOfType<AudioListener>() == null) _host.AddComponent<AudioListener>();
            return true;
        }

        private static void CheckAudio()
        {
            if (_checked || _checkAt < 0f || Time.unscaledTime < _checkAt) return;
            _checked = true;
            bool playing = _source != null && (_source.isPlaying || _source.timeSamples > 0);
            if (playing) Plugin.Log.LogInfo("Tile voice: Unity audio works.");
            else Plugin.Log.LogWarning("Tile voice: Unity audio seems off in this game (it uses FMOD); tile names will be silent until FMOD playback is added.");
        }

        /// <summary>Reads a PCM 16-bit WAV (mono or stereo). Returns null if missing or not that format.</summary>
        private static AudioClip Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                byte[] b = File.ReadAllBytes(path);
                if (b.Length < 44 || b[0] != 'R' || b[1] != 'I' || b[2] != 'F' || b[3] != 'F' || b[8] != 'W' || b[9] != 'A' || b[10] != 'V' || b[11] != 'E') return null;
                int fmtLen = 0, channels = 0, rate = 0, bits = 0, format = 0, dataAt = -1, dataLen = 0;
                int pos = 12;
                while (pos + 8 <= b.Length)
                {
                    string id = "" + (char)b[pos] + (char)b[pos + 1] + (char)b[pos + 2] + (char)b[pos + 3];
                    int len = BitConverter.ToInt32(b, pos + 4);
                    int body = pos + 8;
                    if (id == "fmt ")
                    {
                        fmtLen = Math.Min(len, b.Length - body);
                        if (fmtLen < 16) break;
                        format = BitConverter.ToInt16(b, body);
                        channels = BitConverter.ToInt16(b, body + 2);
                        rate = BitConverter.ToInt32(b, body + 4);
                        bits = BitConverter.ToInt16(b, body + 14);
                    }
                    else if (id == "data")
                    {
                        dataAt = body;
                        dataLen = Math.Min(len, b.Length - body);
                        break;
                    }
                    if (len < 0) break;
                    pos = body + len + (len & 1);
                }
                if (fmtLen < 16 || format != 1 || bits != 16 || channels < 1 || channels > 2 || dataAt < 0 || rate <= 0)
                {
                    Plugin.Log.LogWarning("Tile voice: " + Path.GetFileName(path) + " must be 16-bit PCM WAV; skipped.");
                    return null;
                }
                int samples = dataLen / (2 * channels) * channels; // whole frames only
                var f = new float[samples];
                for (int i = 0; i < samples; i++) f[i] = BitConverter.ToInt16(b, dataAt + i * 2) / 32768f;
                AudioClip clip = AudioClip.Create("tilevoice-" + Path.GetFileNameWithoutExtension(path), samples / channels, channels, rate, false);
                clip.SetData(f, 0);
                return clip;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Tile voice: couldn't load " + Path.GetFileName(path) + ": " + e.Message);
                return null;
            }
        }

        /// <summary>Writes voice/tile-names.txt (one label per line) so tools/voice can make the clips.</summary>
        private static void WriteNamesOnce(PlayerSession session)
        {
            if (_namesWritten || _broken || _folder == null) return;
            try
            {
                List<string> names = TileVoiceNames.Collect(session.Menu.RootPage);
                Directory.CreateDirectory(_folder);
                File.WriteAllLines(Path.Combine(_folder, "tile-names.txt"), names.ToArray());
                _namesWritten = true;
                Plugin.Log.LogInfo("Tile voice: " + names.Count + " tile names listed in " + Path.Combine(_folder, "tile-names.txt") + ".");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Tile voice: couldn't write the names list: " + e.Message);
            }
        }
    }
}
