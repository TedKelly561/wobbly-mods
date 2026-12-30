using WobblyMods.Core;
using Xunit;

namespace WobblyMods.Core.Tests
{
    public class PlayerSizesTests
    {
        [Fact]
        public void PresetsAreInsideTheSafeRange()
        {
            Assert.Equal(PlayerSizes.Giant, PlayerSizes.Clamp(PlayerSizes.Giant));
            Assert.Equal(PlayerSizes.Tiny, PlayerSizes.Clamp(PlayerSizes.Tiny));
            Assert.Equal(PlayerSizes.Normal, PlayerSizes.Clamp(PlayerSizes.Normal));
        }

        [Theory]
        [InlineData(100f, 3f)]
        [InlineData(0.01f, 0.25f)]
        [InlineData(0f, 1f)]
        [InlineData(-2f, 1f)]
        [InlineData(float.NaN, 1f)]
        [InlineData(float.PositiveInfinity, 1f)]
        public void ClampKeepsSizesSafe(float asked, float expected)
        {
            Assert.Equal(expected, PlayerSizes.Clamp(asked));
        }

        [Fact]
        public void IsNormalOnlyNearOne()
        {
            Assert.True(PlayerSizes.IsNormal(1f));
            Assert.True(PlayerSizes.IsNormal(float.NaN));
            Assert.False(PlayerSizes.IsNormal(PlayerSizes.Giant));
            Assert.False(PlayerSizes.IsNormal(PlayerSizes.Tiny));
        }
    }
}
