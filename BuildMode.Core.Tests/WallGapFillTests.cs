using Xunit;

namespace WobblyMods.BuildMode.Tests
{
    public class WallGapFillTests
    {
        [Fact]
        public void OneEmptyCellBetween_IsFilled()
        {
            var cells = WallGapFill.CellsBetween(T.Spec("half_wall", 0, 0, 0, 1), T.Spec("half_wall", 2, 0, 0, 1));
            Assert.Equal(new[] { new GridPos(1, 0, 0) }, cells);
        }

        [Fact]
        public void TwoEmptyCells_AlongNegativeZ_NearestFirst()
        {
            var cells = WallGapFill.CellsBetween(T.Spec("half_wall", 4, 1, 5), T.Spec("half_wall", 4, 1, 2));
            Assert.Equal(new[] { new GridPos(4, 1, 4), new GridPos(4, 1, 3) }, cells);
        }

        [Fact]
        public void NextDoor_NothingToFill()
        {
            Assert.Empty(WallGapFill.CellsBetween(T.Spec("half_wall", 0, 0, 0), T.Spec("half_wall", 1, 0, 0)));
            Assert.Empty(WallGapFill.CellsBetween(T.Spec("half_wall", 0, 0, 0), T.Spec("half_wall", 0, 0, 0)));
        }

        [Fact]
        public void TooFarApart_IsLeftOpenOnPurpose()
        {
            Assert.Empty(WallGapFill.CellsBetween(T.Spec("half_wall", 0, 0, 0), T.Spec("half_wall", 4, 0, 0)));
        }

        [Fact]
        public void DifferentKindRotationHeightOrLine_IsIgnored()
        {
            var a = T.Spec("half_wall", 0, 0, 0, 1);
            Assert.Empty(WallGapFill.CellsBetween(a, T.Spec("wall", 2, 0, 0, 1)));
            Assert.Empty(WallGapFill.CellsBetween(a, T.Spec("half_wall", 2, 0, 0, 0)));
            Assert.Empty(WallGapFill.CellsBetween(a, T.Spec("half_wall", 2, 1, 0, 1)));
            Assert.Empty(WallGapFill.CellsBetween(a, T.Spec("half_wall", 2, 0, 2, 1)));
            Assert.Empty(WallGapFill.CellsBetween(null, a));
        }
    }
}
