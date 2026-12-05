using Microsoft.Xna.Framework;

namespace OrbitDefender.Core;

internal readonly record struct PlayfieldLayout(Matrix Transform, Rectangle Clip)
{
    // Logic uses the same playfield as the original 1280x720 desktop window.
    // A resize changes the projection, not the collision or scoring boundaries.
    public static Rectangle WorldBounds => new(0, 0, GameSettings.WindowWidth, GameSettings.WindowHeight);

    public static PlayfieldLayout Fit(Rectangle viewport)
    {
        var width = Math.Max(1, viewport.Width);
        var height = Math.Max(1, viewport.Height);
        var scale = MathF.Min(width / (float)WorldBounds.Width, height / (float)WorldBounds.Height);
        var scaledWidth = WorldBounds.Width * scale;
        var scaledHeight = WorldBounds.Height * scale;
        var x = Math.Max(0, (int)MathF.Floor((width - scaledWidth) / 2f));
        var y = Math.Max(0, (int)MathF.Floor((height - scaledHeight) / 2f));
        var clip = new Rectangle(viewport.X + x, viewport.Y + y,
            Math.Clamp((int)MathF.Ceiling(scaledWidth), 1, width - x),
            Math.Clamp((int)MathF.Ceiling(scaledHeight), 1, height - y));
        return new PlayfieldLayout(
            Matrix.CreateScale(scale, scale, 1f) * Matrix.CreateTranslation(x, y, 0f), clip);
    }
}
