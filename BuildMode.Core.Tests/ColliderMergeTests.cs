using System.Collections.Generic;
using Xunit;

namespace WobblyMods.BuildMode.Tests
{
    public class ColliderMergeTests
    {
        private static SolidBox Box(float x, float y, float z, float sx, float sy, float sz, int id)
        {
            return new SolidBox(new Vec3(x, y, z), new Vec3(sx, sy, sz), id);
        }

        [Fact]
        public void RowOfWalls_BecomesOneLongBox()
        {
            var boxes = new List<SolidBox>();
            for (int i = 0; i < 5; i++) boxes.Add(Box(i, 0.5f, 0f, 1f, 1f, 0.2f, 10 + i));
            List<MergedBox> merged = ColliderMerge.Merge(boxes);
            Assert.Single(merged);
            Assert.Equal(5f, merged[0].Size.X, 0.001f);
            Assert.Equal(2f, merged[0].Center.X, 0.001f);
            Assert.Equal(0.2f, merged[0].Size.Z, 0.001f);
            Assert.Equal(5, merged[0].Members.Count);
        }

        [Fact]
        public void BigFloor_MergesAlongBothAxes()
        {
            var boxes = new List<SolidBox>();
            int id = 1;
            for (int x = 0; x < 4; x++)
                for (int z = 0; z < 3; z++)
                    boxes.Add(Box(x, 0.05f, z, 1f, 0.1f, 1f, id++));
            List<MergedBox> merged = ColliderMerge.Merge(boxes);
            Assert.Single(merged);
            Assert.Equal(4f, merged[0].Size.X, 0.001f);
            Assert.Equal(3f, merged[0].Size.Z, 0.001f);
            Assert.Equal(1.5f, merged[0].Center.X, 0.001f);
            Assert.Equal(1f, merged[0].Center.Z, 0.001f);
        }

        [Fact]
        public void GapOrDifferentSize_StaysApart()
        {
            var boxes = new List<SolidBox>
            {
                Box(0f, 0.5f, 0f, 1f, 1f, 0.2f, 1),
                Box(2f, 0.5f, 0f, 1f, 1f, 0.2f, 2),   // one cell gap
                Box(3f, 0.25f, 0f, 1f, 0.5f, 0.2f, 3), // half height
                Box(4f, 0.5f, 0.3f, 1f, 1f, 0.2f, 4),  // sideways offset
            };
            Assert.Equal(4, ColliderMerge.Merge(boxes).Count);
        }

        [Fact]
        public void MergedBoxCoversExactlyTheSameSpace()
        {
            // Total volume and the outer extent must not change.
            var boxes = new List<SolidBox>();
            for (int x = 0; x < 3; x++) for (int y = 0; y < 2; y++) boxes.Add(Box(x, y + 0.5f, 0f, 1f, 1f, 0.2f, x * 10 + y));
            float before = 0f;
            foreach (SolidBox b in boxes) before += b.Size.X * b.Size.Y * b.Size.Z;
            float after = 0f;
            foreach (MergedBox m in ColliderMerge.Merge(boxes)) after += m.Size.X * m.Size.Y * m.Size.Z;
            Assert.Equal(before, after, 0.001f);
        }

        [Fact]
        public void BlockAt_PicksTheBlockNearestTheHitPoint()
        {
            var boxes = new List<SolidBox>();
            for (int i = 0; i < 4; i++) boxes.Add(Box(i, 0.5f, 0f, 1f, 1f, 0.2f, 100 + i));
            MergedBox m = ColliderMerge.Merge(boxes)[0];
            Assert.Equal(100, m.BlockAt(new Vec3(-0.3f, 0.5f, 0.1f)));
            Assert.Equal(102, m.BlockAt(new Vec3(2.2f, 0.9f, -0.1f)));
            Assert.Equal(103, m.BlockAt(new Vec3(3.45f, 0.1f, 0.1f)));
        }

