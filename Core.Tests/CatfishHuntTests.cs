using System.Linq;
using Xunit;

namespace WobblyMods.Core.Tests
{
    public class CatfishHuntTests
    {
        [Fact]
        public void SameSeedHidesInTheSamePlaces()
        {
            var a = new CatfishHunt(7, 5);
            var b = new CatfishHunt(7, 5);
            for (int i = 0; i < 5; i++)
            {
                Assert.Equal(a.Spots[i].X, b.Spots[i].X);
                Assert.Equal(a.Spots[i].Z, b.Spots[i].Z);
                Assert.Equal(a.Spots[i].Floor, b.Spots[i].Floor);
            }
        }

        [Fact]
        public void FiveCatfishAreOnFiveDifferentFloors()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var h = new CatfishHunt(seed, 5);
                Assert.Equal(5, h.Spots.Select(s => s.Floor).Distinct().Count());
                foreach (var s in h.Spots) Assert.True(CatfishHunt.Open(s.X, s.Z), "seed " + seed);
            }
        }

        [Fact]
        public void WalkingUpFindsItAndScoresForThatPlayerOnly()
        {
            var h = new CatfishHunt(1, 3);
            var s = h.Spots[0];
            Assert.Equal(-1, h.TryFind(0, s.X + 30f, s.Y, s.Z));
            Assert.Equal(0, h.TryFind(2, s.X + 1f, s.Y + 0.5f, s.Z));
            Assert.Equal(1, h.Score(2));
            Assert.Equal(0, h.Score(0));
            Assert.Equal(2, h.Remaining);
        }

        [Fact]
        public void ADifferentFloorDoesNotCount()
        {
            var h = new CatfishHunt(1, 1);
            var s = h.Spots[0];
            Assert.Equal(-1, h.TryFind(0, s.X, s.Y + 8f, s.Z));
        }

        [Fact]
        public void OnlyTheFirstPlayerGetsTheCatfish()
        {
            var h = new CatfishHunt(3, 1);
            var s = h.Spots[0];
            Assert.Equal(0, h.TryFind(1, s.X, s.Y, s.Z));
            Assert.Equal(-1, h.TryFind(3, s.X, s.Y, s.Z));
            Assert.Equal(0, h.Score(3));
            Assert.True(h.IsDone);
        }

        [Fact]
        public void BadPlayerNumbersAreIgnored()
        {
            var h = new CatfishHunt(3, 1);
            var s = h.Spots[0];
            Assert.Equal(-1, h.TryFind(4, s.X, s.Y, s.Z));
            Assert.Equal(-1, h.TryFind(-1, s.X, s.Y, s.Z));
            Assert.Equal(0, h.Score(9));
        }

        [Fact]
        public void HintGetsHotterAndIgnoresFoundOnes()
        {
            var h = new CatfishHunt(5, 2);
            var s = h.Spots[0];
            Assert.Equal(HuntHint.Hot, h.Hint(s.X + 2f, s.Y, s.Z));
            h.TryFind(0, s.X, s.Y, s.Z);
            Assert.NotEqual(0f, h.NearestHiding(s.X, s.Y, s.Z));
        }

        [Fact]
        public void LeadersAndFinishLines()
        {
            var h = new CatfishHunt(2, 2);
            Assert.Equal("All the catfish went home.", h.FinishLine(2));
            h.TryFind(1, h.Spots[0].X, h.Spots[0].Y, h.Spots[0].Z);
            h.TryFind(0, h.Spots[1].X, h.Spots[1].Y, h.Spots[1].Z);
            Assert.Equal(new[] { 0, 1 }, h.Leaders(2).ToArray());
            Assert.Contains("tie", h.FinishLine(2));
            Assert.Contains("P1 1", h.StatusFor(0, 2));
        }
    }
}
