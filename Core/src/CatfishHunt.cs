using System;
using System.Collections.Generic;

namespace WobblyMods.Core
{
    /// <summary>How close a player is to the nearest catfish nobody has found yet (the "warmer / colder" game).</summary>
    public enum HuntHint { Far, Cold, Cool, Warm, Hot }

    /// <summary>One hiding place in the Big aquarium's own space (floor f is at y = f * 8).</summary>
    public sealed class HuntSpot
    {
        public float X, Y, Z;
        public int Floor;
        /// <summary>Who found it (0 to 3), or -1 while it is still hiding.</summary>
        public int FoundBy = -1;
    }

    /// <summary>
    /// "Find the hidden catfish" in the Big aquarium: plain rules, no Unity, so they have tests.
    /// A few little catfish hide on different floors. Every local player (up to 4, split screen) hunts at once;
    /// whoever walks up to a catfish first finds it and gets the point, and each player keeps their own score.
    /// The hunt is over when every catfish is found. The same seed hides them in the same places.
    /// </summary>
    public sealed class CatfishHunt
    {
        public const int MaxPlayers = 4;
        public const float FloorHeight = 8f;
        public const int Floors = 5;
        public const float HalfX = 26f, HalfZ = 26f;
        /// <summary>How close (in metres) a player must get to find a catfish.</summary>
        public const float FindRadius = 2.4f;

        private readonly List<HuntSpot> _spots = new List<HuntSpot>();
        private readonly int[] _scores = new int[MaxPlayers];

        public int Seed { get; private set; }
        public IList<HuntSpot> Spots { get { return _spots; } }

        public CatfishHunt(int seed, int count)
        {
            Seed = seed;
            if (count < 1) count = 1;
            if (count > 12) count = 12;
            var rng = new Random(seed);
            // Spread over the floors first (one on each floor, in a shuffled order), then any floor.
            var floors = new List<int>();
            for (int f = 0; f < Floors; f++) floors.Add(f);
            for (int i = floors.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int tmp = floors[i]; floors[i] = floors[j]; floors[j] = tmp;
            }
            for (int n = 0; n < count; n++)
            {
                int floor = n < floors.Count ? floors[n] : rng.Next(Floors);
                _spots.Add(PickSpot(rng, floor));
            }
        }

        /// <summary>A place on this floor that is clear of the ramps and bounce pads, and not on top of another catfish.</summary>
        private HuntSpot PickSpot(Random rng, int floor)
        {
            float x = -20f + floor * 3f, z = 18f;   // known-open fallback if every try fails
            for (int tries = 0; tries < 80; tries++)
            {
                float tx = ((float)rng.NextDouble() - 0.5f) * (HalfX * 2f - 8f);
                float tz = ((float)rng.NextDouble() - 0.5f) * (HalfZ * 2f - 8f);
                if (!Open(tx, tz)) continue;
                bool crowded = false;
                foreach (HuntSpot s in _spots)
                    if (s.Floor == floor && Dist(s.X, s.Y, s.Z, tx, floor * FloorHeight, tz) < 9f) crowded = true;
                if (!crowded) { x = tx; z = tz; break; }
            }
            return new HuntSpot { X = x, Z = z, Floor = floor, Y = floor * FloorHeight };
        }

        /// <summary>Not where the ramps (right side) and bounce pads (left side) are, nor the open middle.</summary>
        public static bool Open(float x, float z)
        {
            if (Math.Abs(x) > HalfX - 3f || Math.Abs(z) > HalfZ - 3f) return false;
            if (x > 14f && z > -14f && z < 14f) return false;
            if (x < -16f && Math.Abs(z) < 9f) return false;
            if (Math.Abs(x) < 8f && Math.Abs(z) < 9f) return false;
            return true;
        }

        public int Total { get { return _spots.Count; } }

        public int FoundCount
        {
            get { int n = 0; foreach (HuntSpot s in _spots) if (s.FoundBy >= 0) n++; return n; }
        }

        public int Remaining { get { return Total - FoundCount; } }
        public bool IsDone { get { return Remaining == 0; } }

        public int Score(int player)
        {
            return player >= 0 && player < MaxPlayers ? _scores[player] : 0;
        }

        /// <summary>
        /// A player stands here (aquarium space). Returns the index of the catfish they just found, or -1.
        /// Only one is found per call, the closest one in reach.
        /// </summary>
        public int TryFind(int player, float x, float y, float z)
        {
            if (player < 0 || player >= MaxPlayers) return -1;
            int best = -1;
            float bestD = FindRadius;
            for (int i = 0; i < _spots.Count; i++)
            {
                HuntSpot s = _spots[i];
                if (s.FoundBy >= 0) continue;
                float d = Dist(s.X, s.Y + 0.6f, s.Z, x, y, z);
                if (d <= bestD) { bestD = d; best = i; }
            }
            if (best >= 0)
            {
                _spots[best].FoundBy = player;
                _scores[player]++;
            }
            return best;
        }

        /// <summary>Distance to the nearest catfish still hiding (a big number when none are left).</summary>
        public float NearestHiding(float x, float y, float z)
        {
            float best = float.MaxValue;
            foreach (HuntSpot s in _spots)
            {
                if (s.FoundBy >= 0) continue;
                float d = Dist(s.X, s.Y + 0.6f, s.Z, x, y, z);
                if (d < best) best = d;
            }
            return best;
        }

        public HuntHint Hint(float x, float y, float z)
        {
            float d = NearestHiding(x, y, z);
            if (d <= 6f) return HuntHint.Hot;
            if (d <= 12f) return HuntHint.Warm;
            if (d <= 22f) return HuntHint.Cool;
            if (d <= 40f) return HuntHint.Cold;
            return HuntHint.Far;
        }

        public static string HintWords(HuntHint hint)
        {
            switch (hint)
            {
                case HuntHint.Hot: return "HOT! A catfish is very close!";
                case HuntHint.Warm: return "Warm... getting closer.";
                case HuntHint.Cool: return "Cool. Keep looking.";
                case HuntHint.Cold: return "Cold. Try another floor?";
                default: return "Brrr, very cold.";
            }
        }

        /// <summary>Players with the top score (empty until someone has found one). Ties list everybody.</summary>
        public IList<int> Leaders(int players)
        {
            var list = new List<int>();
            int top = 0;
            for (int p = 0; p < players && p < MaxPlayers; p++) if (_scores[p] > top) top = _scores[p];
            if (top == 0) return list;
            for (int p = 0; p < players && p < MaxPlayers; p++) if (_scores[p] == top) list.Add(p);
            return list;
        }

        /// <summary>Menu / screen line for one player, in plain words a young reader can follow.</summary>
        public string StatusFor(int player, int players)
        {
            string line = "Catfish found: " + FoundCount + " of " + Total + ". You: " + Score(player);
            if (players > 1)
            {
                var parts = new List<string>();
                for (int p = 0; p < players && p < MaxPlayers; p++) parts.Add("P" + (p + 1) + " " + _scores[p]);
                line += " (" + string.Join(", ", parts.ToArray()) + ")";
            }
            return line;
        }

        public string FinishLine(int players)
        {
            IList<int> leaders = Leaders(players);
            if (leaders.Count == 0) return "All the catfish went home.";
            if (leaders.Count == 1) return "All found! Player " + (leaders[0] + 1) + " found the most!";
            return "All found! It's a tie. Good hunting, everyone!";
        }

        private static float Dist(float ax, float ay, float az, float bx, float by, float bz)
        {
            float dx = ax - bx, dy = ay - by, dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
    }
}
