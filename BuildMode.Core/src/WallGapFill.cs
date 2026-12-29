using System.Collections.Generic;

namespace WobblyMods.BuildMode
{
    /// <summary>
    /// Walk-and-tap building leaves holes: a player walks a bit farther than one cell between taps, so a
    /// row of half walls comes out as pieces with empty cells between them (parent, Test 11 and Test 15).
    /// When the new piece is the same kind, facing the same way, at the same height and on the same straight
    /// line as the player's previous one, this works out the empty cells between the two so they can be
    /// filled in the same undo step.
    /// </summary>
    public static class WallGapFill
    {
        /// <summary>Most empty cells it will bridge. A longer jump is taken as "I meant to leave that open".</summary>
        public const int MaxMissing = 2;

        /// <summary>
        /// The cells strictly between <paramref name="previous"/> and <paramref name="next"/>, nearest the
        /// previous piece first. Empty unless both are the same block type, same rotation and same height, lie on
        /// one grid line, and are 2 to <c>MaxMissing + 1</c> cells apart.
        /// </summary>
        public static List<GridPos> CellsBetween(BlockSpec previous, BlockSpec next)
        {
            var cells = new List<GridPos>();
            if (previous == null || next == null) return cells;
            if (!ReferenceEquals(previous.Type, next.Type) || previous.Rotation != next.Rotation) return cells;
            if (previous.Anchor.Y != next.Anchor.Y) return cells;

            int dx = next.Anchor.X - previous.Anchor.X;
            int dz = next.Anchor.Z - previous.Anchor.Z;
            if ((dx != 0) == (dz != 0)) return cells; // same cell, or not on a straight line

            int steps = System.Math.Abs(dx + dz);
            if (steps < 2 || steps > MaxMissing + 1) return cells;

            int sx = dx == 0 ? 0 : (dx > 0 ? 1 : -1);
            int sz = dz == 0 ? 0 : (dz > 0 ? 1 : -1);
            for (int i = 1; i < steps; i++)
            {
                cells.Add(new GridPos(previous.Anchor.X + sx * i, previous.Anchor.Y, previous.Anchor.Z + sz * i));
            }
            return cells;
        }
    }
}
