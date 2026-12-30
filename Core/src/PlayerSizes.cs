namespace WobblyMods.Core
{
    /// <summary>
    /// The size presets for the Giant / Tiny / Normal size buttons, and the one safety clamp.
    /// Pure numbers so it is tested in the cloud; the game-side code is HouseMenu/src/PlayerSize.cs.
    /// </summary>
    public static class PlayerSizes
    {
        public const float Normal = 1f;
        public const float Giant = 2.5f;
        public const float Tiny = 0.4f;
        public const float Min = 0.25f;
        public const float Max = 3f;

        /// <summary>Keeps any asked-for size inside the safe range; NaN, infinity and zero fall back to normal.</summary>
        public static float Clamp(float factor)
        {
            if (float.IsNaN(factor) || float.IsInfinity(factor) || factor <= 0f) return Normal;
            if (factor < Min) return Min;
            if (factor > Max) return Max;
            return factor;
        }

        /// <summary>True when the size is close enough to normal that nothing needs undoing.</summary>
        public static bool IsNormal(float factor)
        {
            return System.Math.Abs(Clamp(factor) - Normal) < 0.001f;
        }
    }
}
