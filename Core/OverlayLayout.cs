using Microsoft.Xna.Framework;

namespace OrbitDefender.Core;

public static class OverlayLayout
{
    public static Matrix FitToViewport(int width, int height)
    {
        float scale = MathF.Min(1f, MathF.Min(
            width / (float)GameSettings.WindowWidth,
            height / (float)GameSettings.WindowHeight));
        float x = MathF.Max(0f, MathF.Floor((width - GameSettings.WindowWidth * scale) * 0.5f));
        float y = MathF.Max(0f, MathF.Floor((height - GameSettings.WindowHeight * scale) * 0.5f));

        return Matrix.CreateScale(scale, scale, 1f) * Matrix.CreateTranslation(x, y, 0f);
    }
}
