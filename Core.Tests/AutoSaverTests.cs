using System;
using System.IO;
using WobblyMods.Core;
using Xunit;

public class AutoSaverTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "wobbly-autosave-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private string Auto()
    {
        return Path.Combine(_folder, "house0.txt");
    }

    private static string House(int n)
    {
        string t = "# house\n";
        for (int i = 0; i < n; i++) t += "chair " + i + "\n";
        return t;
    }

    [Fact]
    public void NotDueBeforeTheInterval()
    {
        var s = new AutoSaver(60, 5);
        Assert.False(s.Due(30));
        Assert.Equal(AutoSaveResult.NotDue, s.Offer(30, Auto(), House(3), 3));
        Assert.False(File.Exists(Auto()));
        Assert.True(s.Due(60));
    }

    [Fact]
    public void SavesWhenDueAndNotAgainWhenUnchanged()
    {
        var s = new AutoSaver(60, 5);
        Assert.Equal(AutoSaveResult.Saved, s.Offer(60, Auto(), House(3), 3));
        Assert.Equal(House(3), File.ReadAllText(Auto()));
        Assert.Equal(AutoSaveResult.Unchanged, s.Offer(120, Auto(), House(3), 3));
        Assert.False(File.Exists(SaveFiles.BackupPath(Auto(), 1)));
    }

    [Fact]
    public void ChangeKeepsTheOldOneAsBackup()
    {
        var s = new AutoSaver(60, 5);
        s.Offer(60, Auto(), House(3), 3);
        Assert.Equal(AutoSaveResult.Saved, s.Offer(120, Auto(), House(4), 4));
        Assert.Equal(House(3), File.ReadAllText(SaveFiles.BackupPath(Auto(), 1)));
    }

    [Fact]
    public void NeverReplacesAnAutosaveWithNothing()
    {
        var s = new AutoSaver(60, 5);
        s.Offer(60, Auto(), House(3), 3);
        Assert.Equal(AutoSaveResult.Empty, s.Offer(120, Auto(), "", 0));
        Assert.Equal(AutoSaveResult.Empty, s.Offer(180, Auto(), null, 0));
        Assert.Equal(House(3), File.ReadAllText(Auto()));
    }

    [Fact]
    public void HalfLoadedHouseIsHeldUntilItHasLookedTheSameThreeTimes()
    {
        var s = new AutoSaver(60, 5);
        s.Offer(60, Auto(), House(20), 20);
        Assert.Equal(AutoSaveResult.Held, s.Offer(120, Auto(), House(3), 3));
        Assert.Equal(AutoSaveResult.Held, s.Offer(180, Auto(), House(3), 3));
        Assert.Equal(House(20), File.ReadAllText(Auto()));
        // Still growing: starts counting again.
        Assert.Equal(AutoSaveResult.Held, s.Offer(240, Auto(), House(6), 6));
        Assert.Equal(AutoSaveResult.Held, s.Offer(300, Auto(), House(6), 6));
        Assert.Equal(AutoSaveResult.Saved, s.Offer(360, Auto(), House(6), 6));
        Assert.Equal(House(20), File.ReadAllText(SaveFiles.BackupPath(Auto(), 1)));
        Assert.Equal(House(20), File.ReadAllText(AutoSaver.BiggerPath(Auto())));
    }

    [Fact]
    public void HouseThatFinishesLoadingIsSavedAtOnce()
    {
        var s = new AutoSaver(60, 5);
        s.Offer(60, Auto(), House(20), 20);
        Assert.Equal(AutoSaveResult.Held, s.Offer(120, Auto(), House(2), 2));
        Assert.Equal(AutoSaveResult.Saved, s.Offer(180, Auto(), House(19), 19));
    }

    [Fact]
    public void SeedHoldsBackAHalfLoadedFirstCheck()
    {
        var s = new AutoSaver(60, 5);
        s.Seed(30);
        Assert.Equal(AutoSaveResult.Held, s.Offer(60, Auto(), House(2), 2));
        Assert.False(File.Exists(Auto()));
    }

    [Fact]
    public void FailedWriteLeavesOldAutosaveAndTriesAgain()
    {
        string blocker = Path.Combine(_folder, "blocked");
        Directory.CreateDirectory(_folder);
        File.WriteAllText(blocker, "i am a file, not a folder");
        var s = new AutoSaver(60, 5);
        Assert.Equal(AutoSaveResult.Failed, s.Offer(60, Path.Combine(blocker, "house0.txt"), House(3), 3));
        Assert.NotNull(s.LastError);
        Assert.Equal(AutoSaveResult.Saved, s.Offer(120, Auto(), House(3), 3));
        Assert.Null(s.LastError);
    }

    [Fact]
    public void KeepsOnlyTheGenerationsAsked()
    {
        var s = new AutoSaver(60, 2);
        for (int i = 1; i <= 5; i++) s.Offer(60 * i, Auto(), House(i + 2), i + 2);
        Assert.True(File.Exists(SaveFiles.BackupPath(Auto(), 2)));
        Assert.False(File.Exists(SaveFiles.BackupPath(Auto(), 3)));
    }

    [Fact]
    public void CountLinesSkipsCommentsAndBlanks()
    {
        Assert.Equal(3, AutoSaver.CountLines(House(3) + "\n   \n# placed-as-given\n"));
        Assert.Equal(0, AutoSaver.CountLines(null));
    }

    [Fact]
    public void CountItemsMatchesTheSavedTextEvenWithAnIdThatHasASpace()
    {
        var layout = new HouseLayout();
        layout.Items.Add(new HouseItem { Id = "chair", Scale = 1f });
        layout.Items.Add(new HouseItem { Id = "odd chair", Scale = 1f }); // Save() leaves this one out
        layout.Items.Add(new HouseItem { Id = "table", Scale = 1f });
        string text = layout.Save();
        Assert.Equal(3, layout.Items.Count);
        Assert.Equal(2, AutoSaver.CountItems(text));
        Assert.Equal(0, AutoSaver.CountItems(null));
        Assert.Equal(0, AutoSaver.CountItems("wobbly-house 1\n# placed-as-given\n"));
    }

    [Fact]
    public void ShrinkRuleUsesTheSavedCountSoSkippedIdsDontHideADrop()
    {
        var s = new AutoSaver(60, 5);
        s.Offer(60, Auto(), House(10), 10);
        // Memory says 10 things (some with odd ids), the text has only 5 lines: 5*4 < 10*3 -> held.
        Assert.Equal(AutoSaveResult.Held, s.Offer(120, Auto(), House(5), AutoSaver.CountLines(House(5))));
    }
}
