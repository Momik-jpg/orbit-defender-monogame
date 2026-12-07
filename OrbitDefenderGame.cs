using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using OrbitDefender.Core;
using OrbitDefender.Models;
using OrbitDefender.Services;

namespace OrbitDefender;

public sealed class OrbitDefenderGame : Game
{
    private static readonly IReadOnlyDictionary<char, string[]> PixelFont = new Dictionary<char, string[]>
    {
        ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
        ['B'] = new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" },
        ['C'] = new[] { "01110", "10001", "10000", "10000", "10000", "10001", "01110" },
        ['D'] = new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" },
        ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
        ['F'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" },
        ['G'] = new[] { "01110", "10001", "10000", "10111", "10001", "10001", "01110" },
        ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
        ['I'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "11111" },
        ['J'] = new[] { "00111", "00010", "00010", "00010", "10010", "10010", "01100" },
        ['K'] = new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" },
        ['L'] = new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" },
        ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
        ['N'] = new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" },
        ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
        ['P'] = new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
        ['Q'] = new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" },
        ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
        ['S'] = new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" },
        ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
        ['U'] = new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" },
        ['V'] = new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" },
        ['W'] = new[] { "10001", "10001", "10001", "10101", "10101", "10101", "01010" },
        ['X'] = new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" },
        ['Y'] = new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" },
        ['Z'] = new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" },
        ['Ä'] = new[] { "01010", "00000", "01110", "10001", "11111", "10001", "10001" },
        ['Ö'] = new[] { "01010", "00000", "01110", "10001", "10001", "10001", "01110" },
        ['Ü'] = new[] { "01010", "00000", "10001", "10001", "10001", "10001", "01110" },
        ['À'] = new[] { "01000", "00100", "01110", "10001", "11111", "10001", "10001" },
        ['É'] = new[] { "00010", "00100", "11111", "10000", "11110", "10000", "11111" },
        ['È'] = new[] { "01000", "00100", "11111", "10000", "11110", "10000", "11111" },
        ['Ë'] = new[] { "01010", "00000", "11111", "10000", "11110", "10000", "11111" },
        ['Ç'] = new[] { "01111", "10000", "10000", "10000", "01111", "00100", "01000" },
        ['ẞ'] = new[] { "01110", "10001", "10010", "10100", "10010", "10001", "10110" },
        ['ß'] = new[] { "01110", "10001", "10010", "10100", "10010", "10001", "10110" },
        ['0'] = new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" },
        ['1'] = new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
        ['2'] = new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" },
        ['3'] = new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" },
        ['4'] = new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
        ['5'] = new[] { "11111", "10000", "10000", "11110", "00001", "00001", "11110" },
        ['6'] = new[] { "01110", "10000", "10000", "11110", "10001", "10001", "01110" },
        ['7'] = new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
        ['8'] = new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
        ['9'] = new[] { "01110", "10001", "10001", "01111", "00001", "00001", "01110" },
        [' '] = new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" },
        [':'] = new[] { "00000", "00100", "00000", "00000", "00100", "00000", "00000" },
        ['.'] = new[] { "00000", "00000", "00000", "00000", "00000", "00100", "00100" },
        ['-'] = new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" },
        ['|'] = new[] { "00100", "00100", "00100", "00100", "00100", "00100", "00100" },
        ['('] = new[] { "00010", "00100", "01000", "01000", "01000", "00100", "00010" },
        [')'] = new[] { "01000", "00100", "00010", "00010", "00010", "00100", "01000" },
        ['/'] = new[] { "00001", "00010", "00100", "01000", "10000", "00000", "00000" },
        ['?'] = new[] { "01110", "10001", "00001", "00010", "00100", "00000", "00100" }
    };

    private readonly GraphicsDeviceManager _graphics;
    private readonly IInputService _inputService;
    private readonly ISpawnService _spawnService;
    private readonly ICollisionService _collisionService;
    private readonly IHighScoreService _highScoreService;

    private readonly List<LaserShot> _shots = new();
    private readonly List<Asteroid> _asteroids = new();
    private readonly List<Star> _stars = new();
    private readonly List<HighScoreEntry> _highScores = new();
    private bool _highScoresAvailable = true;

    private SpriteBatch? _spriteBatch;
    private Texture2D? _pixel;
    private RasterizerState? _playfieldRasterizer;

    private GameSession _session = new();
    private PlayerShip _player = null!;
    private GameMode _mode = GameMode.Menu;
    private readonly GameFocusPolicy _focusPolicy = new();
    private double _spawnTimerSeconds;
    private bool _scoreRecorded;
    private string _statusMessage = "BEREIT FUER EINEN RUN";
    private string _pilotName = GameSettings.DefaultPilotName;
    private KeyboardState _previousKeyboardState;

    private const int MaxPilotNameLength = 12;

    public OrbitDefenderGame() : this(new HighScoreService())
    {
    }

    internal OrbitDefenderGame(IHighScoreService highScoreService, IInputService? inputService = null)
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.PreferredBackBufferWidth = GameSettings.WindowWidth;
        _graphics.PreferredBackBufferHeight = GameSettings.WindowHeight;
        _graphics.SynchronizeWithVerticalRetrace = true;

        IsFixedTimeStep = true;
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "Orbit Defender - Andrin Portfolio";

        _inputService = inputService ?? new InputService();
        _spawnService = new SpawnService();
        _collisionService = new CollisionService();
        _highScoreService = highScoreService;
    }

