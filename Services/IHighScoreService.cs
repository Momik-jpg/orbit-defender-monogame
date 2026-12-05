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
    HighScoreRecordOutcome RecordWithOutcome(string playerName, int score, int level);
}
