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
    private static readonly Keys[] MovementKeys =
        [Keys.A, Keys.D, Keys.W, Keys.S, Keys.Left, Keys.Right, Keys.Up, Keys.Down];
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
            var left = IsKeyDown(Keys.A, Keys.Left);
            var right = IsKeyDown(Keys.D, Keys.Right);
            var up = IsKeyDown(Keys.W, Keys.Up);
            var down = IsKeyDown(Keys.S, Keys.Down);

            // A held digital input owns movement even if its axes cancel out.
            if (left || right || up || down || !_currentGamePad.IsConnected)
            {
                return new Vector2(DigitalAxis(left, right), DigitalAxis(up, down));
            }

            return ReadControllerMovement(out _);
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

    public void Update(GameMode mode)
    {
        _previousKeyboard = _currentKeyboard;
        _currentKeyboard = _readKeyboard();
        _previousGamePad = _currentGamePad;
        _currentGamePad = _readGamePad();

        // Only an input the current mode can act on may take over the run.
        // Movement is held; keyboard actions such as firing use a press edge.
        var keyboardInUse = mode switch
        {
            GameMode.Menu => IsKeyPressed(Keys.Enter),
            GameMode.Playing => IsKeyDown(MovementKeys) || IsKeyPressed(Keys.Space, Keys.P, Keys.Escape),
            GameMode.Paused => IsKeyPressed(Keys.P, Keys.Escape, Keys.Enter),
            GameMode.GameOver => IsKeyPressed(Keys.Enter, Keys.R, Keys.Escape),
            _ => false
        };
        _activeControllerLost = _previousGamePad.IsConnected && !_currentGamePad.IsConnected
            && _lastInputWasController && !keyboardInUse;
        if (keyboardInUse || !_currentGamePad.IsConnected)
        {
            _lastInputWasController = false;
        }
        else if (HasControllerInput(mode))
        {
            _lastInputWasController = true;
        }
    }

    private bool HasControllerInput(GameMode mode)
    {
        if (IsGamePadPressed(Buttons.A) || IsGamePadPressed(Buttons.Start))
        {
            return true;
        }

        if (mode == GameMode.Playing)
        {
            var movement = ReadControllerMovement(out var digitalHeld);
            return digitalHeld || movement != Vector2.Zero;
        }

        return mode == GameMode.GameOver && IsGamePadPressed(Buttons.B);
    }

    private Vector2 ReadControllerMovement(out bool digitalHeld)
    {
        // Neutral from opposing directions is not the same as no input.
        var left = _currentGamePad.IsButtonDown(Buttons.DPadLeft);
        var right = _currentGamePad.IsButtonDown(Buttons.DPadRight);
        var up = _currentGamePad.IsButtonDown(Buttons.DPadUp);
        var down = _currentGamePad.IsButtonDown(Buttons.DPadDown);
        digitalHeld = left || right || up || down;
        if (digitalHeld)
        {
            return new Vector2(DigitalAxis(left, right), DigitalAxis(up, down));
        }

        var stick = _currentGamePad.ThumbSticks.Left;
        return stick.LengthSquared() < StickDeadZone * StickDeadZone
            ? Vector2.Zero
            : new Vector2(stick.X, -stick.Y);
    }

    private static float DigitalAxis(bool negative, bool positive) =>
        (positive ? 1f : 0f) - (negative ? 1f : 0f);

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
