using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OrbitDefender;
using OrbitDefender.Core;
using OrbitDefender.Models;
using OrbitDefender.Services;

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
    // The half-size screenshot previously collapsed 1x letters into isolated pixels.
    using var png = new MemoryStream();
    game.SaveScenePreview(png, width: 640, height: 360);
    png.Position = 0;
    using (var snapshot = Texture2D.FromStream(game.GraphicsDevice, png))
    {
        var pixels = new Color[snapshot.Width * snapshot.Height];
        snapshot.GetData(pixels);
        RequireTextRows(pixels, snapshot.Width, 132, new Color(200, 211, 224), "control hints");
        RequireTextRows(pixels, snapshot.Width, 143, new Color(140, 195, 255), "menu status");
    }

    using var output = File.Create(args[1]);
    png.Position = 0;
    png.CopyTo(output);
    Console.WriteLine("Wrote small-window menu preview with legible controls and status: 640x360.");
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

static void RequireTextRows(Color[] pixels, int width, int firstRow, Color ink, string name)
{
    const int glyphHeight = 7;
    for (var row = firstRow; row < firstRow + glyphHeight; row++)
    {
        if (!pixels.AsSpan(row * width, width).Contains(ink))
        {
            throw new InvalidOperationException($"The small menu dropped a pixel row for {name}.");
        }
    }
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
    public void Update() { }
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
                    _ => $"PILOT {rank:00}"
                },
                Score = 3_000 - 235 * rank,
                Level = 11 - rank
            }).ToArray();

    public HighScoreRecordOutcome RecordWithOutcome(string playerName, int score, int level) =>
        throw new InvalidOperationException("The menu preview must not record scores.");
}