    protected override void UnloadContent()
    {
        _playfieldRasterizer?.Dispose();
        _playfieldRasterizer = null;
        base.UnloadContent();
    }

    protected override void Initialize()
    {
        StartMenuState();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _playfieldRasterizer ??= new RasterizerState { CullMode = CullMode.None, ScissorTestEnable = true };

        _spawnService.PopulateStars(_stars, GetPlayBounds());
        RefreshHighScores();
    }

    protected override void OnDeactivated(object sender, EventArgs args)
    {
        _mode = _focusPolicy.Deactivate(_mode);
        base.OnDeactivated(sender, args);
    }

    protected override void Update(GameTime gameTime)
    {
        _inputService.Update(_mode);
        var keyboardState = Keyboard.GetState();

        if (!_focusPolicy.AllowsUpdate(IsActive))
        {
            // Track the key state, but do not allow a held key to resume the game.
            _previousKeyboardState = keyboardState;
            base.Update(gameTime);
            return;
        }

        if (_inputService.ShouldQuit(_mode))
        {
            Exit();
            return;
        }

        var deltaSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var playBounds = GetPlayBounds();

        UpdateStars(deltaSeconds, playBounds);
        _pilotName = EditPilotName(_pilotName, _mode, keyboardState, _previousKeyboardState);

        switch (_mode)
        {
            case GameMode.Menu:
                if (_inputService.IsStartPressed)
                {
                    StartNewRun(playBounds);
                }

                break;
            case GameMode.Playing:
                var controllerLost = _inputService.ShouldPauseForControllerLoss(_mode);
                if (controllerLost || _inputService.IsPausePressed)
                {
                    _mode = GameMode.Paused;
                    _statusMessage = controllerLost ? ControlPrompts.DisconnectedController : "RUN PAUSIERT";
                    break;
                }

                UpdatePlaying(deltaSeconds, playBounds);
                break;
            case GameMode.Paused:
                if (_inputService.IsPausePressed || _inputService.IsStartPressed)
                {
                    _mode = GameMode.Playing;
                    _statusMessage = "RUN FORTGESETZT";
                }

                break;
            case GameMode.GameOver:
                if (_inputService.IsRestartPressed)
                {
                    StartNewRun(playBounds);
                }
                else if (_inputService.IsBackPressed)
                {
                    StartMenuState();
                }

                break;
        }

        _previousKeyboardState = keyboardState;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            base.Draw(gameTime);
            return;
        }

