using OrbitDefender.Services;
using Xunit;

namespace OrbitDefender.Tests;

public sealed class HighScoreSafetyTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"orbit-safety-{Guid.NewGuid():N}");
    private string FilePath => Path.Combine(_directory, "highscores.json");

    public HighScoreSafetyTests() => Directory.CreateDirectory(_directory);

    [Theory]
    [InlineData("{broken")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData("[{\"PlayerName\":\"Pilot\",\"Score\":0}]")]
    [InlineData("[{\"PlayerName\":\"Pilot\",\"Score\":-1}]")]
    [InlineData("[{\"PlayerName\":\"   \",\"Score\":100}]")]
    [InlineData("[{\"PlayerName\":\"First\",\"Score\":200},{\"PlayerName\":null,\"Score\":100}]")]
    [InlineData("[{\"PlayerName\":\"Future pilot\",\"Score\":300,\"GameMode\":\"Challenge\"}]")]
    [InlineData("[{\"PlayerName\":\"Pilot\",\"Score\":200,\"Score\":300}]")]
    public void Record_WhenDataIsInvalid_PreservesOriginalFile(string original)
    {
        File.WriteAllText(FilePath, original);
        var service = new HighScoreService(FilePath);

        Assert.Empty(service.Load());
        Assert.Equal(HighScoreRecordOutcome.StorageUnavailable, service.RecordWithOutcome("Pilot", 100, 1));
        Assert.Equal(original, File.ReadAllText(FilePath));
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));

        File.WriteAllText(FilePath, "[]");
        Assert.True(service.Record("Pilot", 100, 1));
        Assert.Equal(100, Assert.Single(service.Load()).Score);
    }

    [Fact]
    public void OversizedButValidTableIsUnavailableAndMustNotBeRewritten()
    {
        var original = "[]" + new string(' ', 1024 * 1024);
        File.WriteAllText(FilePath, original);
        var service = new HighScoreService(FilePath);

        Assert.False(service.TryLoad(out var entries));
        Assert.Empty(entries);
        Assert.Equal(HighScoreRecordOutcome.StorageUnavailable, service.RecordWithOutcome("Synthetic pilot", 100, 1));
        Assert.Equal(original, File.ReadAllText(FilePath));
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public void AHighScoreThatWouldExceedTheReadLimitDoesNotReplaceTheTable()
    {
        var service = new HighScoreService(FilePath);
        Assert.True(service.Record("Existing pilot", 100, 1));
        byte[] original = File.ReadAllBytes(FilePath);

        Assert.Equal(HighScoreRecordOutcome.StorageUnavailable,
            service.RecordWithOutcome(new string('X', 1024 * 1024), 200, 1));
        Assert.Equal(original, File.ReadAllBytes(FilePath));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InvalidNameEncodingIsUnavailableWithoutOverwritingTheTable(bool utf16)
    {
        var encoding = utf16 ? System.Text.Encoding.Unicode : System.Text.Encoding.UTF8;
        byte[] invalidCharacter = utf16 ? [0x00, 0xD8] : [0xC3];
        byte[] original =
        [
            .. (utf16 ? encoding.GetPreamble() : []),
            .. encoding.GetBytes("""[{"PlayerName":"Old """),
            .. invalidCharacter,
            .. encoding.GetBytes(""" pilot","Score":300}]""")
        ];
        File.WriteAllBytes(FilePath, original);
        var service = new HighScoreService(FilePath);

        Assert.False(service.TryLoad(out var entries));
        Assert.Empty(entries);
        Assert.Equal(HighScoreRecordOutcome.StorageUnavailable, service.RecordWithOutcome("New pilot", 500, 1));
        Assert.Equal(original, File.ReadAllBytes(FilePath));
    }

    [Theory]
    [InlineData(65001)] // UTF-8 with BOM
    [InlineData(1200)]  // UTF-16 LE
    [InlineData(1201)]  // UTF-16 BE
    [InlineData(12000)] // UTF-32 LE
    [InlineData(12001)] // UTF-32 BE
    public void LegacyUnicodeByteOrderMarksStillLoad(int codePage)
    {
        var encoding = System.Text.Encoding.GetEncoding(codePage);
        const string original = """[{"PlayerName":"Zürich 雪🚀","Score":300}]""";
        File.WriteAllBytes(FilePath, [.. encoding.GetPreamble(), .. encoding.GetBytes(original)]);
        var service = new HighScoreService(FilePath);

        Assert.True(service.TryLoad(out var entries));
        Assert.Equal("Zürich 雪🚀", Assert.Single(entries).PlayerName);
    }

    [Fact]
    public void ValidUtf8ReplacementCharacterIsNotTreatedAsDecodingDamage()
    {
        const string original = """[{"PlayerName":"Pilot �","Score":300}]""";
        File.WriteAllText(FilePath, original);
        var service = new HighScoreService(FilePath);

        Assert.True(service.TryLoad(out var entries));
        Assert.Equal("Pilot �", Assert.Single(entries).PlayerName);
    }

    [Fact]
    public void LegacyUtf16BomIsStillRead()
    {
        const string original = "[{\"PlayerName\":\"Älterer Pilot\",\"Score\":300}]";
        File.WriteAllText(FilePath, original, System.Text.Encoding.Unicode);
        var service = new HighScoreService(FilePath);

        Assert.True(service.TryLoad(out var entries));
        Assert.Equal("Älterer Pilot", Assert.Single(entries).PlayerName);
    }

    [Fact]
    public void AnOlderTableReturnsOnlyTheTenBestScoresWithoutRewritingIt()
    {
        var original = System.Text.Json.JsonSerializer.Serialize(
            Enumerable.Range(1, 12).Select(score => new { PlayerName = "Synthetic pilot", Score = score + 100 }));
        File.WriteAllText(FilePath, original);
        var service = new HighScoreService(FilePath);

        Assert.True(service.TryLoad(out var entries));
        Assert.Equal(Enumerable.Range(103, 10).Reverse(), entries.Select(entry => entry.Score));
        Assert.Equal(original, File.ReadAllText(FilePath));
    }

    [Fact]
    public void ReadDistinguishesAnEmptyTableFromAnUnreadableTable()
    {
        IHighScoreService service = new HighScoreService(FilePath);
        Assert.True(service.TryLoad(out var missing));
        Assert.Empty(missing);
        Assert.False(File.Exists(FilePath));

        const string broken = "[{\"PlayerName\":";
        File.WriteAllText(FilePath, broken);
        Assert.False(service.TryLoad(out var unreadable));
        Assert.Empty(unreadable);
        Assert.Equal(broken, File.ReadAllText(FilePath));

        File.WriteAllText(FilePath, "[]");
        Assert.True(service.TryLoad(out var repaired));
        Assert.Empty(repaired);
        Assert.Equal(HighScoreRecordOutcome.Recorded, service.RecordWithOutcome("Pilot", 125, 1));
        Assert.True(service.TryLoad(out var scores));
        Assert.Equal(125, Assert.Single(scores).Score);
    }

    [Fact]
    public void ReadReportsUnavailableOrLockedStorageWithoutWriting()
    {
        IHighScoreService unavailable = new HighScoreService(null, "relative-profile");
        Assert.False(unavailable.TryLoad(out var unavailableEntries));
        Assert.Empty(unavailableEntries);

        File.WriteAllText(FilePath, "[]");
        IHighScoreService locked = new HighScoreService(FilePath);
        using (var stream = File.Open(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.False(locked.TryLoad(out var lockedEntries));
            Assert.Empty(lockedEntries);
        }
        Assert.Equal("[]", File.ReadAllText(FilePath));
        Assert.True(locked.TryLoad(out _));
    }

    [Fact]
    public void Record_WhenFileIsMissing_CreatesStoreAndKeepsEarlierScores()
    {
        var service = new HighScoreService(FilePath);

        Assert.True(service.Record("First", 100, 1));
        Assert.True(service.Record("Second", 200, 2));
        var scores = service.Load();

        Assert.Equal(2, scores.Count);
        Assert.Equal("Second", scores[0].PlayerName);
        Assert.Equal("First", scores[1].PlayerName);
    }

    [Fact]
    public void Record_WhenFileIsLocked_DoesNotReplaceIt()
    {
        File.WriteAllText(FilePath, "[]");
        var service = new HighScoreService(FilePath);
        using (var locked = new FileStream(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(HighScoreRecordOutcome.StorageUnavailable, service.RecordWithOutcome("Pilot", 100, 1));
        }

        Assert.Equal("[]", File.ReadAllText(FilePath));
        Assert.True(service.Record("Pilot", 100, 1));
    }

    [Fact]
    public void Record_WhenScoreDoesNotRank_LeavesTheFileUntouched()
    {
        var service = new HighScoreService(FilePath);
        for (var index = 1; index <= 10; index++)
        {
            Assert.True(service.Record($"Pilot {index}", index * 100, 1));
        }
        File.SetLastWriteTimeUtc(FilePath, new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var originalTime = File.GetLastWriteTimeUtc(FilePath);
        var original = File.ReadAllBytes(FilePath);

        Assert.Equal(HighScoreRecordOutcome.NotRanked, service.RecordWithOutcome("Below top ten", 50, 1));

        Assert.Equal(originalTime, File.GetLastWriteTimeUtc(FilePath));
        Assert.Equal(original, File.ReadAllBytes(FilePath));
        Assert.DoesNotContain(service.Load(), entry => entry.PlayerName == "Below top ten");
    }

    [Fact]
    public void Record_CompetingWriterCannotReplaceScoresUntilTheLockIsReleased()
    {
        var first = new HighScoreService(FilePath);
        var second = new HighScoreService(FilePath);
        Assert.True(first.Record("Original pilot", 100, 1));
        var original = File.ReadAllBytes(FilePath);

        using (var lockFile = new FileStream(FilePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(HighScoreRecordOutcome.StorageUnavailable, second.RecordWithOutcome("Second pilot", 200, 2));
            Assert.Equal(original, File.ReadAllBytes(FilePath));
        }

        Assert.Equal(HighScoreRecordOutcome.Recorded, second.RecordWithOutcome("Second pilot", 200, 2));
        Assert.Equal(new[] { "Second pilot", "Original pilot" }, first.Load().Select(entry => entry.PlayerName));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("relative-profile")]
    public void InvalidProfilePathDisablesPersistenceRatherThanUsingTheLaunchDirectory(string? profile)
    {
        var service = new HighScoreService(null, profile);

        Assert.Empty(service.Load());
        Assert.Equal(HighScoreRecordOutcome.StorageUnavailable, service.RecordWithOutcome("Synthetic pilot", 100, 1));
    }

    [Fact]
    public void MissingAbsoluteProfileDirectoryIsCreatedWhenTheFirstScoreIsSaved()
    {
        var profile = Path.Combine(_directory, "not-created");
        var service = new HighScoreService(null, profile);

        Assert.False(Directory.Exists(profile));
        Assert.Equal(HighScoreRecordOutcome.Recorded, service.RecordWithOutcome("Synthetic pilot", 100, 1));
        var file = Path.Combine(profile, "AndrinPortfolio", "OrbitDefender", "highscores.json");
        Assert.True(File.Exists(file));
        Assert.Equal("Synthetic pilot", Assert.Single(service.Load()).PlayerName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Record_ViaSymbolicFileAlias_PreservesLinkAndUpdatesSharedScores(bool relativeTarget)
    {
        if (!OperatingSystem.IsLinux()) return;
        var original = new HighScoreService(FilePath);
        Assert.Equal(HighScoreRecordOutcome.Recorded, original.RecordWithOutcome("First", 500, 1));
        var alias = Path.Combine(_directory, "linked-scores.json");
        var linkValue = relativeTarget ? Path.GetFileName(FilePath) : FilePath;
        File.CreateSymbolicLink(alias, linkValue);

        var throughAlias = new HighScoreService(alias);
        Assert.Equal(HighScoreRecordOutcome.Recorded, throughAlias.RecordWithOutcome("Second", 1000, 2));

        Assert.Equal(linkValue, new FileInfo(alias).LinkTarget);
        Assert.Equal(new[] { 1000, 500 }, original.Load().Select(score => score.Score));
        Assert.Equal(original.Load().Select(score => score.Score), throughAlias.Load().Select(score => score.Score));
        Assert.False(File.Exists(alias + ".lock"));
    }

    [Fact]
    public void Record_ViaSymbolicFileAlias_RespectsTheTargetWriteLock()
    {
        if (!OperatingSystem.IsLinux()) return;
        var original = new HighScoreService(FilePath);
        Assert.Equal(HighScoreRecordOutcome.Recorded, original.RecordWithOutcome("First", 500, 1));
        var before = File.ReadAllBytes(FilePath);
        var alias = Path.Combine(_directory, "linked-scores.json");
        File.CreateSymbolicLink(alias, FilePath);

        using (var held = new FileStream(FilePath + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal(HighScoreRecordOutcome.StorageUnavailable,
                new HighScoreService(alias).RecordWithOutcome("Second", 1000, 2));
        }
        Assert.Equal(before, File.ReadAllBytes(FilePath));
        Assert.Equal(FilePath, new FileInfo(alias).LinkTarget);
        Assert.False(File.Exists(alias + ".lock"));
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
