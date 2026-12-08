using Microsoft.Xna.Framework;
using OrbitDefender;
using OrbitDefender.Core;
using OrbitDefender.Models;
using OrbitDefender.Services;

if (args is ["--virtual-controller"])
{
    VirtualControllerSmoke.Run();
    return;
}

if (args.Length > 3)
{
    throw new ArgumentException("Use up to three optional PNG output paths.");
}

var controls = new PreviewInput();
var unreadable = Environment.GetEnvironmentVariable("ORBIT_SMOKE_UNREADABLE_SCORES") == "1";
using var game = new OrbitDefenderGame(new PreviewHighScores(unreadable), controls);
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

if (unreadable)
{
    if (game.HighScoreEmptyMessage != "HIGHSCORES NICHT LESBAR")
    {
        throw new InvalidOperationException("An unreadable score table was presented as an empty one.");
    }

    Console.WriteLine("Unreadable high-score status verified in the rendered menu.");
}

if (args.Length >= 1)
{
    using var output = File.Create(args[0]);
    game.SaveScenePreview(output);
    Console.WriteLine($"Wrote rendered menu preview: {viewport.Width}x{viewport.Height}.");
}

if (args.Length >= 2)
{
    using var output = File.Create(args[1]);
    game.SaveScenePreview(output, width: 640, height: 360);
    Console.WriteLine("Wrote small-window menu preview: 640x360.");
}

if (args.Length == 3)
{
    controls.Start = true;
    game.RunOneFrame();
    controls.Start = false;
    game.RunOneFrame();
    if (game.CurrentMode != GameMode.Playing)
    {
        throw new InvalidOperationException("Synthetic input did not start a game.");
    }

    // Select a real frame where asteroids don't obscure the on-screen status.
    const int previewWidth = 640;
    const int previewHeight = 480;
    var visibleAsteroids = game.CountAsteroidsBelowHud(previewWidth, previewHeight);
    for (var frame = 0; frame < 540 && game.CurrentMode == GameMode.Playing && visibleAsteroids < 2; frame++)
    {
        game.RunOneFrame();
        visibleAsteroids = game.CountAsteroidsBelowHud(previewWidth, previewHeight);
    }
    if (game.CurrentMode != GameMode.Playing || visibleAsteroids < 2)
    {
        throw new InvalidOperationException("Gameplay preview did not contain two visible asteroids below the HUD.");
    }

    using var output = File.Create(args[2]);
    game.SaveScenePreview(output, width: previewWidth, height: previewHeight);
    Console.WriteLine($"Wrote rendered gameplay at {previewWidth}x{previewHeight} with {visibleAsteroids} fully visible asteroids below the HUD.");
}

sealed class PreviewInput : IInputService
{
    public bool Start { get; set; }
    public Vector2 MovementDirection => Vector2.Zero;
    public bool IsShootPressed => false;
    public bool IsPausePressed => false;
    public bool IsStartPressed => Start;
    public bool IsRestartPressed => false;
    public bool IsBackPressed => false;
    public void Update(GameMode mode) { }
}

// Real menu rendering with ten fictional scores; never touches local user data.
sealed class PreviewHighScores(bool unreadable) : IHighScoreService
{
    public bool TryLoad(out IReadOnlyList<HighScoreEntry> entries)
    {
        entries = unreadable ? Array.Empty<HighScoreEntry>() : Load();
        return !unreadable;
    }

    public IReadOnlyList<HighScoreEntry> Load() =>
        Enumerable.Range(1, GameSettings.MaxHighScores)
            .Select(rank => new HighScoreEntry
            {
                PlayerName = rank switch
                {
                    2 => "JO\u0308RG MU\u0308LLER", // Decomposed fixture; the overlay must draw Ö/Ü glyphs.
                    3 => "ÄGIDIUS GROẞ",
                    4 => "LE\u0301A FRANC\u0327OIS", // French name, composed for display only.
                    5 => "NOËL À GENÈVE",
                    _ => $"PILOT {rank:00}"
                },
                Score = 3_000 - 235 * rank,
                Level = 11 - rank
            }).ToArray();

    public HighScoreRecordOutcome RecordWithOutcome(string playerName, int score, int level) =>
        throw new InvalidOperationException("The menu preview must not record scores.");
}
