using Microsoft.Xna.Framework;
using OrbitDefender.Core;
using Xunit;

namespace OrbitDefender.Tests;

public sealed class OverlayLayoutTests
{
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(640, 360)]
    [InlineData(800, 400)]
    [InlineData(640, 720)]
    [InlineData(1920, 1080)]
    public void FitsAndCentersTheWholeOverlay(int width, int height)
    {
        var matrix = OverlayLayout.FitToViewport(width, height);
        var topLeft = Vector2.Transform(Vector2.Zero, matrix);
        var bottomRight = Vector2.Transform(new Vector2(GameSettings.WindowWidth, GameSettings.WindowHeight), matrix);
        var center = (topLeft + bottomRight) * 0.5f;

        Assert.InRange(topLeft.X, 0, width);
        Assert.InRange(topLeft.Y, 0, height);
        Assert.InRange(bottomRight.X, 0, width + 0.01f);
        Assert.InRange(bottomRight.Y, 0, height + 0.01f);
        Assert.InRange(center.X, width * 0.5f - 1f, width * 0.5f + 0.01f);
        Assert.InRange(center.Y, height * 0.5f - 1f, height * 0.5f + 0.01f);
        Assert.Equal(matrix.M11, matrix.M22);
    }
}
