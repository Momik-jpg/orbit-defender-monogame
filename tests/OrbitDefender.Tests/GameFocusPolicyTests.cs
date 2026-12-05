using OrbitDefender.Core;
using Xunit;

namespace OrbitDefender.Tests;

public sealed class GameFocusPolicyTests
{
    [Fact]
    public void SwitchingAwayPausesOnlyARunningGame()
    {
        var focus = new GameFocusPolicy();

        Assert.Equal(GameMode.Paused, focus.Deactivate(GameMode.Playing));
        Assert.Equal(GameMode.Paused, focus.Deactivate(GameMode.Paused));
        Assert.Equal(GameMode.Menu, focus.Deactivate(GameMode.Menu));
        Assert.Equal(GameMode.GameOver, focus.Deactivate(GameMode.GameOver));
    }

    [Fact]
    public void BackgroundFramesAndTheFirstFrameBackDoNotActOnHeldKeys()
    {
        var focus = new GameFocusPolicy();
        Assert.True(focus.AllowsUpdate(isActive: true));

        var mode = focus.Deactivate(GameMode.Playing);
        Assert.False(focus.AllowsUpdate(isActive: false));
        Assert.False(focus.AllowsUpdate(isActive: false));
        Assert.False(focus.AllowsUpdate(isActive: true));
        Assert.True(focus.AllowsUpdate(isActive: true));
        Assert.Equal(GameMode.Paused, mode);
    }

    [Fact]
    public void ImmediateReactivationStillDiscardsTheFirstFrame()
    {
        var focus = new GameFocusPolicy();
        focus.Deactivate(GameMode.Playing);
        Assert.False(focus.AllowsUpdate(isActive: true));
        Assert.True(focus.AllowsUpdate(isActive: true));
    }
}
