using OrbitDefender.Models;

namespace OrbitDefender.Services;

public enum HighScoreRecordOutcome
{
    Recorded,
    NotRanked,
    StorageUnavailable
}

public interface IHighScoreService
{
    IReadOnlyList<HighScoreEntry> Load();

    bool TryLoad(out IReadOnlyList<HighScoreEntry> entries)
    {
        entries = Load();
        return true;
    }
    HighScoreRecordOutcome RecordWithOutcome(string playerName, int score, int level);
}
