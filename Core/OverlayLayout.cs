using Microsoft.Xna.Framework;
using OrbitDefender.Models;

namespace OrbitDefender.Core;

public static class OverlayLayout
{
    private const int HighScoreNameColumns = 24;

    internal static string HighScoreLine(int rank, HighScoreEntry entry)
    {
        string name = entry.PlayerName;
        try
        {
            // Compose supported accented glyphs before applying the display column limit.
            name = name.Normalize();
        }
        catch (ArgumentException)
        {
            // An invalid in-memory name still uses the font's existing fallback glyphs.
        }
        if (name.Length > HighScoreNameColumns)
        {
            const string suffix = "...";
            int end = HighScoreNameColumns - suffix.Length;
            if (char.IsHighSurrogate(name[end - 1]) && char.IsLowSurrogate(name[end])) end--;
            name = name[..end] + suffix;
        }
        return $"{rank}. {name.ToUpperInvariant()}  {entry.Score} P  L{entry.Level}";
    }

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
