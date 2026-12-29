using WobblyMods.Core;
using Xunit;

// Task 612: the game-logs copies must never hold a Steam sign-in ticket.
// The values below are made up; they only have the shape of the real lines.
public class LogScrubTests
{
    private const string FakeTicket = "140000001A2B3C4D5E6F708192A3B4C5D6E7F8091A2B3C4D5E6F7081";

    [Fact]
    public void SteamTicketLineLosesTheTicket()
    {
        string cleaned = LogScrub.Clean("Generated Ticket: " + FakeTicket);
        Assert.Equal("Generated Ticket: [removed]", cleaned);
    }

    [Fact]
    public void EosAuthTokenLineLosesTheToken()
    {
        string cleaned = LogScrub.Clean("EOSSDKManager.SignIn: authToken: " + FakeTicket);
        Assert.Equal("EOSSDKManager.SignIn: authToken: [removed]", cleaned);
    }

    [Fact]
    public void TokenWithoutColonIsStillRemoved()
    {
        string cleaned = LogScrub.Clean("SignIn authToken=" + FakeTicket);
        Assert.DoesNotContain(FakeTicket, cleaned);
        Assert.EndsWith(LogScrub.Removed, cleaned);
    }

    [Fact]
    public void MarkerCaseDoesNotMatter()
    {
        Assert.DoesNotContain(FakeTicket, LogScrub.Clean("generated ticket: " + FakeTicket));
        Assert.DoesNotContain(FakeTicket, LogScrub.Clean("AUTHTOKEN: " + FakeTicket));
    }

    [Fact]
    public void TicketOnTheNextLineOfAMessageIsRemoved()
    {
        string cleaned = LogScrub.Clean("Generated Ticket:\n" + FakeTicket + "\nmore");
        Assert.DoesNotContain(FakeTicket, cleaned);
    }

    [Fact]
    public void BothMarkersInOneLineCutAtTheFirst()
    {
        string cleaned = LogScrub.Clean("authToken: " + FakeTicket + " Generated Ticket: " + FakeTicket);
        Assert.Equal("authToken: [removed]", cleaned);
    }

    [Fact]
    public void OrdinaryLinesAreUnchanged()
    {
        const string line = "House menu 0.40.1 loaded. Fish tank: couldn't load model";
        Assert.Same(line, LogScrub.Clean(line));
    }

    [Fact]
    public void NullAndEmptyAreUnchanged()
    {
        Assert.Null(LogScrub.Clean(null));
        Assert.Equal("", LogScrub.Clean(""));
    }

    [Fact]
    public void LongHexRunOnItsOwnLineIsRemoved()
    {
        Assert.DoesNotContain(FakeTicket, LogScrub.Clean(FakeTicket));
    }

    [Fact]
    public void OtherTokenLabelsAreRemoved()
    {
        Assert.DoesNotContain(FakeTicket, LogScrub.Clean("SteamTicket=" + FakeTicket));
        Assert.DoesNotContain(FakeTicket, LogScrub.Clean("Authorization: Bearer " + FakeTicket));
    }
}
