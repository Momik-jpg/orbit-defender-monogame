using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using OrbitDefender.Core;
using OrbitDefender.Models;
using OrbitDefender.Services;
using Xunit;

namespace OrbitDefender.Tests;

public sealed class ControllerInputTests
{
    private KeyboardState _keyboard;
    private GamePadState _pad;
    private readonly InputService _input;

    public ControllerInputTests()
    {
        _input = new InputService(() => _keyboard, () => _pad);
        SamplePad(Buttons.None);
    }

    [Theory]
    [InlineData(false, false, null)]
    [InlineData(false, true, null)]
    [InlineData(true, false, "CONTROLLER GETRENNT")]
    [InlineData(true, true, "CONTROLLER WIEDER VERBUNDEN")]
    public void RecoveryNoticeReflectsCurrentConnectionWithoutReplacingAnOrdinaryPause(
        bool disconnectedDuringRun, bool connected, string? expected)
    {
        Assert.Equal(expected, ControlPrompts.ForControllerPause(disconnectedDuringRun, connected));
    }

    [Fact]
    public void StickAndDpadMoveAndVerticalStickCoordinatesMatchTheScreen()
    {
        SamplePad(Buttons.None, new Vector2(-0.8f, 0.6f));
        Assert.Equal(new Vector2(-0.8f, -0.6f), _input.MovementDirection);

        SamplePad(Buttons.DPadRight | Buttons.DPadDown, new Vector2(-0.8f, 0.6f));
        Assert.Equal(new Vector2(1f, 1f), _input.MovementDirection);

        SamplePad(Buttons.None, new Vector2(0.08f, 0.09f));
        Assert.Equal(Vector2.Zero, _input.MovementDirection);
    }

    [Fact]
    public void OppositeKeyboardDirectionsDoNotHandMovementToTheController()
    {
        _keyboard = new KeyboardState(Keys.A, Keys.Right);
        SamplePad(Buttons.None, Vector2.UnitY);
        Assert.Equal(Vector2.Zero, MoveShip());

        _keyboard = new KeyboardState(Keys.Right);
        SamplePad(Buttons.None, Vector2.UnitY);
        Assert.Equal(Vector2.UnitX, MoveShip());

        _keyboard = default;
        SamplePad(Buttons.None, Vector2.UnitY);
        Assert.Equal(-Vector2.UnitY, MoveShip());
    }

    [Fact]
    public void OppositeDpadDirectionsDoNotHandMovementToTheStick()
    {
        SamplePad(Buttons.DPadUp | Buttons.DPadDown, -Vector2.UnitX);
        Assert.Equal(Vector2.Zero, MoveShip());

        SamplePad(Buttons.DPadUp, -Vector2.UnitX);
        Assert.Equal(-Vector2.UnitY, MoveShip());

        SamplePad(Buttons.None, -Vector2.UnitX);
        Assert.Equal(-Vector2.UnitX, MoveShip());
    }

    [Theory]
    [InlineData(0.0f, 0.0f, 0.0f, 0.0f)]
    [InlineData(0.08f, 0.09f, 0.0f, 0.0f)]
    [InlineData(0.25f, 0.0f, 0.25f, 0.0f)]
    [InlineData(-0.3f, 0.4f, -0.3f, -0.4f)]
    [InlineData(1.0f, 0.0f, 1.0f, 0.0f)]
    public void AnalogStickStrengthControlsShipSpeed(
        float stickX, float stickY, float expectedX, float expectedY)
    {
        SamplePad(Buttons.None, new Vector2(stickX, stickY));
        var movement = MoveShip();
        Assert.Equal(expectedX, movement.X, 3);
        Assert.Equal(expectedY, movement.Y, 3);
    }

    [Fact]
    public void DigitalDiagonalsAreCappedAtFullShipSpeed()
    {
        var component = 1f / MathF.Sqrt(2f);
        SamplePad(Buttons.DPadRight | Buttons.DPadDown);
        var dpad = MoveShip();
        Assert.Equal(component, dpad.X, 3);
        Assert.Equal(component, dpad.Y, 3);

        _keyboard = new KeyboardState(Keys.Right, Keys.Down);
        SamplePad(Buttons.None, -Vector2.UnitX);
        var keyboard = MoveShip();
        Assert.Equal(component, keyboard.X, 3);
        Assert.Equal(component, keyboard.Y, 3);
    }

