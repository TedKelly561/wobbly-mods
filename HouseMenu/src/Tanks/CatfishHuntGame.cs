using System;
using System.Collections.Generic;
using UnityEngine;
using WobblyMods.Core;

namespace WobblyMods.HouseMenu.Tanks
{
    /// <summary>
    /// "Find the hidden catfish" in the Big aquarium (Switchyard task 809, item 5). A few little redtail catfish
    /// hide on different floors; every local player (split screen too) walks around, and whoever gets close first
    /// finds it and scores. Rules and the "warmer / colder" hint are in Core/CatfishHunt (tested); this file only
    /// puts the fish in the world and watches where the players stand.
    ///
    /// Look: the same redtail the rest of the mod uses (flat colors like Wobbly Life's own props), small and tucked
    /// against the floor. Found catfish hop, and a bubble of text says who found them. The text turns to face
    /// whichever split-screen camera is drawing it.
    /// Sounds are not made yet: listen to <see cref="SoundCue"/> ("start", "found", "hot", "done") and play them later.
    /// Local only, like the other fun things. Menu entries: "Find the catfish" and "Stop the hunt" (Fun page).
    /// </summary>
    internal static class CatfishHuntGame
    {
        /// <summary>Raised with a cue name and where in the world it happened, so sounds can be added without touching this file.</summary>
        public static event Action<string, Vector3> SoundCue;

        private const int FishCount = 5;
        private const string AquariumName = "Skylar's big aquarium";
        private static CatfishHunt _hunt;
        private static HuntDriver _driver;
        private static int _round;

        public static bool Running { get { return _hunt != null && _driver != null; } }

        /// <summary>Starts a hunt, or (when one is running) tells this player how warm they are.</summary>
        public static string StartOrHint(int player)
        {
            try
            {
                if (Running) return Hint(player);
                GameObject aquarium = GameObject.Find(AquariumName);
                if (aquarium == null) return "Build the Big aquarium first (Furniture page), then play!";
                _round++;
                _hunt = new CatfishHunt(Environment.TickCount ^ (_round * 7919), FishCount);
                var go = new GameObject("Catfish hunt");
                _driver = go.AddComponent<HuntDriver>();
                if (_driver == null) { UnityEngine.Object.Destroy(go); _hunt = null; return "The catfish are too shy today."; }
                _driver.Begin(_hunt, aquarium.transform);
                Cue("start", aquarium.transform.position);
                Plugin.Log.LogInfo("Catfish hunt: " + _hunt.Total + " catfish hidden in the Big aquarium (seed " + _hunt.Seed + ").");
                return "Find " + _hunt.Total + " hidden catfish! Pick this again for a hint.";
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Catfish hunt failed to start: " + e);
                Stop();
                return "The catfish are too shy today.";
            }
        }

        public static string Hint(int player)
        {
            if (!Running) return "No hunt yet. Pick Find the catfish!";
            Vector3? p = LocalPosition(player, _driver.Space);
            string line = _hunt.StatusFor(player, _driver.PlayerCount());
            if (!p.HasValue) return line;
            return CatfishHunt.HintWords(_hunt.Hint(p.Value.x, p.Value.y, p.Value.z)) + " " + line;
        }

        public static string Stop()
        {
            bool was = _hunt != null;
            if (_driver != null) { _driver.gameObject.SetActive(false); UnityEngine.Object.Destroy(_driver.gameObject); }
            _driver = null;
            _hunt = null;
            return was ? "The catfish swam home." : "No hunt to stop.";
        }

        internal static void Cue(string name, Vector3 at)
        {
            Action<string, Vector3> handlers = SoundCue;
            if (handlers == null) return;
            foreach (Delegate d in handlers.GetInvocationList())
            {
                try { ((Action<string, Vector3>)d)(name, at); }
                catch (Exception e) { Plugin.Log.LogWarning("Catfish hunt sound cue '" + name + "' failed: " + e.Message); }
            }
        }

        internal static Vector3? LocalPosition(int player, Transform space)
        {
            if (space == null || player < 0 || player >= CatfishHunt.MaxPlayers) return null;
            Vector3? world = GameBindings.CharacterPosition(player);
            return world.HasValue ? (Vector3?)space.InverseTransformPoint(world.Value) : null;
        }

