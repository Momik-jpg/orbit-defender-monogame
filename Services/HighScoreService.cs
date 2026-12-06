using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using OrbitDefender.Core;
using OrbitDefender.Models;

namespace OrbitDefender.Services;

public sealed class HighScoreService : IHighScoreService
{
    // Ten displayed scores need far less than this; allow room for older files.
    private const int MaxHighScoreFileBytes = 1024 * 1024;

    private static readonly Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true);

    private static readonly Encoding[] LegacyEncodings =
    [
        // UTF-32 LE must be matched before UTF-16 LE: they share a BOM prefix.
        new UTF32Encoding(bigEndian: false, byteOrderMark: true, throwOnInvalidCharacters: true),
        new UTF32Encoding(bigEndian: true, byteOrderMark: true, throwOnInvalidCharacters: true),
        new UnicodeEncoding(bigEndian: false, byteOrderMark: true, throwOnInvalidBytes: true),
        new UnicodeEncoding(bigEndian: true, byteOrderMark: true, throwOnInvalidBytes: true),
        StrictUtf8
    ];

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        // Do not silently reinterpret future or conflicting fields and then
        // overwrite the only copy of a high-score file.
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private readonly string? _filePath;

    public HighScoreService(string? filePath = null)
        : this(filePath, filePath is null
            ? Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify)
            : null)
    {
    }

    internal HighScoreService(string? filePath, string? appData)
    {
        // The profile folder need not exist yet, but it must never fall back
        // to a relative path in the directory the game was launched from.
        _filePath = filePath ?? (appData is not null && Path.IsPathFullyQualified(appData)
            ? Path.Combine(appData, "AndrinPortfolio", "OrbitDefender", "highscores.json")
            : null);
    }

    public IReadOnlyList<HighScoreEntry> Load()
    {
        TryLoad(out var entries);
        return entries;
    }

    public bool TryLoad(out IReadOnlyList<HighScoreEntry> entries)
    {
        var available = TryReadEntries(_filePath, out var loaded);
        entries = loaded;
        return available;
    }

    private bool TryReadEntries(string? filePath, out List<HighScoreEntry> entries)
    {
        entries = new List<HighScoreEntry>();
        if (filePath is null)
        {
            return false;
        }

        try
        {
            using var stream = File.OpenRead(filePath);
            var length = stream.Length;
            if (length > MaxHighScoreFileBytes)
            {
                return false;
            }

            // Limit the actual read too. One extra byte detects a file that
            // grew after reading its length without loading the extra data.
            var bytes = new byte[(int)length + 1];
            var read = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
            if (read != length)
            {
                return false;
            }

            var json = DecodeScoreFile(bytes.AsSpan(0, read));
            var loaded = JsonSerializer.Deserialize<List<HighScoreEntry>>(json, _jsonOptions);
            if (loaded is null || loaded.Any(entry =>
                entry is null || entry.Score <= 0 || string.IsNullOrWhiteSpace(entry.PlayerName)))
            {
                return false;
            }

            entries = Normalize(loaded).Take(GameSettings.MaxHighScores).ToList();
            return true;
        }
        catch (FileNotFoundException)
        {
            return true;
        }
        catch (DirectoryNotFoundException)
        {
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string DecodeScoreFile(ReadOnlySpan<byte> bytes)
    {
        // An invalid name must not be silently replaced and saved over the original.
        foreach (var encoding in LegacyEncodings)
        {
            var preamble = encoding.Preamble;
            if (bytes.StartsWith(preamble))
            {
                return encoding.GetString(bytes[preamble.Length..]);
            }
        }

        return StrictUtf8.GetString(bytes);
    }

    public bool Record(string playerName, int score, int level) =>
        RecordWithOutcome(playerName, score, level) == HighScoreRecordOutcome.Recorded;

    public HighScoreRecordOutcome RecordWithOutcome(string playerName, int score, int level)
    {
        if (score <= 0)
        {
            return HighScoreRecordOutcome.NotRanked;
        }

        if (_filePath is not { } filePath)
        {
            return HighScoreRecordOutcome.StorageUnavailable;
        }

        try
        {
            var writeTarget = ResolveWriteTarget(filePath);
            using var writeLock = AcquireWriteLock(writeTarget);
            return RecordWhileLocked(writeTarget, playerName, score, level);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException)
        {
            return HighScoreRecordOutcome.StorageUnavailable;
        }
    }

    private static string ResolveWriteTarget(string filePath)
    {
        var info = new FileInfo(Path.GetFullPath(filePath));
        if (info.LinkTarget is null) return info.FullName;

        // Read, lock and replace the target together. Moving over the alias
        // would remove the link and use a different lock from the real file.
        return info.ResolveLinkTarget(returnFinalTarget: true)?.FullName
            ?? throw new IOException("Could not resolve the symbolic high-score file.");
    }

    private static FileStream AcquireWriteLock(string filePath)
    {
        // The JSON is replaced atomically, so the lock has a separate, stable name.
        // Never remove the lock file: another process may already hold it.
        var lockPath = Path.GetFullPath(filePath) + ".lock";
        Directory.CreateDirectory(Path.GetDirectoryName(lockPath)!);
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (attempt < 2)
            {
                // Allow a writer finishing the same frame to release the lock.
                // Returning an error is preferable to silently losing one score.
                Thread.Sleep(10);
            }
        }
    }

    private HighScoreRecordOutcome RecordWhileLocked(string filePath, string playerName, int score, int level)
    {
        var normalizedName = string.IsNullOrWhiteSpace(playerName) ? GameSettings.DefaultPilotName : playerName.Trim();
        if (!TryReadEntries(filePath, out var existing))
        {
            return HighScoreRecordOutcome.StorageUnavailable;
        }

        var newEntry = new HighScoreEntry
        {
            PlayerName = normalizedName,
            Score = score,
            Level = level,
            CreatedAtUtc = DateTime.UtcNow
        };

        existing.Add(newEntry);

        var ranked = Normalize(existing)
            .Take(GameSettings.MaxHighScores)
            .ToList();

        if (!ranked.Contains(newEntry))
        {
            return HighScoreRecordOutcome.NotRanked;
        }

        return Save(filePath, ranked) ? HighScoreRecordOutcome.Recorded : HighScoreRecordOutcome.StorageUnavailable;
    }

    private static IEnumerable<HighScoreEntry> Normalize(IEnumerable<HighScoreEntry> entries)
    {
        return entries
            .Where(entry => entry.Score > 0 && !string.IsNullOrWhiteSpace(entry.PlayerName))
            .OrderByDescending(entry => entry.Score)
            .ThenByDescending(entry => entry.Level)
            .ThenByDescending(entry => entry.CreatedAtUtc);
    }

    private bool Save(string filePath, List<HighScoreEntry> entries)
    {
        string? temporaryPath = null;
        try
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(entries, _jsonOptions);
            if (Encoding.UTF8.GetByteCount(json) > MaxHighScoreFileBytes)
            {
                return false;
            }

            temporaryPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, filePath, overwrite: true);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (temporaryPath is not null)
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