    private Vector2 MoveShip()
    {
        const float seconds = 0.2f;
        var start = new Vector2(500f, 500f);
        var ship = new PlayerShip(start);
        ship.Update(seconds, _input.MovementDirection, new Rectangle(0, 0, 1000, 1000));
        return (ship.Position - start) / (GameSettings.PlayerSpeed * seconds);
    }

    [Fact]
    public void PressingAIsAnEdgeSoStartingWithAHasNoHeldFireOnTheNextFrame()
    {
        SamplePad(Buttons.A);
        Assert.True(_input.IsStartPressed);
        Assert.True(_input.IsRestartPressed);
        Assert.True(_input.IsShootPressed);

        SamplePad(Buttons.A);
        Assert.False(_input.IsStartPressed);
        Assert.False(_input.IsShootPressed);

        SamplePad(Buttons.None);
        SamplePad(Buttons.A);
        Assert.True(_input.IsShootPressed);
    }

    [Fact]
    public void PauseAndReturnToMenuAreDistinctAndNotRepeatedWhileHeld()
    {
        SamplePad(Buttons.Start);
        Assert.True(_input.IsPausePressed);
        Assert.True(_input.IsStartPressed);
        Assert.False(_input.IsBackPressed);

        SamplePad(Buttons.B);
        Assert.True(_input.IsBackPressed);
        Assert.False(_input.IsPausePressed);

        SamplePad(Buttons.B);
        Assert.False(_input.IsBackPressed);
    }

    [Fact]
    public void KeyboardStillWorksAndReconnectWithHeldButtonDoesNotStartARun()
    {
        _keyboard = new KeyboardState(Keys.Enter, Keys.Left);
        SamplePad(Buttons.None, Vector2.UnitX);
        Assert.True(_input.IsStartPressed);
        Assert.Equal(new Vector2(-1f, 0f), _input.MovementDirection);

        _keyboard = default;
        _pad = default;
        _input.Update(GameMode.Playing);
        Assert.Equal(Vector2.Zero, _input.MovementDirection);
        SamplePad(Buttons.A);
        Assert.False(_input.IsStartPressed);
        Assert.False(_input.IsShootPressed);

        SamplePad(Buttons.None);
        SamplePad(Buttons.A);
        Assert.True(_input.IsStartPressed);
    }

    [Fact]
    public void BackAndSelectOnlyQuitOnANewPressInTheMainMenu()
    {
        SamplePad(Buttons.Back);
        Assert.False(_input.ShouldQuit(GameMode.Playing));
        Assert.False(_input.ShouldQuit(GameMode.Paused));
        Assert.False(_input.ShouldQuit(GameMode.GameOver));
        Assert.True(_input.ShouldQuit(GameMode.Menu));

        SamplePad(Buttons.Back);
        Assert.False(_input.ShouldQuit(GameMode.Menu));
        SamplePad(Buttons.None);
        SamplePad(Buttons.B);
        Assert.False(_input.ShouldQuit(GameMode.Menu));
        Assert.True(_input.IsBackPressed);
    }

    [Fact]
    public void ReconnectingWithBackHeldDoesNotQuitTheGame()
    {
        _pad = default;
        _input.Update(GameMode.Playing);
        SamplePad(Buttons.Back);
        Assert.False(_input.ShouldQuit(GameMode.Menu));
        SamplePad(Buttons.None);
        SamplePad(Buttons.Back);
        Assert.True(_input.ShouldQuit(GameMode.Menu));
    }

    [Fact]
    public void LosingTheLastUsedControllerOnlyPausesAnActiveRunOnce()
    {
        SamplePad(Buttons.DPadRight);
        SamplePad(Buttons.None);
        DisconnectPad();

        Assert.True(_input.ShouldPauseForControllerLoss(GameMode.Playing));
        Assert.False(_input.ShouldPauseForControllerLoss(GameMode.Menu));
        Assert.False(_input.ShouldPauseForControllerLoss(GameMode.Paused));
        Assert.False(_input.ShouldPauseForControllerLoss(GameMode.GameOver));

        _input.Update(GameMode.Playing);
        Assert.False(_input.ShouldPauseForControllerLoss(GameMode.Playing));
        SamplePad(Buttons.Start); // Reconnecting while held must not resume.
        Assert.False(_input.IsPausePressed);
        Assert.False(_input.IsStartPressed);
        SamplePad(Buttons.None);
        SamplePad(Buttons.Start);
        Assert.True(_input.IsPausePressed);
    }

