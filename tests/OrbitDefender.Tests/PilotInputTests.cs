using Microsoft.Xna.Framework.Input;
using OrbitDefender.Core;
using Xunit;

namespace OrbitDefender.Tests;

public sealed class PilotInputTests
{
    [Theory]
    [InlineData(GameMode.GameOver, Keys.R)]
    [InlineData(GameMode.GameOver, Keys.Back)]
    [InlineData(GameMode.Playing, Keys.A)]
    [InlineData(GameMode.Paused, Keys.Back)]
    public void KeyboardCommandsOutsideMenu_DoNotEditPilotName(GameMode mode, Keys key)
    {
        Assert.Equal("PILOT", OrbitDefenderGame.EditPilotName("PILOT", mode, new KeyboardState(key), default));
    }

    [Fact]
    public void MenuAllowsTypingRAndBackspaceWithoutRepeatingHeldKeys()
    {
        var r = new KeyboardState(Keys.R);
        var back = new KeyboardState(Keys.Back);

        Assert.Equal("PILOTR", OrbitDefenderGame.EditPilotName("PILOT", GameMode.Menu, r, default));
        Assert.Equal("PILOTR", OrbitDefenderGame.EditPilotName("PILOTR", GameMode.Menu, r, r));
        Assert.Equal("PILOT", OrbitDefenderGame.EditPilotName("PILOTR", GameMode.Menu, back, default));
    }
}
