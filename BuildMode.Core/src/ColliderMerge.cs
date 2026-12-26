using System;
using System.Collections.Generic;

namespace WobblyMods.BuildMode
{
    /// <summary>One solid axis-aligned box of one block: where it is, how big, and which block it belongs to.</summary>
    public struct SolidBox
    {
        public SolidBox(Vec3 center, Vec3 size, int blockId)
        {
            Center = center;
            Size = size;
            BlockId = blockId;
        }

        public readonly Vec3 Center;
        public readonly Vec3 Size;
        public readonly int BlockId;
    }

    /// <summary>
    /// One bigger box standing in for a run of touching boxes of the same size. Keeps the pieces it replaced,
    /// so "which block am I looking at" can still be answered from the point the aim ray hit.
    /// </summary>
    public sealed class MergedBox
    {
        internal MergedBox(SolidBox first)
        {
            Members = new List<SolidBox> { first };
            Center = first.Center;
            Size = first.Size;
        }

        public Vec3 Center { get; internal set; }
        public Vec3 Size { get; internal set; }
        public List<SolidBox> Members { get; private set; }

        /// <summary>
        /// The block whose own box the point is deepest inside (or, for a point just off every box, closest to).
        /// Members can differ in length along the run, so "nearest centre" alone is wrong. Each box is scored by
        /// how far outside it the point lies (negative = inside) and the lowest score wins; only a point exactly
        /// on the seam between two boxes (equal scores) falls back to nearest centre, and either answer is right there.
        /// </summary>
        public int BlockAt(Vec3 point)
        {
            int best = Members[0].BlockId;
            float bestOutside = float.MaxValue;
            float bestD = float.MaxValue;
            for (int i = 0; i < Members.Count; i++)
            {
                SolidBox m = Members[i];
                float dx = m.Center.X - point.X, dy = m.Center.Y - point.Y, dz = m.Center.Z - point.Z;
                float outside = Math.Max(Math.Abs(dx) - m.Size.X * 0.5f, Math.Max(Math.Abs(dy) - m.Size.Y * 0.5f, Math.Abs(dz) - m.Size.Z * 0.5f));
                float d = dx * dx + dy * dy + dz * dz;
                if (outside < bestOutside - 1e-5f || (outside <= bestOutside + 1e-5f && d < bestD))
                {
                    bestOutside = Math.Min(outside, bestOutside);
                    bestD = d;
                    best = m.BlockId;
                }
            }
            return best;
        }
    }

    /// <summary>
    /// Joins touching same-size boxes into fewer, bigger ones (along X, then Z, then Y), so a chunk with a long
    /// wall or a big floor gets a handful of colliders instead of one per cell. Adding thousands of colliders
    /// at runtime is slow, which showed as hitches when drawing very big builds. The result stands in exactly
    /// the same space (boxes only join when they meet face to face, with the same size across), so players
    /// walk and bump the same as before.
    /// </summary>
    public static class ColliderMerge
    {
        public const float Epsilon = 0.002f;

        public static List<MergedBox> Merge(IList<SolidBox> boxes)
        {
            var current = new List<MergedBox>(boxes.Count);
            for (int i = 0; i < boxes.Count; i++) current.Add(new MergedBox(boxes[i]));
            for (int axis = 0; axis < 3; axis++) current = MergeAlong(current, axis);
            return current;
        }

        private static float Get(Vec3 v, int axis) { return axis == 0 ? v.X : (axis == 1 ? v.Y : v.Z); }

        private static bool Close(float a, float b) { return Math.Abs(a - b) <= Epsilon; }

        /// <summary>True when b continues a along the axis: same size and same position across, edge to edge along it.</summary>
        private static bool Continues(MergedBox a, MergedBox b, int axis)
        {
            for (int k = 0; k < 3; k++)
            {
                if (k == axis) continue;
                if (!Close(Get(a.Size, k), Get(b.Size, k)) || !Close(Get(a.Center, k), Get(b.Center, k))) return false;
            }
            float aEnd = Get(a.Center, axis) + Get(a.Size, axis) * 0.5f;
            float bStart = Get(b.Center, axis) - Get(b.Size, axis) * 0.5f;
            return Close(aEnd, bStart);
        }

        private static List<MergedBox> MergeAlong(List<MergedBox> boxes, int axis)
        {
            // Order so that boxes that could join are neighbours: by position across the other two axes, then along.
            int o1 = (axis + 1) % 3, o2 = (axis + 2) % 3;
            var sorted = new List<MergedBox>(boxes);
            sorted.Sort((a, b) =>
            {
                int c = Quantize(Get(a.Center, o1)).CompareTo(Quantize(Get(b.Center, o1)));
                if (c != 0) return c;
                c = Quantize(Get(a.Center, o2)).CompareTo(Quantize(Get(b.Center, o2)));
                if (c != 0) return c;
                return Get(a.Center, axis).CompareTo(Get(b.Center, axis));
            });

            var result = new List<MergedBox>(sorted.Count);
            MergedBox run = null;
            for (int i = 0; i < sorted.Count; i++)
            {
                MergedBox next = sorted[i];
                if (run != null && Continues(run, next, axis))
                {
                    float start = Get(run.Center, axis) - Get(run.Size, axis) * 0.5f;
                    float end = Get(next.Center, axis) + Get(next.Size, axis) * 0.5f;
                    run.Members.AddRange(next.Members);
                    run.Center = With(run.Center, axis, (start + end) * 0.5f);
                    run.Size = With(run.Size, axis, end - start);
                }
                else
                {
                    if (run != null) result.Add(run);
                    run = next;
                }
            }
            if (run != null) result.Add(run);
            return result;
        }

        // Sorting must put "equal within epsilon" values next to each other, so compare on a coarse grid.
        private static long Quantize(float v) { return (long)Math.Round(v / Epsilon); }

        private static Vec3 With(Vec3 v, int axis, float value)
        {
            return axis == 0 ? new Vec3(value, v.Y, v.Z) : (axis == 1 ? new Vec3(v.X, value, v.Z) : new Vec3(v.X, v.Y, value));
        }
    }
}
