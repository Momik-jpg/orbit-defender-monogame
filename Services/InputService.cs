using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using OrbitDefender.Core;

namespace OrbitDefender.Services;

public sealed class InputService : IInputService
{
    private readonly Func<KeyboardState> _readKeyboard;
    private readonly Func<GamePadState> _readGamePad;
    private GamePadState _currentGamePad;
    private GamePadState _previousGamePad;
    private const float StickDeadZone = 0.2f;
    private static readonly Keys[] KeyboardControls =
    [
        Keys.A, Keys.D, Keys.W, Keys.S, Keys.Left, Keys.Right, Keys.Up, Keys.Down,
        Keys.Space, Keys.Enter, Keys.P, Keys.Escape, Keys.R
    ];
    private bool _lastInputWasController;
    private bool _activeControllerLost;

    public InputService() : this(Keyboard.GetState, () => GamePad.GetState(PlayerIndex.One, GamePadDeadZone.None))
    {
    }

    public InputService(Func<KeyboardState> readKeyboard, Func<GamePadState> readGamePad)
    {
        _readKeyboard = readKeyboard;
        _readGamePad = readGamePad;
    }

    private KeyboardState _currentKeyboard;
    private KeyboardState _previousKeyboard;

    public Vector2 MovementDirection
    {
        get
        {
            var direction = Vector2.Zero;

            if (IsKeyDown(Keys.A, Keys.Left))
            {
                direction.X -= 1f;
            }

            if (IsKeyDown(Keys.D, Keys.Right))
            {
                direction.X += 1f;
            }

            if (IsKeyDown(Keys.W, Keys.Up))
            {
                direction.Y -= 1f;
            }

            if (IsKeyDown(Keys.S, Keys.Down))
            {
                direction.Y += 1f;
            }

            if (direction != Vector2.Zero || !_currentGamePad.IsConnected)
            {
                return direction;
            }

            return ReadControllerMovement();
        }
    }

    public bool IsShootPressed => IsKeyPressed(Keys.Space) || IsGamePadPressed(Buttons.A);
    public bool IsPausePressed => IsKeyPressed(Keys.P, Keys.Escape) || IsGamePadPressed(Buttons.Start);
    public bool IsStartPressed => IsKeyPressed(Keys.Enter) || IsGamePadPressed(Buttons.A) || IsGamePadPressed(Buttons.Start);
    public bool IsRestartPressed => IsStartPressed || IsKeyPressed(Keys.R);
    public bool IsBackPressed => IsKeyPressed(Keys.Escape) || IsGamePadPressed(Buttons.B);

    public bool HasGamepad => _currentGamePad.IsConnected;

    public bool ShouldQuit(GameMode mode) => mode == GameMode.Menu && IsGamePadPressed(Buttons.Back);

    public bool ShouldPauseForControllerLoss(GameMode mode) => mode == GameMode.Playing && _activeControllerLost;

    public void Update()
    {
        _previousKeyboard = _currentKeyboard;
        _currentKeyboard = _readKeyboard();
        _previousGamePad = _currentGamePad;
        _currentGamePad = _readGamePad();

        var keyboardInUse = IsKeyDown(KeyboardControls);
        _activeControllerLost = _previousGamePad.IsConnected && !_currentGamePad.IsConnected
            && _lastInputWasController && !keyboardInUse;
        if (keyboardInUse || !_currentGamePad.IsConnected)
        {
            _lastInputWasController = false;
        }
        else if (ReadControllerMovement() != Vector2.Zero || IsGamePadPressed(Buttons.A)
            || IsGamePadPressed(Buttons.Start) || IsGamePadPressed(Buttons.B))
        {
            _lastInputWasController = true;
        }
    }

    private Vector2 ReadControllerMovement()
    {
        // Prefer explicit digital directions over the analogue stick.
        var direction = new Vector2(
            GamePadAxis(Buttons.DPadLeft, Buttons.DPadRight),
            GamePadAxis(Buttons.DPadUp, Buttons.DPadDown));
        if (direction != Vector2.Zero)
        {
            return direction;
        }

        var stick = _currentGamePad.ThumbSticks.Left;
        return stick.LengthSquared() < StickDeadZone * StickDeadZone
            ? Vector2.Zero
            : new Vector2(stick.X, -stick.Y);
    }

    private float GamePadAxis(Buttons negative, Buttons positive) =>
        (_currentGamePad.IsButtonDown(positive) ? 1f : 0f) -
        (_currentGamePad.IsButtonDown(negative) ? 1f : 0f);

    private bool IsGamePadPressed(Buttons button) =>
        _previousGamePad.IsConnected && _currentGamePad.IsConnected &&
        _previousGamePad.IsButtonUp(button) && _currentGamePad.IsButtonDown(button);

    private bool IsKeyDown(params Keys[] keys)
    {
        foreach (var key in keys)
        {
            if (_currentKeyboard.IsKeyDown(key))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsKeyPressed(params Keys[] keys)
    {
        foreach (var key in keys)
        {
            if (_currentKeyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key))
            {
                return true;
            }
        }

        return false;
    }
}