        DrawScene();
        base.Draw(gameTime);
    }

    internal void SaveScenePreview(Stream output, int? width = null, int? height = null)
    {
        // A virtual window may still have its initial drawable size when the
        // back buffer has already been resized. Use a full-size render target.
        var viewport = GraphicsDevice.Viewport;
        using var target = new RenderTarget2D(
            GraphicsDevice, width ?? viewport.Width, height ?? viewport.Height, false,
            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        GraphicsDevice.SetRenderTarget(target);
        try
        {
            DrawScene();
        }
        finally
        {
            GraphicsDevice.SetRenderTarget(null);
        }

        var pixels = new Color[checked(target.Width * target.Height)];
        target.GetData(pixels);
        if (pixels.Any(pixel => pixel.A == 0) ||
            pixels.All(pixel => pixel == pixels[0]))
        {
            throw new InvalidOperationException("The scene preview is blank or incomplete.");
        }

        target.SaveAsPng(output, target.Width, target.Height);
    }

    private void DrawScene()
    {
        var playBounds = GetPlayBounds();
        var viewport = GraphicsDevice.Viewport.Bounds;
        var layout = PlayfieldLayout.Fit(viewport);
        var showGameplay = _mode is GameMode.Playing or GameMode.Paused or GameMode.GameOver;
        var dim = _mode is GameMode.Paused or GameMode.GameOver;

        GraphicsDevice.Clear(new Color(7, 11, 18));

        var originalClip = GraphicsDevice.ScissorRectangle;
        GraphicsDevice.ScissorRectangle = layout.Clip;
        try
        {
            _spriteBatch!.Begin(samplerState: SamplerState.PointClamp,
                rasterizerState: _playfieldRasterizer, transformMatrix: layout.Transform);
            DrawBackground(playBounds);
            DrawStars();

            if (showGameplay)
            {
                DrawPlayer();
                DrawShots();
                DrawAsteroids();
            }

            _spriteBatch.End();
        }
        finally
        {
            GraphicsDevice.ScissorRectangle = originalClip;
        }

        if (showGameplay)
        {
            // HUD text stays in actual screen pixels and wraps for narrow windows.
            _spriteBatch!.Begin(samplerState: SamplerState.PointClamp);
            DrawHud(layout.Clip);
            if (dim)
            {
                DrawRect(viewport, new Color(4, 5, 8) * (_mode == GameMode.Paused ? 0.55f : 0.6f));
            }
            _spriteBatch.End();
        }

        if (_mode != GameMode.Playing)
        {
            _spriteBatch!.Begin(
                samplerState: SamplerState.PointClamp,
                transformMatrix: OverlayLayout.FitToViewport(viewport.Width, viewport.Height));
            DrawOverlay(playBounds);
            _spriteBatch.End();
        }
    }

    private void StartMenuState()
    {
        _session.Reset();
        _shots.Clear();
        _asteroids.Clear();
        _spawnTimerSeconds = 0;
        _scoreRecorded = false;

        var bounds = GetPlayBounds();
        _player = new PlayerShip(new Vector2(bounds.Center.X, bounds.Bottom - 90f));

        _mode = GameMode.Menu;
        _statusMessage = "BEREIT FUER EINEN NEUEN RUN";
        RefreshHighScores();
    }

    private void StartNewRun(Rectangle playBounds)
    {
        _session.Reset();
        _shots.Clear();
        _asteroids.Clear();
        _spawnTimerSeconds = 0;
        _scoreRecorded = false;

        _player = new PlayerShip(new Vector2(playBounds.Center.X, playBounds.Bottom - 90f));
        _pilotName = string.IsNullOrWhiteSpace(_pilotName)
            ? GameSettings.DefaultPilotName
            : _pilotName.Trim();

        _mode = GameMode.Playing;
        _statusMessage = "WASD ODER PFEILE SPACE SCHIESSEN P PAUSE";
    }

    private void UpdatePlaying(float deltaSeconds, Rectangle playBounds)
    {
        _session.AddSurvivalTime(deltaSeconds);
        _player.Update(deltaSeconds, _inputService.MovementDirection, playBounds);

        if (_inputService.IsShootPressed)
        {
            var shot = _player.TryShoot();
            if (shot is not null)
            {
                _shots.Add(shot);
            }
        }

        for (var index = _shots.Count - 1; index >= 0; index--)
        {
            var shot = _shots[index];
            shot.Update(deltaSeconds);

            if (shot.IsOutOfBounds(playBounds))
            {
                _shots.RemoveAt(index);
            }
        }

        _spawnTimerSeconds += deltaSeconds;
        if (_spawnTimerSeconds >= _session.SpawnIntervalSeconds)
        {
            _spawnTimerSeconds = 0;
            _asteroids.Add(_spawnService.CreateAsteroid(_session, playBounds));
        }

        for (var index = _asteroids.Count - 1; index >= 0; index--)
        {
            var asteroid = _asteroids[index];
            asteroid.Update(deltaSeconds);

            if (asteroid.HasPassedBottom(playBounds))
            {
                _asteroids.RemoveAt(index);
                _session.RemoveLife();
                continue;
            }

            if (asteroid.HasLeftHorizontalBounds(playBounds))
            {
                _asteroids.RemoveAt(index);
                continue;
            }

            if (_collisionService.PlayerHitsAsteroid(_player, asteroid))
            {
                _asteroids.RemoveAt(index);
                _session.RemoveLife();
            }
        }

        if (_session.IsGameOver)
        {
            HandleGameOver();
            return;
        }

        ResolveShotCollisions();
    }

    private void ResolveShotCollisions()
    {
        for (var asteroidIndex = _asteroids.Count - 1; asteroidIndex >= 0; asteroidIndex--)
        {
            var asteroid = _asteroids[asteroidIndex];
            var asteroidDestroyed = false;

            for (var shotIndex = _shots.Count - 1; shotIndex >= 0; shotIndex--)
            {
                var shot = _shots[shotIndex];
                if (!_collisionService.ShotHitsAsteroid(shot, asteroid))
                {
                    continue;
                }

                _shots.RemoveAt(shotIndex);
                _session.AddScore(asteroid.ScoreValue);
                asteroidDestroyed = true;
                break;
            }

            if (asteroidDestroyed)
            {
                _asteroids.RemoveAt(asteroidIndex);
            }
        }
    }

    private void HandleGameOver()
    {
        _mode = GameMode.GameOver;

        if (_scoreRecorded)
        {
            return;
        }

        var highScoreOutcome = _highScoreService.RecordWithOutcome(_pilotName, _session.Score, _session.Level);
        RefreshHighScores();
        _scoreRecorded = true;

        _statusMessage = highScoreOutcome switch
        {
            HighScoreRecordOutcome.Recorded => "HIGHSCORE GESPEICHERT",
            HighScoreRecordOutcome.StorageUnavailable => "HIGHSCORE KONNTE NICHT GESPEICHERT WERDEN",
            _ => "NICHT IN DEN TOP 10"
        };
    }

    internal static string EditPilotName(
        string pilotName, GameMode mode, KeyboardState keyboardState, KeyboardState previousKeyboardState)
    {
        if (mode != GameMode.Menu)
        {
            return pilotName;
        }

        foreach (var key in keyboardState.GetPressedKeys())
        {
            if (previousKeyboardState.IsKeyDown(key))
            {
                continue;
            }

            if (key == Keys.Back)
            {
                if (pilotName.Length > 0)
                {
                    pilotName = pilotName[..^1];
                }

                continue;
            }

            if (!TryMapKeyToCharacter(key, out var value))
            {
                continue;
            }

            if (pilotName.Length >= MaxPilotNameLength)
            {
                continue;
            }

            if (value == ' ' && (pilotName.Length == 0 || pilotName[^1] == ' '))
            {
                continue;
            }

            pilotName += value;
        }

        return pilotName;
    }

    private static bool TryMapKeyToCharacter(Keys key, out char character)
    {
        if (key >= Keys.A && key <= Keys.Z)
        {
            character = (char)('A' + (key - Keys.A));
            return true;
        }

        if (key >= Keys.D0 && key <= Keys.D9)
        {
            character = (char)('0' + (key - Keys.D0));
            return true;
        }

        if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
        {
            character = (char)('0' + (key - Keys.NumPad0));
            return true;
        }

        if (key is Keys.Space)
        {
            character = ' ';
            return true;
        }

        if (key is Keys.OemMinus or Keys.Subtract)
        {
            character = '-';
            return true;
        }

        character = default;
        return false;
    }

    private void UpdateStars(float deltaSeconds, Rectangle playBounds)
    {
        if (_stars.Count == 0)
        {
            _spawnService.PopulateStars(_stars, playBounds);
        }

        foreach (var star in _stars)
        {
            star.Update(deltaSeconds);
            if (star.PassedBottom(playBounds))
            {
                _spawnService.RecycleStar(star, playBounds);
            }
        }
    }

    private void RefreshHighScores()
    {
        _highScores.Clear();
        _highScoresAvailable = _highScoreService.TryLoad(out var scores);
        foreach (var entry in scores.Take(GameSettings.MaxHighScores))
        {
            _highScores.Add(entry);
        }
    }

    internal GameMode CurrentMode => _mode;

    internal string? ControllerPauseNotice =>
        ControlPrompts.ForControllerPause(
            _mode == GameMode.Paused && _statusMessage == ControlPrompts.DisconnectedController,
            _inputService.HasGamepad);

    // The preview is rendered at a different size than the game's startup window.
    internal int CountAsteroidsBelowHud(int previewWidth, int previewHeight)
    {
        var bounds = GetPlayBounds();
        var layout = PlayfieldLayout.Fit(new Rectangle(0, 0, previewWidth, previewHeight));
        var (rows, scale, _, barWidth) = BuildHudLayout(_session, layout.Clip.Width);
        var hudBottom = layout.Clip.Top + HudTopInset + rows.Count * (7 * scale + HudRowGap) +
            (barWidth > 0 ? HudBarGap + HudBarHeight : 0);
        const int clearance = 10;

        return _asteroids.Count(asteroid =>
            asteroid.Position.X - asteroid.Size >= bounds.Left &&
            asteroid.Position.X + asteroid.Size <= bounds.Right &&
            asteroid.Position.Y + asteroid.Size <= bounds.Bottom &&
            Vector2.Transform(new Vector2(0, asteroid.Position.Y - asteroid.Size), layout.Transform).Y
                >= hudBottom + clearance);
    }

    internal string? HighScoreEmptyMessage => _highScores.Count != 0
        ? null
        : _highScoresAvailable ? "NOCH KEINE EINTRAEGE" : "HIGHSCORES NICHT LESBAR";

    internal static Rectangle GetPlayBounds() => PlayfieldLayout.WorldBounds;

    private void DrawBackground(Rectangle playBounds)
    {
        DrawRect(playBounds, new Color(7, 11, 18));

        var horizon = new Rectangle(playBounds.Left, playBounds.Top, playBounds.Width, (int)(playBounds.Height * 0.2f));
        DrawRect(horizon, new Color(13, 20, 34) * 0.7f);

        var bottomGlow = new Rectangle(playBounds.Left, playBounds.Bottom - 90, playBounds.Width, 90);
        DrawRect(bottomGlow, new Color(16, 34, 48) * 0.55f);
    }

    private void DrawStars()
    {
        foreach (var star in _stars)
        {
            var size = Math.Max(1, (int)star.Size);
            var color = new Color(star.Brightness, star.Brightness, star.Brightness, 1f);
            var starRect = new Rectangle((int)star.Position.X, (int)star.Position.Y, size, size);
            DrawRect(starRect, color);
        }
    }

    private void DrawPlayer()
    {
        var x = _player.Position.X;
        var y = _player.Position.Y;

        var leftWing = new Rectangle((int)(x - (_player.Width * 0.5f)), (int)(y - (_player.Height * 0.2f)), (int)(_player.Width * 0.32f), (int)(_player.Height * 0.58f));
        var rightWing = new Rectangle((int)(x + (_player.Width * 0.18f)), (int)(y - (_player.Height * 0.2f)), (int)(_player.Width * 0.32f), (int)(_player.Height * 0.58f));
        var core = new Rectangle((int)(x - (_player.Width * 0.16f)), (int)(y - (_player.Height * 0.5f)), (int)(_player.Width * 0.32f), (int)_player.Height);
        var canopy = new Rectangle((int)(x - (_player.Width * 0.1f)), (int)(y - (_player.Height * 0.37f)), (int)(_player.Width * 0.2f), (int)(_player.Height * 0.28f));

        DrawRect(leftWing, new Color(74, 162, 242));
        DrawRect(rightWing, new Color(74, 162, 242));
        DrawRect(core, new Color(217, 236, 255));
        DrawRect(canopy, new Color(122, 213, 255));
    }

    private void DrawShots()
    {
        foreach (var shot in _shots)
        {
            var trail = new Rectangle((int)(shot.Position.X - (shot.Width * 0.5f)), (int)shot.Position.Y, (int)shot.Width, (int)shot.Height);
            DrawRect(trail, new Color(92, 234, 199));
        }
    }

    private void DrawAsteroids()
    {
        foreach (var asteroid in _asteroids)
        {
            var size = (int)asteroid.Size;
            var body = new Rectangle((int)(asteroid.Position.X - (size * 0.5f)), (int)(asteroid.Position.Y - (size * 0.5f)), size, size);
            var core = new Rectangle((int)(asteroid.Position.X - (size * 0.22f)), (int)(asteroid.Position.Y - (size * 0.22f)), (int)(size * 0.44f), (int)(size * 0.44f));

            DrawRect(body, new Color(153, 111, 86));
            DrawRect(core, new Color(226, 188, 153));
        }
    }

    private const int HudTopInset = 16;
    private const int HudRowGap = 6;
    private const int HudBarGap = 4;
    private const int HudBarHeight = 10;

    private void DrawHud(Rectangle playBounds)
    {
        var (rows, scale, margin, cooldownWidth) = BuildHudLayout(_session, playBounds.Width);
        var x = playBounds.Left + margin;
        var y = playBounds.Top + HudTopInset;
        foreach (var row in rows)
        {
            DrawText(row, new Vector2(x, y), scale, Color.White);
            y += 7 * scale + HudRowGap;
        }

        var cooldownY = y + HudBarGap;
        if (cooldownWidth > 0)
        {
            DrawRect(new Rectangle(x, cooldownY, cooldownWidth, HudBarHeight), new Color(46, 61, 79));
            DrawRect(
                new Rectangle(x, cooldownY, (int)(cooldownWidth * _player.CooldownRatio), HudBarHeight),
                new Color(92, 234, 199));
        }
    }

    internal static (IReadOnlyList<string> Rows, int Scale, int Margin, int BarWidth)
        BuildHudLayout(GameSession session, int width)
    {
        var margin = Math.Clamp(width / 12, 4, 22);
        var availableWidth = Math.Max(0, width - 2 * margin);
        string[] fields =
        [
            FormattableString.Invariant($"SCORE {session.Score}"),
            FormattableString.Invariant($"LIVES {session.Lives}"),
            FormattableString.Invariant($"LEVEL {session.Level}"),
            FormattableString.Invariant($"TIME {session.SurvivalSeconds:0.0}")
        ];

        // Keep the 2x pixel font when the metrics fit in two rows. On narrower windows
        // use 1x so the HUD leaves more vertical space for play.
        var scale = MeasureTextWidth(fields[0] + "  " + fields[1], 2) <= availableWidth &&
            MeasureTextWidth(fields[2] + "  " + fields[3], 2) <= availableWidth ? 2 : 1;
        var rows = new List<string>(4);
        var row = string.Empty;
        foreach (var field in fields)
        {
            if (MeasureTextWidth(field, scale) > availableWidth)
            {
                // Only reachable at extremely small window sizes.
                continue;
            }

            var candidate = row.Length == 0 ? field : row + "  " + field;
            if (MeasureTextWidth(candidate, scale) <= availableWidth)
            {
                row = candidate;
            }
            else
            {
                rows.Add(row);
                row = field;
            }
        }
        if (row.Length > 0)
        {
            rows.Add(row);
        }

        return (rows, scale, margin, Math.Min(170, availableWidth));
    }

    private void DrawOverlay(Rectangle playBounds)
    {
        var controls = ControlPrompts.For(_inputService.HasGamepad);
        switch (_mode)
        {
            case GameMode.Menu:
                DrawCenteredText("ORBIT DEFENDER", playBounds.Center.X, playBounds.Top + 120, 4, new Color(156, 226, 255));
                DrawCenteredText("ARCADE IM WELTRAUM", playBounds.Center.X, playBounds.Top + 182, 2, Color.White);
                DrawCenteredText(controls.Start, playBounds.Center.X, playBounds.Top + 228, 2, new Color(170, 255, 220));
                DrawCenteredText(controls.Play, playBounds.Center.X, playBounds.Top + 264, 2, new Color(200, 211, 224));
                DrawCenteredText($"PILOT NAME {_pilotName}", playBounds.Center.X, playBounds.Top + 312, 2, new Color(255, 241, 194));
                DrawCenteredText("NAME TIPPEN  BACKSPACE LOESCHT", playBounds.Center.X, playBounds.Top + 346, 2, new Color(194, 207, 222));

                DrawCenteredText($"TOP {GameSettings.MaxHighScores} HIGHSCORES", playBounds.Center.X, playBounds.Top + 380, 2, new Color(255, 223, 165));
                DrawHighScoreList(playBounds.Center.X, playBounds.Top + 420);
                break;
            case GameMode.Paused:
                DrawCenteredText("PAUSE", playBounds.Center.X, playBounds.Center.Y - 25, 4, Color.White);
                if (ControllerPauseNotice is { } notice)
                {
                    DrawCenteredText(notice, playBounds.Center.X, playBounds.Center.Y + 8, 2, Color.White);
                }
                DrawCenteredText(controls.Resume, playBounds.Center.X, playBounds.Center.Y + 36, 2, new Color(170, 255, 220));
                break;
            case GameMode.GameOver:
                DrawCenteredText("RUN BEENDET", playBounds.Center.X, playBounds.Center.Y - 96, 3, new Color(255, 191, 191));
                DrawCenteredText($"SCORE {_session.Score}  LEVEL {_session.Level}", playBounds.Center.X, playBounds.Center.Y - 48, 2, Color.White);
                DrawCenteredText(_statusMessage, playBounds.Center.X, playBounds.Center.Y - 14, 2, new Color(164, 214, 255));
                DrawCenteredText(controls.GameOver, playBounds.Center.X, playBounds.Center.Y + 24, 2, new Color(170, 255, 220));
                DrawHighScoreList(playBounds.Center.X, playBounds.Center.Y + 92);
                break;
        }
    }

    private void DrawHighScoreList(float centerX, float startY)
    {
        if (HighScoreEmptyMessage is { } message)
        {
            DrawCenteredText(message, centerX, startY, 2, new Color(200, 211, 224));
            return;
        }

        var count = Math.Min(_highScores.Count, GameSettings.MaxHighScores);
        for (var index = 0; index < count; index++)
        {
            var line = OverlayLayout.HighScoreLine(index + 1, _highScores[index]);
            DrawCenteredText(line, centerX, startY + (index * 22), 2, new Color(214, 223, 236));
        }
    }

    private void DrawRect(Rectangle rectangle, Color color)
    {
        if (_spriteBatch is null || _pixel is null)
        {
            return;
        }

        _spriteBatch.Draw(_pixel, rectangle, color);
    }

    private void DrawCenteredText(string text, float centerX, float y, int scale, Color color)
    {
        var width = MeasureTextWidth(text, scale);
        var position = new Vector2(centerX - (width * 0.5f), y);
        DrawText(text, position, scale, color);
    }

    private void DrawText(string text, Vector2 position, int scale, Color color)
    {
        if (scale <= 0)
        {
            return;
        }

        var cursorX = position.X;
        foreach (var character in text)
        {
            var glyph = ResolvePixelGlyph(character);

            for (var row = 0; row < glyph.Length; row++)
            {
                for (var column = 0; column < glyph[row].Length; column++)
                {
                    if (glyph[row][column] != '1')
                    {
                        continue;
                    }

                    var pixelRect = new Rectangle(
                        (int)cursorX + (column * scale),
                        (int)position.Y + (row * scale),
                        scale,
                        scale);

                    DrawRect(pixelRect, color);
                }
            }

            cursorX += (glyph[0].Length + 1) * scale;
        }
    }

    internal static string[] ResolvePixelGlyph(char character) =>
        PixelFont.TryGetValue(char.ToUpperInvariant(character), out var glyph) ? glyph : PixelFont['?'];

    private static float MeasureTextWidth(string text, int scale)
    {
        var width = 0f;
        foreach (var character in text)
        {
            var glyph = ResolvePixelGlyph(character);

            width += (glyph[0].Length + 1) * scale;
        }

        if (width <= 0)
        {
            return 0;
        }

        return width - scale;
    }
}
