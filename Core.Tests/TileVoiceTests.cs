using System.Linq;
using Xunit;

namespace WobblyMods.Core.Tests
{
    public class TileVoiceTests
    {
        [Theory]
        [InlineData("Couch", "couch")]
        [InlineData("Big  Fish-Tank!", "big-fish-tank")]
        [InlineData("  T-Rex (green) ", "t-rex-green")]
        [InlineData("???", "")]
        [InlineData(null, "")]
        public void SlugMakesSafeFileNames(string label, string expected)
        {
            Assert.Equal(expected, TileVoiceNames.Slug(label));
        }

        [Fact]
        public void CollectWalksSubPagesAndDropsDuplicates()
        {
            var root = new MenuPage("House");
            MenuTab a = root.AddTab("A");
            a.Add("Couch", () => { });
            a.Add("couch!", () => { });
            var more = new MenuPage("More");
            more.MainTab().Add("Giant", () => { });
            more.MainTab().Add("", () => { });
            a.AddSubPage("More", more);
            root.AddTab("B").Add("Ball", () => { });

            Assert.Equal(new[] { "Couch", "More", "Giant", "Ball" }, TileVoiceNames.Collect(root).ToArray());
        }

        [Fact]
        public void CollectSurvivesPageCycles()
        {
            var root = new MenuPage("Root");
            root.MainTab().AddSubPage("Again", root);
            Assert.Equal(new[] { "Again" }, TileVoiceNames.Collect(root).ToArray());
            Assert.Empty(TileVoiceNames.Collect(null));
        }

        [Fact]
        public void GateSpeaksOnlyAfterFocusRests()
        {
            var gate = new TileSpeakGate(0.3f);
            gate.Focus("Couch", 0f);
            Assert.Null(gate.Tick(0.1f));
            gate.Focus("Lamp", 0.2f);
            Assert.Null(gate.Tick(0.4f));
            Assert.Equal("Lamp", gate.Tick(0.6f));
            Assert.Null(gate.Tick(0.9f));
        }

        [Fact]
        public void GateCancelAndEmptyLabelsStaySilent()
        {
            var gate = new TileSpeakGate(0.1f);
            gate.Focus("Couch", 0f);
            gate.Cancel();
            Assert.Null(gate.Tick(1f));
            gate.Focus("", 1f);
            Assert.Null(gate.Tick(2f));
        }
    }
}
