using System.Linq;
using WobblyMods.Core;
using Xunit;

public class FavoritesTests
{
    [Fact]
    public void AddKeepsOrderAndIgnoresRepeats()
    {
        var f = new Favorites();
        Assert.True(f.Add("bed"));
        Assert.True(f.Add("desk"));
        Assert.False(f.Add("bed"));
        Assert.Equal(new[] { "bed", "desk" }, f.Ids.ToArray());
        Assert.True(f.Contains("desk"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyIdsAreRefused(string id)
    {
        var f = new Favorites();
        Assert.False(f.Add(id));
        Assert.Equal(0, f.Count);
        Assert.False(f.Contains(id));
        Assert.False(f.Remove(id));
    }

    [Fact]
    public void FullListRefusesMoreUntilOneIsRemoved()
    {
        var f = new Favorites(2);
        f.Add("a"); f.Add("b");
        Assert.True(f.IsFull);
        Assert.False(f.Add("c"));
        Assert.True(f.Remove("a"));
        Assert.True(f.Add("c"));
        Assert.Equal(new[] { "b", "c" }, f.Ids.ToArray());
    }

    [Fact]
    public void ToggleStarsThenUnstars()
    {
        var f = new Favorites();
        Assert.True(f.Toggle("lamp"));
        Assert.True(f.Contains("lamp"));
        Assert.False(f.Toggle("lamp"));
        Assert.False(f.Contains("lamp"));
    }

    [Fact]
    public void ToggleOnFullListDoesNotStar()
    {
        var f = new Favorites(1);
        f.Add("a");
        Assert.False(f.Toggle("b"));
        Assert.False(f.Contains("b"));
    }

    [Fact]
    public void IdsIsACopy()
    {
        var f = new Favorites();
        f.Add("a");
        var copy = f.Ids;
        Assert.Throws<System.NotSupportedException>(() => copy.Add("x"));
        Assert.Equal(1, f.Count);
    }

    [Fact]
    public void SerializeThenParseRoundTrips()
    {
        var f = new Favorites();
        f.Add("bed"); f.Add("fish"); f.Add("sofa");
        var back = Favorites.Parse(f.Serialize());
        Assert.Equal(f.Ids.ToArray(), back.Ids.ToArray());
    }

    [Fact]
    public void ParseSkipsJunkUnknownAndRepeats()
    {
        string text = "# mine\r\nbed\r\n\r\nbed\nold-thing\n  desk  \n";
        var f = Favorites.Parse(text, id => id != "old-thing");
        Assert.Equal(new[] { "bed", "desk" }, f.Ids.ToArray());
    }

    [Fact]
    public void ParseHandlesNullAndRespectsMax()
    {
        Assert.Equal(0, Favorites.Parse(null).Count);
        var f = Favorites.Parse("a\nb\nc\n", null, 2);
        Assert.Equal(new[] { "a", "b" }, f.Ids.ToArray());
    }

    [Fact]
    public void PaddedIdsCountAsTheSameId()
    {
        var f = new Favorites();
        Assert.True(f.Add("abc"));
        Assert.False(f.Add(" abc "));
        Assert.True(f.Contains(" abc "));
        Assert.False(f.Toggle(" abc "));
        Assert.Equal(0, f.Count);
        f.Add("x");
        Assert.True(f.Remove("  x"));
    }

    [Theory]
    [InlineData("#note")]
    [InlineData("a\nb")]
    [InlineData("a\rb")]
    public void IdsThatCouldNotBeSavedAreRefused(string id)
    {
        var f = new Favorites();
        Assert.False(f.Add(id));
        Assert.Equal(0, f.Count);
    }
}