        [Fact]
        public void PickMap_ResolvesMergedColliderFromHitPoint_AndSkipsRemovedBlocks()
        {
            BuildModel model = T.Model();
            PlacedBlock a, b, c;
            model.TryPlace(T.Spec("wall", 0, 0, 0), out a);
            model.TryPlace(T.Spec("wall", 1, 0, 0), out b);
            model.TryPlace(T.Spec("wall", 2, 0, 0), out c);
            var boxes = new List<SolidBox>
            {
                Box(0, 0.5f, 0, 1, 1, 0.2f, a.Id), Box(1, 0.5f, 0, 1, 1, 0.2f, b.Id), Box(2, 0.5f, 0, 1, 1, 0.2f, c.Id),
            };
            MergedBox merged = ColliderMerge.Merge(boxes)[0];

            var map = new BlockPickMap<int>();
            map.Add(new ChunkPos(0, 0, 0), 5, 999); // some ordinary part
            map.AddMerged(new ChunkPos(0, 0, 0), 7, merged);

            int id;
            // The ground (key 900) is skipped; the merged collider is hit at the middle wall.
            Assert.True(map.FirstBlock(new[] { 900, 7 }, new[] { new Vec3(), new Vec3(1.1f, 0.6f, 0.1f) }, model, out id));
            Assert.Equal(b.Id, id);

            // Without hit points a merged part can't be resolved.
            Assert.False(map.FirstBlock(new[] { 7 }, model, out id));

            // The block under the hit point was removed a moment ago: don't answer with it.
            model.Remove(b.Id);
            Assert.False(map.FirstBlock(new[] { 7 }, new[] { new Vec3(1.1f, 0.6f, 0.1f) }, model, out id));

            map.RemoveChunk(new ChunkPos(0, 0, 0));
            Assert.Equal(0, map.Count);
        }
    
        [Fact]
        public void ThinAndThickPiecesInterleaved_NeverJoinAndEachPicksItsOwnBlock()
        {
            // A thin fence-like box and a thick wall-like box alternate on one line: nothing may merge across sizes.
            var boxes = new List<SolidBox>
            {
                Box(0, 0.5f, 0, 1f, 1f, 0.06f, 1),
                Box(1, 0.5f, 0, 1f, 1f, 0.20f, 2),
                Box(2, 0.5f, 0, 1f, 1f, 0.06f, 3),
                Box(3, 0.5f, 0, 1f, 1f, 0.20f, 4),
            };
            List<MergedBox> merged = ColliderMerge.Merge(boxes);
            Assert.Equal(4, merged.Count);
            foreach (MergedBox m in merged) Assert.Equal(m.Members[0].BlockId, m.BlockAt(new Vec3(m.Center.X, 0.9f, 0.05f)));
        }

        [Fact]
        public void UnequalLengthsAlongTheRun_PickTheBoxThatHoldsThePoint()
        {
            // A tall box (1 x 10) with a short one (1 x 2) stacked on each end: they join along Y into one box,
            // but a point high inside the tall box is nearer a short box's centre.
            var boxes = new List<SolidBox>
            {
                Box(0f, 0f, 0f, 1f, 10f, 1f, 1),
                Box(0f, 6f, 0f, 1f, 2f, 1f, 2),
                Box(0f, -6f, 0f, 1f, 2f, 1f, 3),
            };
            List<MergedBox> merged = ColliderMerge.Merge(boxes);
            Assert.Single(merged);
            Assert.Equal(1, merged[0].BlockAt(new Vec3(0.4f, 3.9f, 0f)));
            Assert.Equal(2, merged[0].BlockAt(new Vec3(0.4f, 5.5f, 0f)));
            Assert.Equal(3, merged[0].BlockAt(new Vec3(0f, -5.2f, 0.4f)));
        }

        [Fact]
        public void JustInsideALongBox_BeatsAShortBoxJustOutside()
        {
            // Long box A spans x -10..0; short box B spans 0..1. A point 5 mm inside A is nearer B's centre.
            var boxes = new List<SolidBox>
            {
                Box(-5f, 0f, 0f, 10f, 1f, 1f, 1),
                Box(0.5f, 0f, 0f, 1f, 1f, 1f, 2),
            };
            MergedBox m = ColliderMerge.Merge(boxes)[0];
            Assert.Equal(1, m.BlockAt(new Vec3(-0.005f, 0f, 0f)));
            Assert.Equal(2, m.BlockAt(new Vec3(0.005f, 0f, 0f)));
        }
    }
}