        private sealed class HuntDriver : MonoBehaviour
        {
            private CatfishHunt _game;
            private readonly List<GameObject> _fish = new List<GameObject>();
            private readonly Dictionary<int, float> _hopStart = new Dictionary<int, float>();
            private readonly float[] _nextHot = new float[CatfishHunt.MaxPlayers];
            private float _nextCheck;
            private float _doneAt = -1f;
            private bool _done;
            public Transform Space { get; private set; }

            public int PlayerCount()
            {
                int n = 0;
                for (int i = 0; i < CatfishHunt.MaxPlayers; i++) if (GameBindings.CharacterPosition(i).HasValue) n = i + 1;
                return Mathf.Max(1, n);
            }

            public void Begin(CatfishHunt game, Transform space)
            {
                _game = game;
                Space = space;
                for (int i = 0; i < game.Total; i++)
                {
                    HuntSpot s = game.Spots[i];
                    GameObject fish = ShapeModels.Redtail();
                    fish.name = "Hidden catfish " + (i + 1);
                    fish.transform.SetParent(space, false);
                    fish.transform.localPosition = new Vector3(s.X, s.Y + 0.35f, s.Z);
                    fish.transform.localRotation = Quaternion.Euler(0f, (i * 137f) % 360f, 0f);
                    fish.transform.localScale = Vector3.one * 1.1f;
                    _fish.Add(fish);
                }
            }

            private void Update()
            {
                if (_game == null || Space == null) { CatfishHuntGame.Stop(); return; }

                // Found catfish hop for a second.
                foreach (KeyValuePair<int, float> hop in _hopStart)
                {
                    float t = Time.time - hop.Value;
                    GameObject fish = _fish[hop.Key];
                    if (fish == null) continue;
                    HuntSpot s = _game.Spots[hop.Key];
                    float up = t < 1.2f ? Mathf.Abs(Mathf.Sin(t * 5f)) * 1.4f * (1.2f - t) : 0f;
                    fish.transform.localPosition = new Vector3(s.X, s.Y + 0.35f + up, s.Z);
                }

                if (_done)
                {
                    if (Time.time > _doneAt + 25f) CatfishHuntGame.Stop();
                    return;
                }

                if (Time.time < _nextCheck) return;
                _nextCheck = Time.time + 0.2f;
                int players = PlayerCount();
                for (int p = 0; p < players; p++)
                {
                    Vector3? at = LocalPosition(p, Space);
                    if (!at.HasValue) continue;
                    int found = _game.TryFind(p, at.Value.x, at.Value.y, at.Value.z);
                    if (found >= 0) OnFound(found, p, players);
                    else if (Time.time >= _nextHot[p] && _game.Hint(at.Value.x, at.Value.y, at.Value.z) == HuntHint.Hot)
                    {
                        _nextHot[p] = Time.time + 4f;
                        Cue("hot", GameBindings.CharacterPosition(p) ?? Space.position);
                    }
                }
            }

            private void OnFound(int index, int player, int players)
            {
                _hopStart[index] = Time.time;
                Vector3 world = _fish[index].transform.position;
                MakeLabel(_fish[index].transform, "Found by player " + (player + 1) + "!  " + _game.Score(player));
                Cue("found", world);
                Plugin.Log.LogInfo("Catfish hunt: player " + (player + 1) + " found catfish " + (index + 1) + " (" + _game.FoundCount + " of " + _game.Total + ").");
                if (_game.IsDone)
                {
                    _done = true;
                    _doneAt = Time.time;
                    MakeLabel(Space, _game.FinishLine(players), 22f, 25f);
                    Cue("done", world);
                    Plugin.Log.LogInfo("Catfish hunt: finished. " + _game.StatusFor(0, players));
                }
            }

            private static void MakeLabel(Transform parent, string text, float height = 1.6f, float life = 20f)
            {
                var go = new GameObject("Hunt label");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(0f, height, 0f);
                var mesh = go.AddComponent<TextMesh>();
                mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                mesh.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
                mesh.text = text;
                mesh.anchor = TextAnchor.MiddleCenter;
                mesh.characterSize = 0.18f;
                mesh.fontSize = 60;
                mesh.color = new Color(1f, 0.85f, 0.15f);
                go.AddComponent<FaceCamera>();
                UnityEngine.Object.Destroy(go, life);
            }
        }

        /// <summary>Turns toward the camera that is drawing it (right for split screen, where each player has a camera).</summary>
        private sealed class FaceCamera : MonoBehaviour
        {
            private void OnWillRenderObject()
            {
                Camera cam = Camera.current;
                if (cam == null) return;
                transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, Vector3.up);
            }
        }
    }
}