    [Fact]
    public void LosingAnUnusedControllerDoesNotPauseKeyboardPlay()
    {
        SamplePad(Buttons.None, new Vector2(0.05f, 0.05f));
        DisconnectPad();
        Assert.False(_input.ShouldPauseForControllerLoss(GameMode.Playing));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SwitchingToKeyboardAvoidsAnUnnecessaryControllerPause(bool keyboardAfterUnplug)
    {
        SamplePad(Buttons.A);
        _keyboard = new KeyboardState(Keys.Left);
        if (!keyboardAfterUnplug)
        {
            _input.Update(GameMode.Playing);
            _keyboard = default;
        }

        DisconnectPad();
        Assert.False(_input.ShouldPauseForControllerLoss(GameMode.Playing));
        if (keyboardAfterUnplug)
        {
            Assert.Equal(new Vector2(-1f, 0f), _input.MovementDirection);
        }
    }

    [Fact]
    public void ControllerLossPausesAfterOpposingDpadInputsCancelMovement()
    {
        SamplePad(Buttons.DPadLeft | Buttons.DPadRight);
        Assert.Equal(Vector2.Zero, _input.MovementDirection);
        DisconnectPad();

        Assert.True(_input.ShouldPauseForControllerLoss(GameMode.Playing));
        _input.Update(GameMode.Playing);
        Assert.False(_input.ShouldPauseForControllerLoss(GameMode.Playing));
    }

    [Theory]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.R)]
    public void MenuOnlyKeysCannotPreventAnActiveControllerDisconnectPause(Keys key)
    {
        SamplePad(Buttons.DPadRight);
        _keyboard = new KeyboardState(key);
        DisconnectPad();

        Assert.True(_input.ShouldPauseForControllerLoss(GameMode.Playing));
    }

    [Fact]
    public void AnUnusedControllerButtonDoesNotStealKeyboardPlay()
    {
        _keyboard = new KeyboardState(Keys.Right);
        _input.Update(GameMode.Playing);
        _keyboard = default;
        SamplePad(Buttons.B);
        DisconnectPad();

        Assert.False(_input.ShouldPauseForControllerLoss(GameMode.Playing));
    }

    [Fact]
    public void HeldKeyboardFireDoesNotBlockARecentControllerTakeover()
    {
        _keyboard = new KeyboardState(Keys.Space);
        _input.Update(GameMode.Playing);
        Assert.True(_input.IsShootPressed);

        SamplePad(Buttons.DPadRight);
        Assert.False(_input.IsShootPressed);
        DisconnectPad();

        Assert.True(_input.ShouldPauseForControllerLoss(GameMode.Playing));
    }

    [Fact]
    public void StartingWithTheControllerOwnsTheRunBeforeTheFirstMovement()
    {
        SamplePad(Buttons.A, mode: GameMode.Menu);
        Assert.True(_input.IsStartPressed);
        DisconnectPad();

        Assert.True(_input.ShouldPauseForControllerLoss(GameMode.Playing));
    }

    [Fact]
    public void ExplicitKeyboardPauseTakesPrecedenceOverDisconnect()
    {
        SamplePad(Buttons.DPadRight);
        _keyboard = new KeyboardState(Keys.P);
        DisconnectPad();

        Assert.True(_input.IsPausePressed);
        Assert.False(_input.ShouldPauseForControllerLoss(GameMode.Playing));
    }

    private void DisconnectPad()
    {
        _pad = default;
        _input.Update(GameMode.Playing);
    }

    [Fact]
    public void ControllerPromptsAppearAndDisappearWithTheDevice()
    {
        Assert.True(_input.HasGamepad);
        var mixed = ControlPrompts.For(_input.HasGamepad);
        Assert.Contains("ODER A START", mixed.Start);
        Assert.Contains("START PAUSE", mixed.Play);
        Assert.Contains("STEUERKREUZ", mixed.Play);
        Assert.Contains("A ODER START FORTSETZEN", mixed.Resume);
        Assert.Contains("ODER B MENUE", mixed.GameOver);

        _pad = default;
        _input.Update(GameMode.Playing);
        Assert.False(_input.HasGamepad);
        var keyboard = ControlPrompts.For(_input.HasGamepad);
        Assert.Equal("ENTER START", keyboard.Start);
        Assert.Equal("ENTER ODER P FORTSETZEN", keyboard.Resume);
        Assert.Equal("ENTER NEUSTART  ESC MENUE", keyboard.GameOver);
    }

    private void SamplePad(Buttons buttons, Vector2 left = default, GameMode mode = GameMode.Playing)
    {
        _pad = new GamePadState(left, Vector2.Zero, 0f, 0f, buttons);
        _input.Update(mode);
    }
}
