using OrbitDefender;
using OrbitDefender.Core;
using OrbitDefender.Models;
using OrbitDefender.Services;

if (args.Length > 2)
{
    throw new ArgumentException("Use up to two optional PNG output paths.");
}

using var game = new OrbitDefenderGame(new PreviewHighScores());
for (var frame = 0; frame < 3; frame++)
{
    game.RunOneFrame();
}

var viewport = game.GraphicsDevice.Viewport;
if (viewport.Width <= 0 || viewport.Height <= 0)
{
    throw new InvalidOperationException("Orbit Defender did not initialise a valid OpenGL viewport.");
}

Console.WriteLine($"Orbit Defender OpenGL startup OK: {viewport.Width}x{viewport.Height}.");

if (args.Length >= 1)
{
    using var output = File.Create(args[0]);
    game.SaveScenePreview(output);
    Console.WriteLine($"Wrote rendered menu preview: {viewport.Width}x{viewport.Height}.");
}

if (args.Length == 2)
{
    using var output = File.Create(args[1]);
    game.SaveScenePreview(output, width: 640, height: 360);
    Console.WriteLine("Wrote small-window menu preview: 640x360.");
}

// Real menu rendering with ten fictional scores; never touches local user data.
sealed class PreviewHighScores : IHighScoreService
{
    public IReadOnlyList<HighScoreEntry> Load() =>
        Enumerable.Range(1, GameSettings.MaxHighScores)
            .Select(rank => new HighScoreEntry
            {
                PlayerName = $"PILOT {rank:00}",
                Score = 3_000 - 235 * rank,
                Level = 11 - rank
            }).ToArray();

    public HighScoreRecordOutcome RecordWithOutcome(string playerName, int score, int level) =>
        throw new InvalidOperationException("The menu preview must not record scores.");
}
