using Microsoft.Xna.Framework;
using OrbitDefender.Core;
using OrbitDefender.Models;
using Xunit;

namespace OrbitDefender.Tests;

public sealed class PlayfieldLayoutTests
{
    [Theory]
    [InlineData(1280, 720, 0, 0, 1280, 720)]
    [InlineData(640, 360, 0, 0, 640, 360)]
    [InlineData(800, 600, 0, 75, 800, 450)]
    [InlineData(1920, 1080, 0, 0, 1920, 1080)]
    [InlineData(1000, 360, 180, 0, 640, 360)]
    public void ProjectionFitsAndCentersTheSameLogicalField(int width, int height, int x, int y, int w, int h)
    {
        var layout = PlayfieldLayout.Fit(new Rectangle(0, 0, width, height));
        var world = OrbitDefenderGame.GetPlayBounds();
        Assert.Equal(new Rectangle(x, y, w, h), layout.Clip);
        Assert.Equal(new Vector2(x, y), Vector2.Transform(Vector2.Zero, layout.Transform));
        Assert.Equal(new Vector2(x + w, y + h),
            Vector2.Transform(new Vector2(world.Width, world.Height), layout.Transform));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(320, 889)]
    [InlineData(917, 517)]
    [InlineData(1013, 777)]
    public void OddOrTinyViewportNeverGetsAnOutOfBoundsClip(int width, int height)
    {
        var viewport = new Rectangle(0, 0, width, height);
        var clip = PlayfieldLayout.Fit(viewport).Clip;
        Assert.True(viewport.Contains(clip));
        Assert.True(clip.Width > 0 && clip.Height > 0);
    }

    [Fact]
    public void ShrinkingTheWindowDoesNotTurnAnInPlayRockIntoMissedAsteroid()
    {
        var asteroid = new Asteroid(new Vector2(640, 500), Vector2.Zero, 52, 20);
        var oldViewportAsWorld = new Rectangle(0, 0, 640, 360);
        // Reproduction: physical height as a physics boundary punished the player
        // as soon as an already visible rock was below the resized window.
        Assert.True(asteroid.HasPassedBottom(oldViewportAsWorld));
        Assert.False(asteroid.HasPassedBottom(OrbitDefenderGame.GetPlayBounds()));
        Assert.False(asteroid.HasLeftHorizontalBounds(OrbitDefenderGame.GetPlayBounds()));
    }
}
